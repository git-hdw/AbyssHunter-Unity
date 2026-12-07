using AbyssHunter.Combat;
using AbyssHunter.World;
using UnityEngine;

namespace AbyssHunter.Enemy
{
    public sealed class TempleShieldbearer : MonoBehaviour
    {
        internal const float RecoveryDuration = .85f;
        private const float GuardFacing = .57f;
        private const float BreakRadius = 3f;

        [SerializeField] private GameObject barrier;
        [SerializeField] private AudioSource sound;

        private EnemyController controller;
        private Health health;
        private LastLight lantern;
        private float strikeReadyAt;
        private float exposedUntil;

        internal bool Guarding => isActiveAndEnabled && controller.isActiveAndEnabled && !health.IsDead &&
            Time.time >= exposedUntil && !controller.BladeCommitted &&
            controller.CurrentState is EnemyState.Chase or EnemyState.Attack;
        internal bool CanStrike => Time.time >= strikeReadyAt && Time.time >= exposedUntil;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            strikeReadyAt = exposedUntil = float.NegativeInfinity;
            barrier.SetActive(false);
        }

        private void OnDisable()
        {
            Track(null);
        }

        private void LateUpdate()
        {
            bool raised = Guarding;
            if (barrier.activeSelf != raised) barrier.SetActive(raised);
        }

        internal void Track(Transform hunter)
        {
            if (lantern != null) lantern.WardCast -= BreakGuard;
            lantern = hunter != null ? hunter.GetComponentInChildren<LastLight>() : null;
            if (lantern != null) lantern.WardCast += BreakGuard;
            if (hunter == null)
            {
                barrier.SetActive(false);
                sound.Stop();
            }
        }

        internal void Brace() => strikeReadyAt = Time.time + .72f;

        internal bool TryBlock(Vector3 towardSource)
        {
            if (!Guarding) return false;
            towardSource.y = 0;
            if (Vector3.Dot(transform.forward, towardSource.normalized) < GuardFacing) return false;

            CombatSfx.PlayShieldBlock(sound);
            HitImpactVfx.Spawn(barrier.transform.position + transform.forward * .13f, new Color(.42f, .75f, 1f));
            return true;
        }

        private void BreakGuard()
        {
            if (!Guarding) return;
            Vector3 offset = lantern.transform.position - transform.position;
            offset.y = 0;
            if (offset.sqrMagnitude > BreakRadius * BreakRadius) return;

            exposedUntil = Time.time + 2f;
            barrier.SetActive(false);
            CombatSfx.PlayCounter(sound);
            HitImpactVfx.Spawn(barrier.transform.position, new Color(1f, .68f, .27f));
        }
    }
}
