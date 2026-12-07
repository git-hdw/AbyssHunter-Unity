using System;
using System.Collections;
using AbyssHunter.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace AbyssHunter.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Detection")]
        [SerializeField, Min(0.1f)] private float detectionRange = 8f;
        [SerializeField, Min(0.1f)] private float attackRange = 1.8f;

        [Header("Attack")]
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField, Min(0.1f)] private float attackCooldown = 1f;
        [SerializeField, Min(0f)] private float turnSpeed = 10f;
        [SerializeField] private HeavyAttackProfile heavyAttack;

        private NavMeshAgent agent;
        private bool navigationTurns;
        private IDamageable targetDamageable;
        private EnemyState currentState;
        private float nextAttackTime;
        private bool isAlerted;
        private bool attackDamagePending;
        private const float BladeRecovery = .28f;
        private const float BladeContactTimeout = .9f;
        private Vector3 bladeDirection;
        private float bladeReleaseAt;
        internal bool BladeCommitted => attackDamagePending && !IsHeavy && caster == null;
        private bool isKnockedBack;
        private Coroutine knockbackCoroutine;
        private Health health;
        private RiftCaster caster;
        internal TempleShieldbearer Shieldbearer { get; private set; }
        internal FungalRusher Rusher { get; private set; }
        internal GraveSummoner Summoner { get; private set; }
        private const float CasterRetreatRange = 2.7f;
        private const float CasterRetreatDistance = 1.65f;
        private const float CasterRetreatDuration = 1.1f;
        private float phaseElapsed;
        private float recoveryBonus;
        private bool recoveryStaggerUsed;
        private readonly RaycastHit[] obstructionHits = new RaycastHit[16];

        public EnemyState CurrentState => currentState;
        public event Action Attacked;
        public event Action<EnemyState> StateChanged;
        public event Action HeavyImpact;
        public HeavyAttackProfile HeavyAttack => heavyAttack;
        public bool IsHeavy => heavyAttack != null;
        internal bool IsCaster => caster != null;
        public bool IsArmored => IsHeavy && (currentState == EnemyState.Windup || currentState == EnemyState.Strike);
        public bool IsHeavyAttacking => IsHeavy && (IsArmored || currentState == EnemyState.Recovery);
        public float PhaseElapsed => phaseElapsed;
        public float RecoveryDuration => IsHeavy ? heavyAttack.recovery + recoveryBonus : 0;
        public bool IsRecoveryStaggered => currentState == EnemyState.Recovery && recoveryStaggerUsed;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            navigationTurns = agent.updateRotation;
            health = GetComponent<Health>();
            caster = GetComponent<RiftCaster>();
            Shieldbearer = GetComponent<TempleShieldbearer>();
            Rusher = GetComponent<FungalRusher>();
            Summoner = GetComponent<GraveSummoner>();
        }

        private void OnEnable()
        {
            if (health != null && !IsHeavy && caster == null) health.Damaged += InterruptWindup;
            nextAttackTime = 0f;
            isAlerted = false;
            phaseElapsed = 0;
            recoveryBonus = 0;
            recoveryStaggerUsed = false;
            attackDamagePending = false;
            targetDamageable = null;
            target = null;
            ChangeState(EnemyState.Idle);
        }

        private void OnDisable()
        {
            if (health != null) health.Damaged -= InterruptWindup;
            if (caster != null) caster.ResetCast();
            if (Shieldbearer != null) Shieldbearer.Track(null);
            if (Rusher != null) Rusher.ResetAttack();
            if (Summoner != null) Summoner.ResetRite();
            if (knockbackCoroutine != null)
            {
                StopCoroutine(knockbackCoroutine);
                knockbackCoroutine = null;
            }

            isKnockedBack = false;
            attackDamagePending = false;
            ChangeState(EnemyState.Idle);

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void Start()
        {
            CacheTargetDamageable();
        }

        public void SetTarget(Transform newTarget, bool alertImmediately = false)
        {
            if (target != newTarget)
            {
                attackDamagePending = false;
                if (Rusher != null) Rusher.ResetAttack();
                if (Summoner != null) Summoner.Interrupt();
                if (currentState == EnemyState.Retreat) ChangeState(EnemyState.Idle);
            }
            target = newTarget;
            if (Shieldbearer != null) Shieldbearer.Track(target);
            isAlerted = alertImmediately;
            CacheTargetDamageable();

            if (alertImmediately && target != null)
            {
                ChangeState(EnemyState.Chase);
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0 || (health != null && health.IsDead)) return;
            if (IsHeavyAttacking)
            {
                UpdateHeavyAttack();
                return;
            }
            if (target == null || isKnockedBack)
            {
                return;
            }

            if (Rusher != null && Rusher.Committed)
            {
                Rusher.Advance(Time.deltaTime);
                if (!Rusher.Committed) ChangeState(EnemyState.Chase);
                return;
            }

            float distanceToTarget = Vector3.Distance(transform.position, target.position);

            switch (currentState)
            {
                case EnemyState.Idle:
                    UpdateIdle(distanceToTarget);
                    break;
                case EnemyState.Chase:
                    UpdateChase(distanceToTarget);
                    break;
                case EnemyState.Attack:
                    UpdateAttack(distanceToTarget);
                    break;
                case EnemyState.Recovery:
                    phaseElapsed += Time.deltaTime;
                    if (phaseElapsed >= (Shieldbearer != null ? TempleShieldbearer.RecoveryDuration : BladeRecovery))
                        ChangeState(EnemyState.Chase);
                    break;
                case EnemyState.Retreat:
                    phaseElapsed += Time.deltaTime;
                    if (!agent.isOnNavMesh || phaseElapsed >= CasterRetreatDuration ||
                        (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + .1f)))
                        ChangeState(EnemyState.Attack);
                    break;
            }
        }

        private void UpdateIdle(float distanceToTarget)
        {
            if (distanceToTarget <= detectionRange)
            {
                ChangeState(EnemyState.Chase);
            }
        }

        private void UpdateChase(float distanceToTarget)
        {
            if (!isAlerted && distanceToTarget > detectionRange * 1.25f)
            {
                ChangeState(EnemyState.Idle);
                return;
            }

            if (Rusher != null && Rusher.TryBegin(targetDamageable as Health))
            {
                ChangeState(EnemyState.Attack);
                return;
            }

            if (distanceToTarget <= (IsHeavy ? heavyAttack.triggerDistance : attackRange) && (caster == null || caster.CanSee(target)))
            {
                if (IsHeavy)
                {
                    FaceTarget();
                    recoveryBonus = 0;
                    recoveryStaggerUsed = false;
                    ChangeState(EnemyState.Windup);
                }
                else ChangeState(EnemyState.Attack);
                return;
            }

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(target.position);
            }
        }

        private void UpdateAttack(float distanceToTarget)
        {
            if (BladeCommitted)
            {
                // Finish the committed swing even when the hunter sidesteps out of reach.
                if (Time.time >= bladeReleaseAt + BladeContactTimeout) ChangeState(EnemyState.Recovery);
                return;
            }
            bool committedCast = (caster != null && caster.IsCharging) || (Summoner != null && Summoner.Preparing);
            if (!committedCast && (distanceToTarget > attackRange || (caster != null && !caster.CanSee(target))))
            {
                if (caster != null) caster.Interrupt();
                ChangeState(EnemyState.Chase);
                return;
            }

            if (caster != null)
            {
                if (Summoner != null && (Summoner.Preparing ||
                    (!caster.IsCharging && !caster.InFlight && Summoner.TryBegin(targetDamageable as Health)))) return;
                if (distanceToTarget <= CasterRetreatRange && caster.CanRetreat && TryRetreatFromTarget()) return;
                if (!caster.IsCharging) FaceTarget();
                if (caster.TryBegin(target)) Attacked?.Invoke();
                return;
            }
            if (Shieldbearer != null && !Shieldbearer.CanStrike) return;
            FaceTarget();

            Vector3 offset = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
            if (Time.time >= nextAttackTime && Vector3.Angle(transform.forward, offset) <= 18f)
            {
                bladeDirection = transform.forward;
                bladeReleaseAt = Time.time;
                nextAttackTime = Time.time + attackCooldown;
                attackDamagePending = true;
                Attacked?.Invoke();
            }
        }

        private bool TryRetreatFromTarget()
        {
            caster.ConsumeRetreat();
            if (!agent.isOnNavMesh) return false;
            Vector3 away = Vector3.ProjectOnPlane(transform.position - target.position, Vector3.up).normalized;
            if (away == Vector3.zero) return false;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Vector3 origin = agent.nextPosition - Vector3.up * agent.baseOffset;
            if (!TryStep(away) &&
                !TryStep(Quaternion.AngleAxis(45, Vector3.up) * away) &&
                !TryStep(Quaternion.AngleAxis(-45, Vector3.up) * away))
                return false;
            ChangeState(EnemyState.Retreat);
            return true;

            bool TryStep(Vector3 direction)
            {
                Vector3 intended = origin + direction * CasterRetreatDistance;
                // A short backwards path must stay on this platform for the whole step.
                return NavMesh.SamplePosition(intended, out var point, .35f, filter) &&
                    !agent.Raycast(point.position, out _) && agent.SetDestination(point.position);
            }
        }

        public void ApplyAttackDamage()
        {
            // Heavy impacts and crystal projectiles resolve independently of melee clip events.
            if (IsHeavy || caster != null || !isActiveAndEnabled || (health != null && health.IsDead)) return;
            if (!attackDamagePending || target == null || Time.timeScale <= 0)
            {
                return;
            }

            ChangeState(EnemyState.Recovery);
            Vector3 offset = target.position - transform.position;
            if (offset.magnitude > attackRange * 1.25f ||
                Vector3.Angle(bladeDirection, Vector3.ProjectOnPlane(offset, Vector3.up)) > 48f ||
                HasSolidCover())
            {
                return;
            }

            Health victim = targetDamageable as Health;
            int previousHealth = victim != null ? victim.CurrentHealth : 0;
            if (victim != null) victim.TakeCombatHit(damage);
            else targetDamageable?.TakeDamage(damage);
            if (victim != null && victim.CurrentHealth == previousHealth) return;
            HitImpactVfx.Spawn(
                target.position + Vector3.up * 1.2f,
                new Color(1f, 0.32f, 0.22f, 1f));
        }

        public void ApplyKnockback(
            Vector3 direction,
            float distance,
            float duration)
        {
            TryApplyKnockback(direction, distance, duration);
        }

        private void InterruptBlade()
        {
            if (BladeCommitted) ChangeState(EnemyState.Recovery);
        }

        private void InterruptWindup()
        {
            InterruptBlade();
            if (Rusher != null) Rusher.InterruptWindup();
        }

        public bool TryApplyKnockback(Vector3 direction, float distance, float duration)
        {
            if (!isActiveAndEnabled ||
                (health != null && health.IsDead) || IsArmored ||
                distance <= 0f ||
                duration <= 0f ||
                direction.sqrMagnitude < 0.001f)
            {
                return false;
            }

            if (IsHeavy && currentState == EnemyState.Recovery)
            {
                if (recoveryStaggerUsed) return false;
                recoveryStaggerUsed = true;
                recoveryBonus = heavyAttack.recoveryStaggerBonus;
                distance *= .65f;
            }

            if (knockbackCoroutine != null)
            {
                StopCoroutine(knockbackCoroutine);
            }

            knockbackCoroutine = StartCoroutine(
                KnockbackRoutine(direction.normalized, distance, duration));
            return true;
        }

        private IEnumerator KnockbackRoutine(
            Vector3 direction,
            float distance,
            float duration)
        {
            isKnockedBack = true;
            if (caster != null) caster.Interrupt();
            if (Summoner != null) Summoner.Interrupt();
            if (Rusher != null) Rusher.InterruptMovement();
            if (currentState == EnemyState.Retreat) ChangeState(EnemyState.Attack);
            InterruptBlade();
            attackDamagePending = false;

            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            float elapsed = 0f;
            float previousProgress = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float time = Mathf.Clamp01(elapsed / duration);
                float progress = 1f - (1f - time) * (1f - time);
                float stepDistance = (progress - previousProgress) * distance;
                previousProgress = progress;

                if (agent.isOnNavMesh)
                {
                    agent.Move(direction * stepDistance);
                }

                yield return null;
            }

            isKnockedBack = false;
            knockbackCoroutine = null;
            SetAgentMotion();
        }

        private void ChangeState(EnemyState newState)
        {
            currentState = newState;
            phaseElapsed = 0;
            if (newState == EnemyState.Attack && Shieldbearer != null) Shieldbearer.Brace();

            if (newState != EnemyState.Attack)
            {
                attackDamagePending = false;
            }

            SetAgentMotion();
            StateChanged?.Invoke(newState);
        }

        private void SetAgentMotion()
        {
            if (!IsHeavy && caster == null && agent != null)
                agent.updateRotation = navigationTurns && currentState != EnemyState.Attack && currentState != EnemyState.Recovery;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = currentState != EnemyState.Chase && currentState != EnemyState.Retreat;

                if (agent.isStopped)
                {
                    agent.ResetPath();
                }
            }
        }

        private void UpdateHeavyAttack()
        {
            phaseElapsed += Time.deltaTime;
            if (currentState == EnemyState.Windup)
            {
                if (phaseElapsed < heavyAttack.trackingTime && target != null) FaceTarget();
                if (phaseElapsed >= heavyAttack.windup)
                {
                    ChangeState(EnemyState.Strike);
                    CommitHeavyStrike();
                    HeavyImpact?.Invoke();
                }
            }
            else if (currentState == EnemyState.Strike && phaseElapsed >= heavyAttack.strikeDuration)
                ChangeState(EnemyState.Recovery);
            else if (currentState == EnemyState.Recovery && phaseElapsed >= RecoveryDuration && !isKnockedBack)
                ChangeState(EnemyState.Chase);
        }

        public bool IsInsideHeavySector(Vector3 point)
        {
            if (!IsHeavy) return false;
            Vector3 offset = point - transform.position;
            if (Mathf.Abs(offset.y) > 2.5f) return false;
            offset.y = 0;
            return offset.sqrMagnitude <= heavyAttack.range * heavyAttack.range &&
                (offset.sqrMagnitude < .001f || Vector3.Angle(transform.forward, offset) <= heavyAttack.angle * .5f);
        }

        private void CommitHeavyStrike()
        {
            if (target == null || !IsInsideHeavySector(target.position) || HasSolidCover()) return;
            if (targetDamageable is Health victim) victim.TakeCombatHit(heavyAttack.damage);
            else targetDamageable?.TakeDamage(heavyAttack.damage);
        }

        private bool HasSolidCover()
        {
            Vector3 origin = transform.position + Vector3.up * .5f;
            Vector3 offset = target.position + Vector3.up * .5f - origin;
            int count = Physics.RaycastNonAlloc(origin, offset.normalized, obstructionHits,
                offset.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = obstructionHits[i].collider;
                if (hit.transform.root != transform.root && hit.transform.root != target.root &&
                    hit.GetComponentInParent<Health>() == null) return true;
            }
            return false;
        }

        private void FaceTarget()
        {
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime);
        }

        private void CacheTargetDamageable()
        {
            if (target != null)
            {
                targetDamageable = target.GetComponent<IDamageable>();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
