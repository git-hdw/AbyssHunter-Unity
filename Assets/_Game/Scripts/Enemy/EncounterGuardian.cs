using AbyssHunter.Combat;
using AbyssHunter.UI;
using UnityEngine;

namespace AbyssHunter.Enemy
{
    // Shared encounter boundaries and lifecycle. Each guardian owns its moves and tells.
    [RequireComponent(typeof(Health), typeof(CapsuleCollider), typeof(AudioSource))]
    public abstract class EncounterGuardian : MonoBehaviour
    {
        [SerializeField] protected Health hunter;
        [SerializeField] protected EnemyWaveSpawner guards;
        protected Health health;
        protected CapsuleCollider body;
        protected AudioSource sound;
        public bool Engaged { get; protected set; }
        public bool Enraged { get; protected set; }
        public bool Defeated => health != null && health.IsDead;
        public Health Vitality => health;
        public abstract string Title { get; }
        public abstract string PhaseTitle { get; }
        public abstract string ApproachHint { get; }
        public abstract string Instruction { get; }

        protected virtual void Awake()
        {
            health = GetComponent<Health>();
            body = GetComponent<CapsuleCollider>();
            sound = GetComponent<AudioSource>();
            health.SetDestroyOnDeath(false);
            health.SetInvulnerable(true);
            body.enabled = false;
        }
        protected void Update()
        {
            if (Defeated || hunter == null || hunter.IsDead || GamePresentation.BlocksGameplay || MatchResult.HasEnded) return;
            Vector3 offset = hunter.transform.position - transform.position;
            float distanceSquared = offset.x * offset.x + offset.z * offset.z;
            if (!Engaged)
            {
                if (guards.CompletedEncounters != guards.TotalWaves || distanceSquared > 64) return;
                Engaged = true;
                body.enabled = true;
                health.SetInvulnerable(false);
                Recover(.8f);
            }
            if (distanceSquared > 225)
            {
                Engaged = false;
                SetPhase(false);
                body.enabled = false;
                Recover(0);
                health.RestoreFullHealth();
                health.SetInvulnerable(true);
                return;
            }
            if (!Enraged && health.CurrentHealth * 2 <= health.MaximumHealth)
            {
                SetPhase(true);
                Recover(.65f);
                CombatSfx.PlayCounter(sound);
            }
            AdvanceMove();
        }
        protected abstract void SetPhase(bool secondPhase);
        protected abstract void Recover(float duration);
        protected abstract void AdvanceMove();
    }
}
