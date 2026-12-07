using System;
using AbyssHunter.Character;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.Inventory;
using AbyssHunter.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AbyssHunter.World
{
    public sealed class AbyssExpedition : MonoBehaviour
    {
        [SerializeField] private EnemyWaveSpawner encounters;
        [SerializeField] private PlayerMovement hunter;
        [SerializeField] private ItemData shard;
        [SerializeField] private PickupItem watchSupply;
        [SerializeField] private SporeGate sporeGate;
        [SerializeField] private TempleRuneGate templeGate;
        [SerializeField] private MyceliumTrail myceliumTrail;
        [SerializeField] private EncounterGuardian guardian;
        [SerializeField] private Transform core, beacon;
        [SerializeField] private GameObject coreVisual;
        [SerializeField] private Light[] returnLights;
        [SerializeField] private Renderer[] returnRunes;
        [SerializeField] private Light altarLight, beaconLight;
        [SerializeField] private Material awakenedRune;
        [SerializeField, Min(1)] private int requiredShards = 4;
        [SerializeField] private string levelTitle = "沉没遗迹";
        [SerializeField] private string[] objectives = { "穿过遗迹入口", "猎杀侵蚀守卫", "肃清核心祭坛" };
        [SerializeField] private string[] clearTitles = { "入口已肃清", "侵蚀守卫已猎杀", "核心封印已解除" };
        [SerializeField] private string[] clearDetails = { "拾取碎片，穿过断桥，追猎庭院中的守卫。", "它的微光仍在祭坛深处回响。继续追猎。", "靠近祭坛，按 E 取回深渊核心。" };
        public bool HasCore { get; private set; }
        public bool BeaconLit { get; private set; }
        public bool Extracted { get; private set; }
        public int DepositedShards { get; private set; }
        public int RequiredShards => requiredShards;
        public Transform Core => core;
        public Transform Beacon => beacon;
        public bool AtBeacon => CanReach(beacon);
        public int CarriedShards => inventory == null ? 0 : inventory.GetTotalQuantity(shard);
        public EncounterGuardian Guardian => guardian;
        private bool WavesCleared => encounters.CompletedEncounters == encounters.TotalWaves;
        private bool GuardianPending => WavesCleared && guardian != null && !guardian.Defeated;
        public bool HuntComplete => WavesCleared && !GuardianPending && (templeGate == null || templeGate.Open);
        public string Objective => templeGate != null && templeGate.Pending ? "解开三印封门" : GuardianPending ? guardianObjective : !WavesCleared ? objectives[Mathf.Min(encounters.CompletedEncounters, objectives.Length - 1)] : !HasCore ? "取回深渊核心" : !BeaconLit ? "点亮归途信标" : "撤离" + levelTitle;
        public string Detail => templeGate != null && templeGate.Pending ? templeGate.Instruction : GuardianPending ? (guardian.Engaged ? guardian.Instruction : guardian.ApproachHint) : encounters.EncounterUnderway ? CombatDetail() : !HuntComplete ? "沿微光前进，寻找猎物" : !HasCore ? "靠近祭坛，按 E 取回核心" : !BeaconLit ? $"碎片 {CarriedShards} / {requiredShards}  ·  返回入口" : "信标已点亮，按 E 撤离";
        private int lastThreatCount = -1;
        private string lastHint, combatDetail;

        private string CombatDetail()
        {
            int live = encounters.CountLiveThreats(out bool heavy, out bool caster, out bool shield, out bool rusher,
                out GraveSummoner summoner);
            if (live == 0)
                return encounters.EnemiesLeftInWave > encounters.ActiveEnemies ? "留意四周，守卫正在逼近" : "威胁已解除";
            string hint = (heavy, caster, shield, rusher) switch
            {
                (true, true, _, true) => "侧移避冲锋与火球，留意落锤",
                (true, _, _, true) => "侧移避冲锋，留意落锤",
                (_, true, _, true) => "侧移避开冲锋与火球",
                (_, _, _, true) => "横移避开冲锋，趁停步反击",
                (true, true, true, _) => "绕盾侧，躲锤避火",
                (true, _, true, _) => "绕盾侧，留意落锤",
                (_, true, true, _) => "绕盾侧，横移躲火",
                (_, _, true, _) => "绕至盾侧，或近身护焰破盾",
                (true, true, _, _) => "横移躲火，留意落锤",
                (true, false, _, _) => "躲开落锤，趁隙反击",
                (false, true, _, _) => "杖头聚火时横移",
                _ => "留意挥砍，闪避后反击"
            };
            if (summoner != null)
            {
                if (summoner.HasShade)
                {
                    live++;
                    hint = heavy ? "击倒召祭者清残影，留意落锤" : "击倒召祭者可驱散残影";
                }
                else hint = heavy ? "打断紫环召祭，留意落锤" : "紫环出现时打断召祭";
            }
            if (live != lastThreatCount || hint != lastHint)
            {
                lastThreatCount = live;
                lastHint = hint;
                combatDetail = $"场上敌人  {live}  /  {hint}";
            }
            return combatDetail;
        }
        public Transform Destination => templeGate != null && templeGate.Pending ? templeGate.Seal : GuardianPending ? guardian.transform : !HuntComplete ? encounters.NextApproach : !HasCore ? core : beacon;
        public string InteractionHint
        {
            get
            {
                if (templeGate != null)
                {
                    string hint = templeGate.Hint;
                    if (hint.Length > 0) return hint;
                }
                if (reliquary != null && reliquary.Hint.Length > 0) return reliquary.Hint;
                if (sporeGate != null && sporeGate.InReach) return sporeGate.Hint;
                if (myceliumTrail != null && myceliumTrail.Hint.Length > 0) return myceliumTrail.Hint;
                if (CanReach(core) && !HasCore) return GuardianPending ? guardianSealHint : HuntComplete ? "E  /  取回深渊核心" : $"核心仍被封印 · 先肃清全部 {encounters.TotalWaves} 处威胁";
                if (CanReach(beacon)) return !HasCore ? "归途信标沉寂 · 需要深渊核心" : BeaconLit ? "E  /  带着核心撤离" : CarriedShards >= requiredShards ? $"E  /  投入 {requiredShards} 枚碎片，点亮信标" : $"碎片不足 · 还需 {requiredShards-CarriedShards} 枚";
                return "";
            }
        }
        public event Action<string, string> Announced;
        public event Action Completed;
        private PlayerInventory inventory;
        private Health health;
        private TempleReliquary reliquary;
        private string guardianObjective, guardianSealHint;
        private AudioSource source;
        private AudioClip resonance;
        private void Awake()
        {
            inventory = hunter.GetComponent<PlayerInventory>(); health = hunter.GetComponent<Health>();
            source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false; source.volume = .35f;
            if (templeGate != null && guardian == null)
                guardian = templeGate.CreateGuardian(transform, core.position + new Vector3(0, -.1f, -3), health);
            if (templeGate != null)
            {
                var chamber = Resources.Load<GameObject>("TempleReliquary");
                reliquary = Instantiate(chamber, new Vector3(-6.8f,0,-6f), Quaternion.identity, transform).GetComponent<TempleReliquary>();
                reliquary.Bind(this, hunter.GetComponentInChildren<LastLight>(), inventory, shard);
            }
            if (guardian != null)
            {
                guardianObjective = "击败" + guardian.Title;
                guardianSealHint = "核心仍被封印 · " + guardianObjective;
            }
            resonance = MakeResonance();
            encounters.EncounterCompleted += OnAreaCleared;
        }
        private void OnAreaCleared(int area)
        {
            int index = Mathf.Clamp(area - 1, 0, clearTitles.Length - 1);
            string detail = clearDetails[index];
            if (area == 2 && watchSupply != null && watchSupply.isActiveAndEnabled && health.CurrentHealth < health.MaximumHealth)
                detail = "西侧小桥通往生命药水，补给后沿北桥回到主路。";
            if (templeGate != null && WavesCleared)
                Announce("日冕仪正在苏醒", "光轨将穿过内殿。留意仪轴停转的瞬间。");
            else Announce(clearTitles[index], detail);
        }
        private bool CanReach(Transform point) => hunter != null && Vector3.Distance(hunter.transform.position, point.position) < 2.8f;
        public bool TryInteract()
        {
            if (health == null || health.IsDead || Extracted || MatchResult.HasEnded || GamePresentation.BlocksGameplay) return false;
            if (templeGate != null && templeGate.TryTrace()) return true;
            if (reliquary != null && reliquary.TryCollect()) return true;
            if (!HasCore && HuntComplete && CanReach(core))
            {
                HasCore = true; coreVisual.SetActive(false);
                var atmosphere = GetComponent<AbyssAtmosphere>();
                if (atmosphere != null) atmosphere.RecoverCore();
                else
                {
                    altarLight.color = new Color(.2f, .9f, 1); altarLight.intensity = 6;
                    foreach (var lamp in returnLights) { lamp.color = new Color(.2f, .95f, 1); lamp.intensity = 3; }
                    foreach (var rune in returnRunes) rune.sharedMaterial = awakenedRune;
                }
                Announce("已取得深渊核心", reliquary != null ? "归途灯西侧，一轮残月随核心亮起。" : "归途的符文亮起了。返回入口，点亮信标。");
                return true;
            }
            if (!HasCore || !CanReach(beacon)) return false;
            if (!BeaconLit)
            {
                if (!inventory.TryConsume(shard, requiredShards)) return false;
                DepositedShards = requiredShards; BeaconLit = true;
                beaconLight.color = new Color(.3f, 1, .8f); beaconLight.intensity = 10;
                Announce("归途信标已点亮", "核心已稳定。再次按 E，完成撤离。");
            }
            else { Extracted = true; Completed?.Invoke(); }
            return true;
        }
        private void Announce(string title, string detail) { source.PlayOneShot(resonance); Announced?.Invoke(title, detail); }
        private void Update()
        {
            if (GamePresentation.BlocksGameplay || health == null || health.IsDead) return;
            if (coreVisual.activeSelf) coreVisual.transform.Rotate(0, 35 * Time.deltaTime, 0, Space.World);
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) TryInteract();
        }
        private static AudioClip MakeResonance()
        {
            const int rate = 24000; var samples = new float[rate*2];
            for (int i=0;i<samples.Length;i++) { float t=(float)i/rate; samples[i]=(Mathf.Sin(t*2*Mathf.PI*220)+Mathf.Sin(t*2*Mathf.PI*330)*.5f)*.2f*Mathf.Exp(-t*2)*Mathf.Min(t*30,1); }
            var clip=AudioClip.Create("遗迹共鸣",samples.Length,1,rate,false); clip.SetData(samples,0); return clip;
        }
        private void OnDestroy() { if(encounters!=null)encounters.EncounterCompleted-=OnAreaCleared; if(resonance!=null)Destroy(resonance); }
    }
}
