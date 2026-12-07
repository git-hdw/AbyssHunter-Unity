using AbyssHunter.Combat;
using AbyssHunter.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AbyssHunter.World
{
    // Illumination is always available. Only the brief combat ward spends flame energy.
    public sealed class LastLight : MonoBehaviour
    {
        [SerializeField] private Transform flame;
        [SerializeField] private Light glow;
        [SerializeField] private ParticleSystem sparks;
        private Health health;
        private AbyssExpedition mission;
        private Vector3 flameScale, previousPosition;
        private Quaternion restRotation;
        private Renderer flameRenderer;
        private MaterialPropertyBlock properties;
        private float strength, hurt, clock;
        private bool extinguished;
        private const float EnergyCost = 50f;
        private const float RecoveryPerSecond = 5f;
        private const float WardCooldown = 4f;
        private const float WardDuration = .8f;
        private const float PerfectDodgeFlashDuration = .8f;
        internal const int PerfectDodgeRefund = 15;
        public const float RekindleWindow = .3f;
        public const float MasteryCooldownReduction = 1.5f;
        public static int RekindleRefund(int rank) => rank >= 2 ? 30 : rank == 1 ? 20 : 0;
        internal int RekindleRank { get; set; }
        private float rekindleUntil = float.NegativeInfinity;
        public bool Rekindled { get; private set; }
        private float cooldownRemaining;
        private float guardFlash;
        private float perfectDodgeFlashUntil = float.NegativeInfinity;
        public float Energy { get; private set; } = 100f;
        public float CooldownRemaining => cooldownRemaining;
        public bool WardActive => health != null && health.HasGuard;
        public bool JustBlocked => guardFlash > 0;
        internal bool JustPerfectDodged => Time.time < perfectDodgeFlashUntil;
        public bool HasEnergy => Energy >= EnergyCost;
        public float Strength => strength;
        public Light Glow => glow;
        public event System.Action WardCast;

        private void Awake()
        {
            health = GetComponentInParent<Health>();
            mission = FindFirstObjectByType<AbyssExpedition>();
            flameScale = flame.localScale;
            restRotation = transform.localRotation;
            previousPosition = transform.position;
            flameRenderer = flame.GetComponent<Renderer>();
            properties = new MaterialPropertyBlock();
        }
        private void OnEnable()
        {
            if (health == null) return;
            health.Damaged += OnDamaged;
            health.GuardConsumed += OnGuardConsumed;
            health.PerfectDodged += OnPerfectDodge;
        }
        private void OnDisable()
        {
            if (health == null) return;
            health.Damaged -= OnDamaged;
            health.GuardConsumed -= OnGuardConsumed;
            health.PerfectDodged -= OnPerfectDodge;
            health.ClearGuard();
            guardFlash = 0;
            perfectDodgeFlashUntil = float.NegativeInfinity;
            rekindleUntil = float.NegativeInfinity;
            Rekindled = false;
        }
        private void Update()
        {
            if (GamePresentation.BlocksGameplay || MatchResult.HasEnded || health == null || health.IsDead) return;
            float dt = Time.deltaTime;
            cooldownRemaining = Mathf.Max(0, cooldownRemaining - dt);
            guardFlash = Mathf.Max(0, guardFlash - dt);
            Energy = Mathf.Min(100f, Energy + dt * RecoveryPerSecond);
            if (cooldownRemaining > 0 || !HasEnergy || Keyboard.current == null || !Keyboard.current.fKey.wasPressedThisFrame) return;
            Energy -= EnergyCost;
            cooldownRemaining = WardCooldown;
            rekindleUntil = Time.time + RekindleWindow;
            Rekindled = false;
            health.GuardNextHit(WardDuration);
            sparks.Emit(5);
            WardCast?.Invoke();
        }
        private void OnGuardConsumed()
        {
            Rekindled = RekindleRank > 0 && Time.time <= rekindleUntil;
            rekindleUntil = float.NegativeInfinity;
            if (Rekindled)
            {
                Energy = Mathf.Min(100f, Energy + RekindleRefund(RekindleRank));
                if (RekindleRank == 2) cooldownRemaining = Mathf.Max(0, cooldownRemaining - MasteryCooldownReduction);
            }
            guardFlash = .55f;
            sparks.Emit(Rekindled ? 24 : 16);
        }
        private void OnPerfectDodge()
        {
            Energy = Mathf.Min(100f, Energy + PerfectDodgeRefund);
            perfectDodgeFlashUntil = Time.time + PerfectDodgeFlashDuration;
            sparks.Emit(12);
        }
        private void OnDamaged() => hurt = .72f;
        private void LateUpdate()
        {
            var state = GamePresentation.Current;
            bool paused = state != null && state.State is GamePresentation.ScreenState.Paused
                or GamePresentation.ScreenState.Inventory or GamePresentation.ScreenState.Handbook
                or GamePresentation.ScreenState.SoundSettings;
            float dt = paused ? 0 : GamePresentation.AnimationDelta;
            clock += dt;
            hurt = Mathf.MoveTowards(hurt, 0, dt * 1.5f);
            bool dead = health != null && health.IsDead;
            if (dead && !extinguished)
            {
                extinguished = true;
                sparks.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                sparks.Emit(7);
            }
            float target = dead ? 0 : (mission != null && mission.HasCore ? 1.12f : .9f) * (1 - hurt);
            strength = Mathf.MoveTowards(strength, target, dt * (dead ? 2.2f : 1.8f));
            float breathing = 1 + Mathf.Sin(clock * 2.4f) * .045f + Mathf.Sin(clock * 11.3f) * .025f;
            flame.localScale = Vector3.Scale(flameScale, new Vector3(1, breathing, 1)) * Mathf.Max(.001f, strength);
            float wardFlare = JustBlocked ? guardFlash / .55f * 3 : WardActive ? 1.8f : 0;
            float dodgeFlare = Mathf.Max(0, (perfectDodgeFlashUntil - Time.time) / PerfectDodgeFlashDuration) * 2.5f;
            float flare = dead ? 0 : Mathf.Max(wardFlare, dodgeFlare);
            flame.localScale *= 1 + flare * .45f;
            glow.intensity = strength * breathing * 1.5f + flare;
            glow.range = Mathf.Lerp(2.6f, 3.8f, strength);
            Color ember = (JustBlocked && Rekindled) || JustPerfectDodged ?
                new Color(1.4f, 3f, 2.5f) : new Color(2.4f, .95f, .12f);
            properties.SetColor("_EmissionColor", ember * strength * breathing);
            flameRenderer.SetPropertyBlock(properties);
            float movement = dt > 0 ? Mathf.Min(2, Vector3.Distance(transform.position, previousPosition) / dt) : 0;
            previousPosition = transform.position;
            if (!paused) transform.localRotation = restRotation * Quaternion.Euler(Mathf.Sin(clock * 4) * movement * 3, 0, Mathf.Sin(clock * 3.2f) * (2 + movement * 3));
        }
    }
}
