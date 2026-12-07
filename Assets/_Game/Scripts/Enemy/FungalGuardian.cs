using AbyssHunter.Combat;
using AbyssHunter.UI;
using AbyssHunter.World;
using UnityEngine;

namespace AbyssHunter.Enemy
{
    [RequireComponent(typeof(Health), typeof(CapsuleCollider), typeof(AudioSource))]
    public sealed class FungalGuardian : EncounterGuardian
    {
        public enum Move { Rest, Roots, Bloom, Ring }
        [SerializeField] private LastLight lantern;
        [SerializeField] private Transform crown;
        [SerializeField] private MeshFilter warning;
        private Mesh disc, ring;
        private Renderer surface;
        private MaterialPropertyBlock tint;
        private Renderer[] crownParts;
        private MaterialPropertyBlock splitColor;
        private Vector3 center;
        private float remaining, duration, radius;
        private int turn;
        private const float SporeDuration = 4.8f;
        private const float SporeTickInterval = .85f;
        private const float DispelRange = 3f;
        private const int SporeDamage = 6;
        private Transform sporeField;
        private ParticleSystem sporeMist;
        private float sporesRemaining, exposure;
        public Move CurrentMove { get; private set; }
        internal bool SporesActive => sporesRemaining > 0;
        public override string Title => "菌林守卫";
        public override string PhaseTitle => Enraged ? "菌林守卫  /  裂冠" : "菌林守卫  /  扎根";
        public override string ApproachHint => "靠近母床，唤醒沉眠的守卫";
        public override string Instruction => CurrentMove switch {
            Move.Roots => Enraged ? "地刺将留下孢雾 · 移出圆印" : "地刺已锁向 · 移出圆印",
            Move.Bloom => "菌冠聚孢 · 退开或近身按 F 打断",
            Move.Ring => "孢环扩张 · 靠近菌柄或退出外圈",
            _ => SporesActive ? "余孢滞留 · 退开或近处按 F 驱散" : "菌冠低垂 · 可以反击"
        };

        protected override void Awake()
        {
            base.Awake();
            surface=warning.GetComponent<Renderer>(); tint=new MaterialPropertyBlock();
            crownParts=System.Array.FindAll(crown.GetComponentsInChildren<MeshRenderer>(),r=>r.sharedMaterials.Length==3);
            splitColor=new MaterialPropertyBlock();
            splitColor.SetColor("_BaseColor",new Color(1.45f,.38f,.12f));
            disc=GuardianWarningMesh.Create(0); ring=GuardianWarningMesh.Create(.48f); warning.gameObject.SetActive(false);
            CreateSporeField();
        }
        private void OnEnable() { health.Died+=Fall; hunter.Died+=ClearSpores; lantern.WardCast+=Flare; }
        private void OnDisable() { health.Died-=Fall; hunter.Died-=ClearSpores; lantern.WardCast-=Flare; ClearSpores(); }
        private void OnDestroy() { Destroy(disc); Destroy(ring); }
        protected override void AdvanceMove()
        {
            UpdateSpores();
            if (hunter.IsDead) return;
            remaining-=Time.deltaTime;
            if (CurrentMove==Move.Rest)
            {
                if (remaining<=0) Cast();
                return;
            }
            float progress=Mathf.Clamp01(1-remaining/duration);
            crown.localScale=new Vector3(1+.14f*progress,1-.23f*progress,1+.14f*progress);
            crown.localRotation=Quaternion.Euler(-8*progress,0,(Enraged ? 12 : 0)+5*progress);
            tint.SetFloat("_ChargeRadius",progress);
            surface.SetPropertyBlock(tint);
            if (remaining>0) return;
            float reach=FlatDistance(center,hunter.transform.position);
            if(reach<=radius && (CurrentMove!=Move.Ring || reach>=radius*.48f))
                hunter.TakeCombatHit(CurrentMove==Move.Roots ? 16 : 22);
            if (Enraged && CurrentMove==Move.Roots && !hunter.IsDead)
            {
                sporeField.position = center - Vector3.up * .025f;
                sporeField.localScale = Vector3.one * radius;
                sporesRemaining = SporeDuration;
                exposure = 0;
                sporeField.gameObject.SetActive(true);
                if (sporeMist != null) sporeMist.Play();
            }
            HitImpactVfx.Spawn(center+Vector3.up*.35f,new Color(.8f,.32f,1));
            CombatSfx.PlayHit(sound); Recover(Enraged ? .95f : 1.35f);
        }
        private void Cast()
        {
            CurrentMove=Enraged ? (turn%3==0 ? Move.Ring : turn%3==1 ? Move.Roots : Move.Bloom)
                : (turn%2==0 ? Move.Roots : Move.Bloom);
            turn++;
            center=CurrentMove==Move.Roots ? hunter.transform.position : transform.position;
            center.y=transform.position.y+.075f;
            radius=CurrentMove==Move.Roots ? 1.8f : CurrentMove==Move.Ring ? 6 : 4.3f;
            remaining=duration=CurrentMove==Move.Roots ? .95f : 1.35f;
            warning.transform.position=center; warning.transform.localScale=Vector3.one*radius;
            warning.sharedMesh=CurrentMove==Move.Ring ? ring : disc;
            tint.SetColor("_BaseColor",CurrentMove==Move.Bloom ? new Color(.9f,.35f,1,.8f) : new Color(1,.48f,.18f,.85f));
            tint.SetFloat("_ChargeRadius",0); surface.SetPropertyBlock(tint);
            warning.gameObject.SetActive(true); CombatSfx.PlaySwing(sound);
        }
        private void Flare()
        {
            if (SporesActive && FlatDistance(sporeField.position,lantern.transform.position)<=DispelRange)
            {
                HitImpactVfx.Spawn(sporeField.position + Vector3.up * .25f, Color.cyan);
                ClearSpores();
            }
            if (!Engaged || CurrentMove!=Move.Bloom || FlatDistance(transform.position,lantern.transform.position)>4.8f) return;
            CombatSfx.PlayCounter(sound); HitImpactVfx.Spawn(crown.position+Vector3.up*2,Color.cyan); Recover(2.6f);
        }
        protected override void Recover(float delay)
        {
            CurrentMove=Move.Rest; remaining=delay;
            warning.gameObject.SetActive(false); crown.localScale=Vector3.one;
            crown.localRotation=Quaternion.Euler(0,0,Enraged ? 12 : 0);
        }
        protected override void SetPhase(bool value)
        {
            Enraged=value; turn=0;
            if (!value) ClearSpores();
            foreach(var part in crownParts) part.SetPropertyBlock(value ? splitColor : null,2);
        }
        private void Fall()
        {
            Engaged=false; body.enabled=false; Recover(0); ClearSpores(); crown.localScale=new Vector3(1,.18f,1);
            CombatSfx.PlayKill(sound);
        }

        private void CreateSporeField()
        {
            var field = new GameObject("残留孢雾");
            sporeField = field.transform;
            sporeField.SetParent(transform, false);
            field.AddComponent<MeshFilter>().sharedMesh = disc;
            var fieldRenderer = field.AddComponent<MeshRenderer>();
            fieldRenderer.sharedMaterial = surface.sharedMaterial;
            fieldRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fieldRenderer.sortingOrder = -1;
            var color = new MaterialPropertyBlock();
            color.SetColor("_BaseColor",new Color(.68f,.94f,.28f,.76f));
            color.SetFloat("_ChargeRadius",-1);
            fieldRenderer.SetPropertyBlock(color);

            var gate = FindFirstObjectByType<SporeGate>();
            if (gate != null)
            {
                var mistObject = new GameObject("浮孢");
                mistObject.transform.SetParent(sporeField,false);
                sporeMist = mistObject.AddComponent<ParticleSystem>();
                sporeMist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = sporeMist.main;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.7f,1.35f);
                main.startSpeed = .28f;
                main.startSize = new ParticleSystem.MinMaxCurve(.32f,.65f);
                main.maxParticles = 24;
                main.scalingMode = ParticleSystemScalingMode.Shape;
                var emission = sporeMist.emission;
                emission.rateOverTime = 18;
                var shape = sporeMist.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = .87f;
                shape.rotation = new Vector3(-90,0,0);
                var fade = new Gradient();
                var spore = new Color(.7f,.84f,.38f);
                fade.SetKeys(new[]{new GradientColorKey(spore,0),new GradientColorKey(spore,1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.65f,.28f),new GradientAlphaKey(0,1)});
                var lifetime = sporeMist.colorOverLifetime;
                lifetime.enabled = true;
                lifetime.color = fade;
                mistObject.GetComponent<ParticleSystemRenderer>().sharedMaterial = gate.MistMaterial;
            }
            field.SetActive(false);
        }

        private void UpdateSpores()
        {
            if (!SporesActive) return;
            sporesRemaining -= Time.deltaTime;
            if (!SporesActive) { ClearSpores(); return; }
            if (FlatDistance(sporeField.position,hunter.transform.position)>sporeField.localScale.x)
            {
                exposure = 0;
                return;
            }
            exposure += Time.deltaTime;
            if (exposure < SporeTickInterval) return;
            exposure -= SporeTickInterval;
            hunter.TakeDamage(SporeDamage);
        }

        private void ClearSpores()
        {
            sporesRemaining = exposure = 0;
            if (sporeMist != null) sporeMist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if (sporeField != null) sporeField.gameObject.SetActive(false);
        }
        private static float FlatDistance(Vector3 a,Vector3 b) => new Vector2(a.x-b.x,a.z-b.z).magnitude;
    }
}
