using AbyssHunter.Combat;
using UnityEngine;

namespace AbyssHunter.Enemy
{
    // A sealed astrolabe. The first meridian locks to the hunter, the second crosses it at right angles.
    public sealed class SolarGuardian : EncounterGuardian
    {
        private const float HalfWidth = .95f;
        private const float Reach = 8f;
        private const float Windup = 1.15f;
        private Transform armature, meridian, crown;
        private LineRenderer warning;
        private Mesh jewel;
        private float remaining, duration;
        private bool answering;
        internal float ChargeRemaining => Charging ? remaining : 0;
        internal bool Charging { get; private set; }
        public override string Title => "圣殿守卫";
        public override string PhaseTitle => Enraged ? "圣殿守卫  /  双子午" : "圣殿守卫  /  日轮";
        public override string ApproachHint => "走近日冕圣坛，唤醒守卫";
        public override string Instruction => Charging ? (answering ? "余辉横贯 · 离开第二道光轨" : Enraged ? "双轨将至 · 横移或以护焰截断首击" : "日轮已锁向 · 横移避开光轨") : "轴心显露 · 近身反击";

        internal static SolarGuardian Create(Transform parent, Vector3 position, Health player, EnemyWaveSpawner waves, Material gold, Material stone)
        {
            var root = new GameObject("日冕仪 · 圣殿守卫");
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            var boss = root.AddComponent<SolarGuardian>();
            root.GetComponent<Health>().ConfigureBaseHealth(240);
            boss.hunter = player;
            boss.guards = waves;
            boss.BuildInstrument(gold, stone);
            root.SetActive(true);
            return boss;
        }
        private Transform Part(string label, Transform parent)
        {
            var part = new GameObject(label).transform;
            part.SetParent(parent, false);
            return part;
        }
        private LineRenderer Stroke(Transform parent, string label, Material material, float width, Vector3[] points)
        {
            var line = Part(label, parent).gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = width;
            line.sharedMaterial = material;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
        private void BuildInstrument(Material gold, Material stone)
        {
            armature = Part("浮动仪轴", transform);
            armature.localPosition = Vector3.up * 1.55f;
            Vector3[] circle = new Vector3[48];
            for (int i=0; i<circle.Length; i++)
            {
                float a = i * 2 * Mathf.PI / circle.Length;
                circle[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 1.42f;
            }
            meridian = Stroke(armature, "赤道刻环", gold, .14f, circle).transform;
            crown = Stroke(armature, "子午刻环", stone, .23f, circle).transform;
            crown.localRotation = Quaternion.Euler(18, 90, 8);
            var rim = Stroke(armature, "内黄道", gold, .08f, circle).transform;
            rim.localScale = Vector3.one * .78f;
            rim.localRotation = Quaternion.Euler(65, 0, 20);
            var axis = Part("八面日核", armature);
            var vertices = new Vector3[24];
            for (int i=0; i<4; i++)
            {
                Vector3 a = Quaternion.Euler(0, 90*i, 0) * Vector3.forward * .55f;
                Vector3 b = Quaternion.Euler(0, 90*(i+1), 0) * Vector3.forward * .55f;
                int j = i*6;
                vertices[j]=Vector3.up*1.18f; vertices[j+1]=a; vertices[j+2]=b;
                vertices[j+3]=Vector3.down*1.05f; vertices[j+4]=b; vertices[j+5]=a;
            }
            var faces = new int[vertices.Length];
            for (int i=0; i<faces.Length; i++) faces[i]=i;
            jewel = new Mesh {name="日核",vertices=vertices,triangles=faces};
            jewel.RecalculateNormals(); jewel.RecalculateBounds();
            axis.gameObject.AddComponent<MeshFilter>().sharedMesh=jewel;
            axis.gameObject.AddComponent<MeshRenderer>().sharedMaterial=stone;
            warning = Stroke(transform, "子午灼线", gold, .14f, new[]{
                new Vector3(-HalfWidth,0,-Reach),new Vector3(-HalfWidth,0,Reach),
                new Vector3(HalfWidth,0,Reach),new Vector3(HalfWidth,0,-Reach)});
            var ember = new MaterialPropertyBlock();
            ember.SetColor("_BaseColor",new Color(1f,.15f,.03f));
            ember.SetColor("_EmissionColor",new Color(2.4f,.13f,.02f));
            warning.SetPropertyBlock(ember);
            warning.transform.localPosition=Vector3.up*.11f;
            warning.enabled=false;
        }
        protected override void Awake()
        {
            base.Awake();
            body.radius=.95f; body.height=3; body.center=Vector3.up*1.5f;
            sound.playOnAwake=false; sound.volume=.42f;
        }
        private void OnEnable() => health.Died += Fall;
        private void OnDisable() => health.Died -= Fall;
        private void OnDestroy() => Destroy(jewel);
        protected override void SetPhase(bool secondPhase) => Enraged=secondPhase;
        protected override void Recover(float delay)
        {
            Charging=false; answering=false; remaining=delay;
            warning.enabled=false;
            health.SetInvulnerable(false);
        }
        protected override void AdvanceMove()
        {
            float dt=Time.deltaTime;
            meridian.Rotate(0, (Charging ? 165 : 43)*dt, 0);
            crown.Rotate(36*dt, 0, -15*dt);
            remaining-=dt;
            if (Charging) warning.widthMultiplier=Mathf.Lerp(.09f,.28f,1-remaining/duration);
            if (remaining>0) return;
            if (!Charging)
            {
                Vector3 direction=hunter.transform.position-transform.position;
                direction.y=0;
                warning.transform.rotation=Quaternion.LookRotation(direction.sqrMagnitude>.001f ? direction : Vector3.forward);
                Charge(false);
                return;
            }
            Vector3 hit=warning.transform.InverseTransformPoint(hunter.transform.position);
            bool intersects = Mathf.Abs(hit.x)<=HalfWidth && Mathf.Abs(hit.z)<=Reach;
            bool guarded = intersects && hunter.HasGuard && !hunter.IsInvulnerable;
            if (intersects) hunter.TakeCombatHit(17);
            HitImpactVfx.Spawn(armature.position,Color.yellow);
            CombatSfx.PlayHit(sound);
            if (Enraged && !answering && guarded)
            {
                CombatSfx.PlayCounter(sound);
                Recover(2.75f);
            }
            else if (Enraged && !answering)
            {
                warning.transform.Rotate(0,90,0);
                Charge(true);
            }
            else Recover(Enraged ? 1.9f : 2.2f);
        }
        private void Charge(bool followup)
        {
            Charging=true; answering=followup;
            duration=remaining=followup ? .85f : Windup;
            warning.enabled=true; warning.widthMultiplier=.09f;
            health.SetInvulnerable(true);
            CombatSfx.PlaySwing(sound);
        }
        private void Fall()
        {
            Engaged=false; body.enabled=false; warning.enabled=false;
            armature.localScale=Vector3.one*.36f;
            armature.localPosition=Vector3.up*.42f;
            CombatSfx.PlayKill(sound);
        }
    }
}
