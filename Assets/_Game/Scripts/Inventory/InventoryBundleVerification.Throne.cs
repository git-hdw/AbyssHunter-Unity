#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.UI;
using AbyssHunter.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private IEnumerator VerifyThroneSummoner(EnemyWaveSpawner waves, UnityEngine.UI.Text threat)
        {
            var summoner = FindObjectsByType<GraveSummoner>(FindObjectsSortMode.None).Single();
            var shade = summoner.Shade;
            Check(!summoner.HasShade && waves.ActiveEnemies == 3, "断冠台起始仍有三名守军，残影在召祭前未出场");
            if (!Environment.GetCommandLineArgs().Contains("--summoner-review")) yield break;

            var source = summoner.GetComponent<Health>();
            var caster = summoner.GetComponent<RiftCaster>();
            var controller = summoner.GetComponent<EnemyController>();
            var agent = summoner.GetComponent<NavMeshAgent>();
            var retinue = FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Where(enemy => enemy != controller).ToArray();
            var seal = summoner.transform.Find("残影召祭环").GetComponent<Renderer>();
            var hunter = player.GetComponent<Health>();
            var folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            Vector3 before = player.transform.position;
            int startingHealth = hunter.CurrentHealth;
            bool wentInvulnerable = hunter.IsInvulnerable;
            bool shadeHit = false;
            Action<int> observe = amount => shadeHit |= amount == 8;
            hunter.DamageTaken += observe;
            try
            {
                foreach (var enemy in retinue) enemy.enabled = false;
                if (!agent.Warp(new Vector3(-4, .05f, 29))) throw new InvalidOperationException("召祭试位不在断冠台导航上。");
                Place(new Vector3(-4, 1, 24.5f));
                controller.SetTarget(player.transform, true);
                yield return Until(() => summoner.Preparing && seal.enabled, "等待紫环蓄势");
                yield return new WaitForEndOfFrame(); WriteFrame(folder, "01-summoning-seal");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(1.45f);
                Check(summoner.Preparing && seal.enabled && !summoner.HasShade, "暂停冻结召祭紫环与出现时机");
                GamePresentation.Current.Resume();
                source.TakeDamage(1);
                Check(!summoner.Preparing && !seal.enabled && !summoner.HasShade, "蓄势受伤会打断召祭");
                yield return Until(() => caster.InFlight, "等待打断后恢复火球攻击");
                Check(!summoner.HasShade, "打断后仍可正常发射火球");

                yield return Until(() => summoner.HasShade, "等待下一次召祭完成");
                var shadeHealth = shade.GetComponent<Health>();
                var shadeAgent = shade.GetComponent<NavMeshAgent>();
                Check(shadeHealth.CurrentHealth == 40 && shadeAgent.isOnNavMesh && !seal.enabled && waves.ActiveEnemies == 3,
                    "残影出现在可走地面，拥有独立生命，守军计数仍为三名");
                yield return null;
                yield return new WaitForEndOfFrame(); WriteFrame(folder, "02-summoned-shade");
                Check(threat.text.Contains("场上敌人  2") && threat.text.Contains("驱散残影"),
                    $"HUD 分别识别召祭者与残影并给出反制提示（{threat.text}）");

                hunter.SetInvulnerable(false);
                Place(shade.transform.position + shade.transform.forward * 1.45f);
                yield return Until(() => shadeHit, "等待残影真正命中猎手");
                Check(hunter.CurrentHealth < startingHealth, "残影能追击并造成实际 8 点近战伤害");
                hunter.SetInvulnerable(true);
                int drops = FindObjectsByType<PickupItem>(FindObjectsSortMode.None).Length;
                shadeHealth.TakeDamage(1000);
                yield return Until(() => !shade.gameObject.activeSelf, "等待击杀残影后收起");
                Check(FindObjectsByType<PickupItem>(FindObjectsSortMode.None).Length == drops && waves.EnemiesLeftInWave == 3,
                    "击杀残影没有掉落，也不推进守军清场");
                Place(new Vector3(-4, 1, 24.5f));
                yield return Until(() => summoner.HasShade, "等待残影复用");
                Check(summoner.Shade == shade && shadeHealth.CurrentHealth == 40, "下一次召祭复用同一残影并恢复生命");
                yield return Until(() => !summoner.HasShade, "等待残影自然消散");
                Check(!shade.gameObject.activeSelf && !shadeHealth.IsDead, "残影限时结束后自然消散");

                yield return Until(() => summoner.HasShade, "等待击杀召祭者前的残影");
                source.TakeDamage(1000);
                Check(!summoner.HasShade && !summoner.Preparing && !seal.enabled, "击倒召祭者立即驱散残影和仪式");
            }
            finally
            {
                hunter.DamageTaken -= observe;
                Place(before);
                hunter.RestoreHealth(startingHealth);
                hunter.SetInvulnerable(wentInvulnerable);
                foreach (var enemy in retinue)
                {
                    enemy.enabled = true;
                    enemy.SetTarget(player.transform, true);
                }
            }
        }

        private IEnumerator WalkThroneBridge()
        {
            var keys=InputSystem.AddDevice<Keyboard>();
            try
            {
                Place(new Vector3(3,1,6));
                keys.MakeCurrent();
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W));
                yield return Until(()=>player.transform.position.z>15,"走到余烬长桥中段");
                yield return new WaitForEndOfFrame(); WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)),"bridge");
                yield return Until(()=>player.transform.position.z>21.5f,"步行抵达断冠台");
                Check(player.transform.position.y>-.5f,"连续移动穿过悬桥抵达王座前庭");
            }
            finally { InputSystem.RemoveDevice(keys); }
        }
        private IEnumerator DuelSovereign(AbyssExpedition mission)
        {
            var boss=(ThroneSovereign)mission.Guardian;
            var hat=System.Array.Find(boss.GetComponentsInChildren<Renderer>(),r=>r.name=="Skeleton_Mage_Hat");
            Check(hat!=null && !hat.enabled && boss.GetComponentInChildren<SovereignCrown>()!=null,"断冠替换普通咒师帽");
            var hp=player.GetComponent<Health>();
            var lamp=player.GetComponentInChildren<LastLight>();
            var keys=InputSystem.AddDevice<Keyboard>(); var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                hp.RestoreFullHealth(); keys.MakeCurrent(); mouse.MakeCurrent();
                Place(mission.Core.position+Vector3.up);
                Check(!mission.TryInteract() && !mission.HuntComplete,"长夜火种仍由最终守卫封锁");
                Place(boss.transform.position+new Vector3(0,1,-1.7f));
                yield return Until(()=>boss.Current==ThroneSovereign.Spell.Brand,"等待第一枚烬印");
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.D));
                yield return Until(()=>boss.Current==ThroneSovereign.Spell.Rest,"横移避开烬印");
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                Check(hp.CurrentHealth==hp.MaximumHealth,"实际横移避开脚下烬印");
                Place(boss.transform.position+new Vector3(0,1,-1.7f));
                yield return Until(()=>boss.Current==ThroneSovereign.Spell.Crown,"等待王冠外扩");
                yield return Until(()=>boss.Current==ThroneSovereign.Spell.Rest,"等待王冠结算");
                Check(hp.CurrentHealth==hp.MaximumHealth,"贴身内圈避开王冠");
                bool broken=false; int swings=0;
                bool testEclipseRange=Environment.GetCommandLineArgs().Contains("--eclipse-reads");
                float end=Time.realtimeSinceStartup+60;
                while(!boss.Defeated && !hp.IsDead && Time.realtimeSinceStartup<end)
                {
                    if(boss.Enraged && !broken)
                    {
                        yield return Until(()=>boss.Current==ThroneSovereign.Spell.Eclipse && lamp.HasEnergy && lamp.CooldownRemaining==0,"等待永夜与灯火");
                        var breakMarker=boss.transform.Find("永夜护焰范围").GetComponent<Renderer>();
                        if (testEclipseRange)
                        {
                            yield return VerifyEclipseChoices(boss, lamp, hp, keys, breakMarker);
                            Place(boss.transform.position+new Vector3(0,1,-4.95f));
                            yield return Until(()=>boss.Current==ThroneSovereign.Spell.Eclipse && lamp.HasEnergy && lamp.CooldownRemaining==0,
                                "等待下一次永夜");
                            Check(breakMarker.enabled && boss.Instruction.StartsWith("按 F"), "进入内缘时明确提示可破夜");
                        }
                        yield return new WaitForEndOfFrame(); WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)),"eclipse");
                        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.F)); yield return null; yield return null;
                        InputSystem.QueueStateEvent(keys,new KeyboardState());
                        broken=boss.FlameBroken;
                        Check(broken && !boss.Vitality.IsInvulnerable && !breakMarker.enabled,
                            "近身 F 耗能破除永夜、移除内缘并暴露王印");
                        if (testEclipseRange) Place(boss.transform.position+new Vector3(0,1,-1.7f));
                    }
                    var aim=(Vector2)Camera.main.WorldToScreenPoint(boss.transform.position+Vector3.up*1.4f);
                    InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1,position=aim}); yield return new WaitForSeconds(.1f);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=aim}); yield return new WaitForSeconds(.35f); swings++;
                }
                Check(broken && boss.Defeated && mission.HuntComplete && !hp.IsDead,$"两阶段实战收回火种，猎剑输入 {swings} 次，剩余生命 {hp.CurrentHealth}");
            }
            finally { InputSystem.RemoveDevice(keys); InputSystem.RemoveDevice(mouse); hp.SetInvulnerable(true); }
        }

        private IEnumerator VerifyEclipseChoices(ThroneSovereign boss, LastLight lamp, Health hp, Keyboard keys, Renderer marker)
        {
            Place(boss.transform.position+new Vector3(0,1,-6.15f));
            yield return null;
            var color = new MaterialPropertyBlock();
            marker.GetPropertyBlock(color);
            Check(marker.enabled && color.GetColor("_BaseColor").g > .95f && boss.Instruction.Contains("进入青环"),
                "永夜同时显示青色破夜范围和进入指引");
            yield return new WaitForEndOfFrame();
            WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)),"eclipse-outside");
            int initial = hp.CurrentHealth, king = boss.Vitality.CurrentHealth;
            keys.MakeCurrent();
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.F));
            yield return null; yield return null;
            marker.GetPropertyBlock(color);
            Check(lamp.CooldownRemaining>0 && boss.Current==ThroneSovereign.Spell.Eclipse && !boss.FlameBroken &&
                color.GetColor("_BaseColor").g < .8f && boss.Instruction.Contains("退出紫圈"),
                "内缘外施放未能打断，护焰冷却时提示退出紫圈");
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.S));
            yield return Until(()=>player.transform.position.z<boss.transform.position.z-7.35f,"实际后撤离开紫圈");
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return Until(()=>boss.Current==ThroneSovereign.Spell.Rest,"等待永夜自然结算");
            Check(hp.CurrentHealth==initial && boss.Vitality.CurrentHealth==king+28 && !marker.enabled && !lamp.WardActive,
                "撤出紫圈可免伤，永夜完成后王回复 28 点生命并移除内缘");
        }
    }
}
#endif
