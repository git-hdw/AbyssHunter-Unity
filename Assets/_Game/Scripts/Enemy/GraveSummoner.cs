using AbyssHunter.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace AbyssHunter.Enemy
{
    public sealed class GraveSummoner : MonoBehaviour
    {
        private const float Windup = 1.35f;
        private const float Interval = 5f;
        private const float ShadeLifetime = 9f;
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");

        [SerializeField] private MeshFilter seal;
        [SerializeField] private PooledEnemy shadePrefab;
        [SerializeField] private Animator figure;
        [SerializeField] private AudioSource sound;

        private Mesh sealMesh;
        private Renderer sealRenderer;
        private MaterialPropertyBlock paint;
        private NavMeshAgent agent, shadeAgent;
        private PooledEnemy shade;
        private Health vitality, shadeHealth;
        private Health hunter;
        private Vector3 arrival;
        private float completeAt, readyAt, dismissAt;

        internal bool Preparing { get; private set; }
        internal bool HasShade => shade != null && shade.gameObject.activeSelf && !shadeHealth.IsDead;
        internal PooledEnemy Shade => shade;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            vitality = GetComponent<Health>();
            shade = Instantiate(shadePrefab, transform.parent);
            shadeAgent = shade.GetComponent<NavMeshAgent>();
            shadeHealth = shade.GetComponent<Health>();
            sealMesh = GuardianWarningMesh.Create(.69f);
            seal.sharedMesh = sealMesh;
            sealRenderer = seal.GetComponent<Renderer>();
            paint = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            vitality.Damaged += Interrupt;
            readyAt = Time.time + .35f;
        }

        private void OnDisable()
        {
            vitality.Damaged -= Interrupt;
            ResetRite();
        }

        private void OnDestroy()
        {
            Destroy(sealMesh);
            if (shade != null) Destroy(shade.gameObject);
        }

        internal bool TryBegin(Health target)
        {
            if (!isActiveAndEnabled || Preparing || shade.gameObject.activeSelf || Time.time < readyAt ||
                target == null || target.IsDead || !agent.isOnNavMesh) return false;

            Vector3 feet = agent.nextPosition - Vector3.up * agent.baseOffset;
            Vector3 toward = target.transform.position - feet;
            toward.y = 0;
            if (toward.sqrMagnitude < .1f) return false;
            toward.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up, toward) * 1.35f;
            Vector3 front = feet + toward * 1.95f;
            if (!TryArrival(front + across, out arrival) && !TryArrival(front - across, out arrival)) return false;

            hunter = target;
            transform.rotation = Quaternion.LookRotation(toward);
            Preparing = true;
            completeAt = Time.time + Windup;
            seal.transform.position = arrival + Vector3.up * .11f;
            seal.transform.rotation = Quaternion.identity;
            sealRenderer.enabled = true;
            PaintSeal(0);
            figure.CrossFadeInFixedTime("RaiseStaff", .08f);
            CombatSfx.PlayHurt(sound);
            return true;
        }

        private bool TryArrival(Vector3 point, out Vector3 destination)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = shadeAgent.agentTypeID, areaMask = shadeAgent.areaMask };
            if (NavMesh.SamplePosition(point, out var ground, .65f, filter) && !agent.Raycast(ground.position, out _) &&
                !Physics.CheckSphere(ground.position + Vector3.up * .8f, .48f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                destination = ground.position;
                return true;
            }

            destination = default;
            return false;
        }

        private void Update()
        {
            if (Time.timeScale <= 0) return;
            if (hunter == null || hunter.IsDead)
            {
                if (Preparing || shade.gameObject.activeSelf) ResetRite();
                return;
            }
            if (shade.gameObject.activeSelf && Time.time >= dismissAt)
                DismissShade();
            if (!Preparing) return;
            if (Time.time < completeAt)
            {
                PaintSeal(1 - (completeAt - Time.time) / Windup);
                return;
            }

            CloseSeal();
            if (!TryArrival(arrival, out var point)) return;
            shade.transform.SetPositionAndRotation(point + Vector3.up * shadeAgent.baseOffset, transform.rotation);
            shade.gameObject.SetActive(true);
            if (!shadeAgent.isOnNavMesh)
            {
                DismissShade();
                return;
            }

            shade.Controller.SetTarget(hunter.transform, true);
            dismissAt = Time.time + ShadeLifetime;
            figure.CrossFadeInFixedTime("ReleaseFire", .08f);
            CombatSfx.PlayCounter(sound);
            HitImpactVfx.Spawn(point + Vector3.up * .45f, new Color(.75f, .43f, 1f));
        }

        internal void Interrupt()
        {
            if (!Preparing) return;
            CloseSeal();
            if (!vitality.IsDead) figure.CrossFadeInFixedTime("Hit_A", .07f);
        }

        internal void ResetRite()
        {
            CloseSeal();
            DismissShade();
            hunter = null;
            sound.Stop();
        }

        private void CloseSeal()
        {
            Preparing = false;
            sealRenderer.enabled = false;
            readyAt = Time.time + Interval;
        }

        private void DismissShade()
        {
            if (shade != null) shade.gameObject.SetActive(false);
        }

        private void PaintSeal(float progress)
        {
            paint.SetColor(Tint, new Color(.84f, Mathf.Lerp(.31f, .61f, progress), 1f, .78f));
            paint.SetFloat("_ChargeRadius", Mathf.Lerp(.69f, .99f, progress));
            sealRenderer.SetPropertyBlock(paint);
        }
    }
}
