using AbyssHunter.Combat;
using AbyssHunter.World;
using UnityEngine;

namespace AbyssHunter.Enemy
{
    public sealed class ThroneSovereign : EncounterGuardian
    {
        public enum Spell { Rest, Brand, Crown, Eclipse }
        [SerializeField] private LastLight lantern;
        [SerializeField] private MeshFilter warning;
        [SerializeField] private Animator figure;
        private Mesh disc, ring;
        private const float EclipseRadius = 7f;
        private const float BreakRadius = 5f;
        private Mesh breakOutline;
        private Renderer breakMarker;
        private MaterialPropertyBlock breakTint;
        private bool markerReady;
        private SovereignCrown crown;
        private Renderer surface;
        private MaterialPropertyBlock ink;
        private float remaining, duration, radius;
        private Vector3 center;
        private int turn;
        internal Spell Current { get; private set; }
        internal bool FlameBroken { get; private set; }
        private bool WardReady => lantern.HasEnergy && lantern.CooldownRemaining <= 0;
        private bool WithinBreakRadius
        {
            get
            {
                Vector3 offset = hunter.transform.position - transform.position;
                return offset.x * offset.x + offset.z * offset.z <= BreakRadius * BreakRadius;
            }
        }
        public override string Title => "无灯之王";
        public override string ApproachHint => "走近黑曜王座，终止长夜";
        public override string PhaseTitle => Enraged ? "无灯之王  /  永夜" : "无灯之王  /  加冕";
        public override string Instruction => Current switch {
            Spell.Brand => "烬印锁定脚下 · 离开圆印",
            Spell.Crown => "王冠外扩 · 贴身进入内圈",
            Spell.Eclipse when !WardReady => "护焰未就绪 · 退出紫圈",
            Spell.Eclipse when !WithinBreakRadius => "进入青环 · 按 F 打断疗伤",
            Spell.Eclipse => "按 F 破夜 · 打断疗伤",
            _ => FlameBroken ? "永夜破碎 · 乘隙反击" : "王印消退 · 近身反击"
        };

        protected override void Awake()
        {
            base.Awake();
            crown=SovereignCrown.Fit(figure);
            disc=GuardianWarningMesh.Create(0);
            ring=GuardianWarningMesh.Create(.42f);
            surface=warning.GetComponent<Renderer>(); ink=new MaterialPropertyBlock();
            warning.gameObject.SetActive(false);
            var marker = new GameObject("永夜护焰范围");
            marker.transform.SetParent(transform,false);
            marker.transform.position = transform.position + Vector3.up * .145f;
            marker.transform.localScale = Vector3.one * BreakRadius;
            breakOutline = GuardianWarningMesh.Create(.9f);
            marker.AddComponent<MeshFilter>().sharedMesh = breakOutline;
            breakMarker = marker.AddComponent<MeshRenderer>();
            breakMarker.sharedMaterial = surface.sharedMaterial;
            breakMarker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            breakMarker.sortingOrder = 1;
            breakTint = new MaterialPropertyBlock();
            breakMarker.enabled = false;
        }
        private void OnEnable() { lantern.WardCast+=BreakEclipse; health.Died+=Fall; hunter.Died+=HideBreakMarker; }
        private void OnDisable() { lantern.WardCast-=BreakEclipse; health.Died-=Fall; hunter.Died-=HideBreakMarker; HideBreakMarker(); }
        private void OnDestroy() { Destroy(disc); Destroy(ring); Destroy(breakOutline); }
        protected override void SetPhase(bool secondPhase) { Enraged=secondPhase; turn=0; crown.SetBroken(secondPhase); }
        protected override void Recover(float durationSeconds)
        {
            Current=Spell.Rest; remaining=durationSeconds; FlameBroken=false;
            warning.gameObject.SetActive(false); health.SetInvulnerable(false);
            HideBreakMarker();
        }
        protected override void AdvanceMove()
        {
            remaining-=Time.deltaTime;
            if (Current==Spell.Rest)
            {
                if (remaining<=0) Cast();
                return;
            }
            ink.SetFloat("_ChargeRadius", Mathf.Clamp01(1-remaining/duration));
            surface.SetPropertyBlock(ink);
            if (Current == Spell.Eclipse && markerReady != WardReady) PaintBreakMarker();
            if (remaining>0) return;
            Vector3 delta=hunter.transform.position-center; delta.y=0;
            if (delta.sqrMagnitude<=radius*radius && (Current!=Spell.Crown || delta.magnitude>=radius*.42f))
            {
                if (Current == Spell.Eclipse) hunter.TakeDamage(24);
                else hunter.TakeCombatHit(16);
            }
            if (Current==Spell.Eclipse) health.Heal(28);
            CombatSfx.PlayHit(sound); HitImpactVfx.Spawn(center+Vector3.up*.4f, Color.magenta);
            Recover(Enraged ? 1.15f : 1.55f);
        }
        private void Cast()
        {
            Current=Enraged ? (turn%3==0 ? Spell.Eclipse : turn%3==1 ? Spell.Brand : Spell.Crown)
                : (turn%2==0 ? Spell.Brand : Spell.Crown);
            turn++;
            bool brand=Current==Spell.Brand, eclipse=Current==Spell.Eclipse;
            center=brand ? hunter.transform.position : transform.position;
            center.y=transform.position.y+.12f;
            duration=remaining=eclipse ? 2.1f : brand ? 1.05f : 1.35f;
            radius=eclipse ? EclipseRadius : brand ? 2.15f : 5.6f;
            warning.transform.position=center; warning.transform.localScale=Vector3.one*radius;
            warning.sharedMesh=Current==Spell.Crown ? ring : disc;
            ink.SetColor("_BaseColor",eclipse ? new Color(.8f,.19f,1,.88f) : new Color(1,.37f,.12f,.88f));
            ink.SetFloat("_ChargeRadius",0); surface.SetPropertyBlock(ink);
            warning.gameObject.SetActive(true); health.SetInvulnerable(eclipse);
            if (eclipse)
            {
                PaintBreakMarker();
                breakMarker.enabled = true;
            }
            Vector3 facing=hunter.transform.position-transform.position; facing.y=0;
            if(facing.sqrMagnitude>.001f) figure.transform.rotation=Quaternion.LookRotation(facing);
            figure.CrossFadeInFixedTime("ReleaseFire",.12f);
            CombatSfx.PlaySwing(sound);
        }
        private void BreakEclipse()
        {
            if (Current!=Spell.Eclipse || !WithinBreakRadius) return;
            Recover(3.2f); FlameBroken=true;
            CombatSfx.PlayCounter(sound); HitImpactVfx.Spawn(transform.position+Vector3.up*2,Color.cyan);
        }
        private void Fall()
        {
            crown.gameObject.SetActive(false);
            Engaged=false; body.enabled=false; warning.gameObject.SetActive(false);
            HideBreakMarker();
            Current=Spell.Rest; figure.CrossFadeInFixedTime("Death_A",.12f); CombatSfx.PlayKill(sound);
        }

        private void PaintBreakMarker()
        {
            markerReady = WardReady;
            breakTint.SetColor("_BaseColor",markerReady ? new Color(.2f,1f,.86f,.92f) : new Color(.65f,.61f,.78f,.46f));
            breakTint.SetFloat("_ChargeRadius",-1);
            breakMarker.SetPropertyBlock(breakTint);
        }

        private void HideBreakMarker()
        {
            if (breakMarker != null) breakMarker.enabled = false;
        }
    }
}
