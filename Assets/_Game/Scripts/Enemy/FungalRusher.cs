using AbyssHunter.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace AbyssHunter.Enemy
{
    public sealed class FungalRusher : MonoBehaviour
    {
        private enum Phase { Ready, Telegraph, Rush, Recovery }
        private const float Reach = 6f;
        private const float Windup = .88f;
        private const float Speed = 13f;
        private const float HalfWidth = .76f;
        private const float Recovery = 1.05f;
        private const float Skin = .055f;
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer corridor;
        [SerializeField] private Transform figure;
        [SerializeField] private AudioSource sound;

        private readonly RaycastHit[] obstructions = new RaycastHit[24];
        private NavMeshAgent agent;
        private MaterialPropertyBlock paint;
        private Quaternion restPose;
        private Vector3 direction;
        private Health hunter;
        private CharacterController hunterBody;
        private Phase phase;
        private float timer, distanceLeft;
        private bool spentImpact;

        internal bool Committed => phase != Phase.Ready;
        internal bool Preparing => phase == Phase.Telegraph;
        internal bool Rushing => phase == Phase.Rush;
        internal float WarningLength => corridor.transform.localScale.z;

        private Vector3 Feet => agent.nextPosition - Vector3.up * agent.baseOffset;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            restPose = figure.localRotation;
            paint = new MaterialPropertyBlock();
        }

        internal bool TryBegin(Health target)
        {
            if (target == null || target.IsDead || !agent.isOnNavMesh) return false;
            Vector3 towardHunter = target.transform.position - transform.position;
            if (Mathf.Abs(towardHunter.y) > 1.5f) return false;
            towardHunter.y = 0;
            float distance = towardHunter.magnitude;
            if (distance < .8f || distance > 5.15f) return false;
            direction = towardHunter / distance;
            hunter = target;
            hunterBody = target.GetComponent<CharacterController>();
            if (ClearLength(Reach, out _) + .12f < distance)
            {
                hunter = null;
                hunterBody = null;
                return false;
            }

            transform.rotation = Quaternion.LookRotation(direction);
            phase = Phase.Telegraph;
            timer = Windup;
            spentImpact = false;
            figure.localRotation = restPose * Quaternion.Euler(14, 0, 0);
            UpdateWarning();
            CombatSfx.PlayBowstring(sound);
            return true;
        }

        internal void Advance(float delta)
        {
            if (hunter == null || hunter.IsDead || !agent.isOnNavMesh)
            {
                ResetAttack();
                return;
            }

            if (phase == Phase.Telegraph)
            {
                timer -= delta;
                if (timer > 0) { UpdateWarning(); return; }
                distanceLeft = ClearLength(Reach, out _);
                corridor.enabled = false;
                phase = Phase.Rush;
                figure.localRotation = restPose * Quaternion.Euler(23, 0, 0);
                CombatSfx.PlaySwing(sound);
            }
            else if (phase == Phase.Rush)
            {
                float proposed = Mathf.Min(Speed * delta, distanceLeft);
                float step = ClearLength(proposed, out float contact);
                Vector3 origin = agent.nextPosition;
                if (step > 0) agent.Move(direction * step);
                float moved = Mathf.Max(0f, Vector3.Dot(agent.nextPosition - origin, direction));
                if (step > 0 && !spentImpact && contact <= moved + .006f) HitHunter();
                distanceLeft -= moved;
                if (step < proposed - .001f || moved < .001f || distanceLeft < .005f) Recover();
            }
            else if (phase == Phase.Recovery && (timer -= delta) <= 0)
                ResetAttack();
        }

        internal void InterruptWindup()
        {
            if (Preparing) Recover();
        }

        internal void InterruptMovement()
        {
            if (Preparing || Rushing) Recover();
        }

        internal void ResetAttack()
        {
            phase = Phase.Ready;
            hunter = null;
            hunterBody = null;
            corridor.enabled = false;
            figure.localRotation = restPose;
            sound.Stop();
        }

        private void Recover()
        {
            phase = Phase.Recovery;
            timer = Recovery;
            corridor.enabled = false;
            figure.localRotation = restPose;
        }

        private void UpdateWarning()
        {
            float length = ClearLength(Reach, out _);
            corridor.transform.SetPositionAndRotation(Feet + Vector3.up * .09f, Quaternion.LookRotation(direction));
            corridor.transform.localScale = new Vector3(HalfWidth, 1, length);
            paint.SetColor(Tint, new Color(1, Mathf.Lerp(.5f, .22f, 1 - timer / Windup), .09f, .9f));
            corridor.SetPropertyBlock(paint);
            corridor.enabled = length > Skin;
        }

        private float ClearLength(float length, out float contact)
        {
            contact = float.PositiveInfinity;
            if (agent.Raycast(Feet + direction * length, out var edge))
                length = Mathf.Clamp(Vector3.Dot(edge.position - Feet, direction) - Skin, 0, length);
            if (length <= 0) return 0;

            Vector3 origin = agent.nextPosition + Vector3.up * .15f;
            if (hunterBody != null && hunterBody.enabled)
            {
                Vector3 delta = origin - hunterBody.transform.TransformPoint(hunterBody.center);
                float shaft = Mathf.Max(0, hunterBody.height * .5f - hunterBody.radius);
                delta.y -= Mathf.Clamp(delta.y, -shaft, shaft);
                float radii = HalfWidth + hunterBody.radius;
                if (delta.sqrMagnitude <= radii * radii) contact = 0;
            }
            int count = Physics.SphereCastNonAlloc(origin, HalfWidth, direction,
                obstructions, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = obstructions[i];
                if (hit.transform.IsChildOf(transform)) continue;
                if (hit.transform.IsChildOf(hunter.transform))
                {
                    contact = Mathf.Min(contact, hit.distance);
                    continue;
                }
                if (hit.collider.GetComponentInParent<Health>() != null) continue;
                length = Mathf.Min(length, Mathf.Max(0, hit.distance - Skin));
            }
            return length;
        }

        private void HitHunter()
        {
            spentImpact = true;
            int before = hunter.CurrentHealth;
            hunter.TakeCombatHit(18);
            if (hunter.CurrentHealth < before)
                HitImpactVfx.Spawn(hunter.transform.position + Vector3.up * .6f, new Color(1, .37f, .12f));
        }
    }
}
