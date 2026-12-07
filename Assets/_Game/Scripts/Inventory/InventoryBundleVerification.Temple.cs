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
        private TempleShieldbearer courtyardShield;

        private IEnumerator VerifyTempleShieldbearer(int area)
        {
            var defender = FindObjectsByType<TempleShieldbearer>(FindObjectsSortMode.None).Single();
            var health = defender.GetComponent<Health>();
            var controller = defender.GetComponent<EnemyController>();
            var barrier = defender.transform.Find("石印符盾");
            if (area == 2)
            {
                Check(defender == courtyardShield && health.CurrentHealth == health.MaximumHealth && defender.Guarding,
                    "内殿复用同一仪卫，恢复生命和符盾");
                yield break;
            }
            courtyardShield = defender;
            if (!Environment.GetCommandLineArgs().Contains("--shield-review")) yield break;

            var companion = FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Single(enemy => enemy != controller);
            var agent = defender.GetComponent<NavMeshAgent>();
            var lantern = player.GetComponentInChildren<LastLight>();
            var attack = player.GetComponent<PlayerMeleeAttack>();
            var impactSound = defender.GetComponents<AudioSource>().Single(source => Mathf.Approximately(source.volume, .45f));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var start = player.transform.position;
            var anchor = defender.transform.position;
            float floorHeight = start.y;
            var facing = Quaternion.LookRotation(Vector3.back);
            var folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            bool turns = agent.updateRotation;
            bool moves = agent.updatePosition;
            int swings = 0;
            int hits = 0;
            Action attacked = () => swings++;
            Action<bool> hit = _ => hits++;
            attack.Attacked += attacked;
            attack.HitConfirmed += hit;

            void Stand(Vector3 direction, float distance)
            {
                Vector3 spot = anchor + direction * distance;
                spot.y = floorHeight;
                Place(spot);
                Physics.SyncTransforms();
            }
            IEnumerator Swing()
            {
                mouse.MakeCurrent();
                int before = swings;
                Vector2 aim = Camera.main.WorldToScreenPoint(defender.GetComponent<Collider>().bounds.center);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1, position = aim });
                yield return Until(() => swings > before, "等待实际攻击输入");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = aim });
            }

            try
            {
                companion.enabled = false;
                agent.updatePosition = false;
                Stand(Vector3.back, 2.08f);
                controller.SetTarget(player.transform, true);
                agent.updateRotation = false;
                defender.transform.rotation = facing;
                yield return Until(() => defender.Guarding && barrier.gameObject.activeSelf, "等待石印符盾显示");
                yield return new WaitForSeconds(.4f);
                yield return new WaitForEndOfFrame(); WriteFrame(folder, "01-raised-shield");

                int before = health.CurrentHealth;
                yield return Swing();
                yield return Until(() => impactSound.isPlaying || health.CurrentHealth < before, "等待符盾抵挡实际命中");
                Check(health.CurrentHealth == before && hits == 0 && impactSound.isPlaying, "正面命中发出盾响且不扣血");
                yield return new WaitForSeconds(.92f);
                Stand(Vector3.left, 2.08f);
                yield return new WaitForSeconds(.42f);
                Check(defender.Guarding && Quaternion.Angle(defender.transform.rotation, facing) < 1f, "绕侧时符盾仍在正面");
                yield return Swing();
                yield return Until(() => health.CurrentHealth < before, "等待侧面武器命中");
                Check(hits == 1, "侧面武器攻击正常命中");

                Stand(Vector3.back, 2.08f);
                yield return Until(() => lantern.CooldownRemaining == 0 && lantern.HasEnergy, "等待护焰就绪");
                yield return new WaitForSeconds(.95f);
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return Until(() => !defender.Guarding && !barrier.gameObject.activeSelf, "等待 F 破盾");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Check(lantern.CooldownRemaining > 3f, "近身 F 破盾使用原有护焰冷却和灯火");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(.35f);
                Check(!defender.Guarding, "暂停时破盾窗口保持打开");
                GamePresentation.Current.Resume();
                yield return new WaitForEndOfFrame(); WriteFrame(folder, "02-broken-shield");
                before = health.CurrentHealth;
                yield return Swing();
                yield return Until(() => health.CurrentHealth < before, "等待破盾后的正面命中");
                Check(hits == 2, "护焰破盾后同一武器可从正面命中");
                yield return Until(() => defender.Guarding, "等待符盾恢复");
                Stand(Vector3.back, 1.55f);
                yield return Until(() => controller.BladeCommitted, "等待石印仪卫出刀");
                Check(!defender.Guarding, "仪卫挥砍期间解除正面防护");
                yield return Until(() => controller.CurrentState == EnemyState.Recovery, "等待仪卫收刀");
                Check(!defender.Guarding, "仪卫收刀时仍有反击窗口");
                health.TakeDamage(1000);
                yield return null;
                Check(!defender.Guarding && !barrier.gameObject.activeSelf, "死亡立即解除正面防护和符盾显示");
            }
            finally
            {
                attack.Attacked -= attacked;
                attack.HitConfirmed -= hit;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                agent.updatePosition = moves;
                agent.updateRotation = turns;
                Place(start);
                companion.enabled = true;
                companion.SetTarget(player.transform, true);
            }
        }

        private IEnumerator DuelSolarGuardian(AbyssExpedition mission)
        {
            var boss = (AbyssHunter.Enemy.SolarGuardian)mission.Guardian;
            var hp = player.GetComponent<Health>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Vector3 stand = boss.transform.position + new Vector3(0, 1, -1.65f);
            string folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            try
            {
                hp.RestoreFullHealth();
                Place(mission.Core.position + Vector3.up);
                Check(!mission.TryInteract() && mission.Objective == "击败圣殿守卫", "守军清除后圣殿守卫仍封锁核心");
                Place(stand);
                yield return Until(()=>boss.Charging, "等待首道日轮光轨");
                int sealedHealth = boss.Vitality.CurrentHealth;
                boss.Vitality.TakeDamage(30);
                Check(sealedHealth==240 && boss.Vitality.CurrentHealth==sealedHealth, "仪轴闭合时守卫不受伤");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(1.3f);
                Check(boss.Charging && hp.CurrentHealth==hp.MaximumHealth, "暂停冻结日轮蓄力");
                GamePresentation.Current.Resume();
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"sun-meridian");
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
                yield return Until(()=>!boss.Charging,"横移离开光轨");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(hp.CurrentHealth==hp.MaximumHealth,"侧移可避开锁向的首道光轨");
                Place(stand);
                mouse.MakeCurrent();
                bool doubleMeridian=false;
                bool sawPhase=false;
                bool brokeSequence=false;
                int swings=0;
                float deadline=Time.realtimeSinceStartup+55;
                while(!boss.Defeated && !hp.IsDead && Time.realtimeSinceStartup<deadline)
                {
                    if (boss.Enraged && !sawPhase)
                    {
                        sawPhase=true;
                        yield return Until(()=>boss.Instruction.StartsWith("余辉"),"等待第二道垂直光轨");
                        doubleMeridian=boss.Charging;
                        yield return new WaitForEndOfFrame(); WriteFrame(folder,"sun-cross");
                        yield return Until(()=>!boss.Charging, "等待双轨结束");
                        yield return Until(()=>boss.Charging && boss.ChargeRemaining < .48f, "等待下一次首轨格挡");
                        int beforeWard = hp.CurrentHealth;
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));
                        yield return null; yield return null;
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        yield return Until(()=>!boss.Charging, "等待护焰截断连招");
                        brokeSequence=hp.CurrentHealth==beforeWard && player.GetComponentInChildren<LastLight>().JustBlocked;
                    }
                    if (boss.Charging) { yield return null; continue; }
                    var aim=(Vector2)Camera.main.WorldToScreenPoint(boss.transform.position+Vector3.up*1.4f);
                    InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1,position=aim});
                    yield return new WaitForSeconds(.1f);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=aim});
                    yield return new WaitForSeconds(.32f);
                    swings++;
                }
                Check(brokeSequence, "实际 F 格挡双轨首击可截断追击并提前反击");
                Check(doubleMeridian && hp.CurrentHealth<hp.MaximumHealth, "半血后第一道灼线命中，第二道垂直光轨独立预警");
                Check(boss.Defeated && !hp.IsDead && mission.HuntComplete && !boss.GetComponent<Collider>().enabled,
                    $"实际输入 {swings} 次击败圣殿守卫，猎手剩余生命 {hp.CurrentHealth}，核心解封");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
                hp.SetInvulnerable(true);
            }
        }
        private IEnumerator OpenTempleSeal(AbyssExpedition mission)
        {
            var gate = FindFirstObjectByType<TempleRuneGate>();
            var lamp = player.GetComponentInChildren<LastLight>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var health = player.GetComponent<Health>();
            bool invulnerable = health.IsInvulnerable;
            var folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            try
            {
                keyboard.MakeCurrent();
                IEnumerator Tap(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                    yield return null; yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null; yield return null;
                }
                Vector3 At(int i) => gate.Inscription(i).position + Vector3.back * 1.3f + Vector3.up*.3f;
                var marks = gate.GetComponentsInChildren<Renderer>().Where(mark=>mark.name=="门印").OrderBy(mark=>mark.transform.localPosition.x).ToArray();
                var transfer = gate.GetComponentsInChildren<LineRenderer>().Single(line=>line.name=="三印导光");
                var dormant = gate.Inscription(0).GetComponentInChildren<Renderer>().sharedMaterial;
                bool MarksMatch(int lit) => marks.Length == 3 && marks.Select((mark,i)=>
                    (mark.sharedMaterial!=dormant)==(i<lit) &&
                    mark.sharedMaterial==gate.Inscription(i).GetComponentInChildren<Renderer>().sharedMaterial).All(matches=>matches);
                Place(gate.Seal.position+Vector3.back*2);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                yield return new WaitForSeconds(.9f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(gate.Pending && !gate.Open && player.transform.position.z < gate.Seal.position.z,"封门有碰撞，走路不能提前进入内殿");
                Check(MarksMatch(0) && !transfer.enabled,"外庭肃清后，封门和三座石柱仍显示未接通");
                Place(gate.Seal.position+Vector3.back*4.3f);
                yield return new WaitForSeconds(.35f);
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"01-dormant-runes");
                Place(At(0)); yield return Tap(Key.E);
                yield return new WaitForSeconds(.21f);
                bool firstTransfer = transfer.enabled;
                Vector3 transferHead = transfer.GetPosition(transfer.positionCount-1);
                Check(MarksMatch(1) && firstTransfer && transferHead.z>gate.Inscription(0).position.z+.6f,
                    "接通一纹后只点亮左侧门印，导光从石柱向封门传递");
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"02-rune-transfer");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(.65f);
                Check(firstTransfer && transfer.enabled && transfer.GetPosition(transfer.positionCount-1)==transferHead,
                    "暂停时门印导光保持当前位置");
                GamePresentation.Current.Resume();
                health.SetInvulnerable(false);
                int initialHealth = health.CurrentHealth;
                Place(At(2)); yield return Tap(Key.E);
                Check(gate.Lit==0 && !gate.Open && gate.Instruction.Contains("反噬") && MarksMatch(0) && !transfer.enabled,
                    "错序同时熄灭石柱和门印，清除导光并预告反噬");
                GamePresentation.Current.ShowPause();
                float pausedWarning = gate.WarningRemaining;
                yield return Tap(Key.E);
                yield return new WaitForSecondsRealtime(1.35f);
                Check(pausedWarning > 0 && gate.WarningRemaining == pausedWarning && gate.Lit==0 && health.CurrentHealth==initialHealth,"暂停冻结光圈和判定");
                GamePresentation.Current.Resume();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.S));
                yield return Until(()=>gate.WarningRemaining == 0,"步行离开反噬");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(Vector3.Distance(At(2),player.transform.position)>2.4f && health.CurrentHealth==initialHealth,"后撤走出锁定位置可避开反噬");
                Place(At(2)); yield return Tap(Key.E);
                float beforeRepeat = gate.WarningRemaining;
                yield return Tap(Key.E);
                Check(beforeRepeat > 0 && gate.WarningRemaining < beforeRepeat,"预警中再次按 E 不会重新计时");
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"trap-windup");
                yield return Until(()=>gate.WarningRemaining == 0,"等待原地反噬");
                yield return new WaitForSeconds(.35f);
                Check(health.CurrentHealth==initialHealth-16,"原地承受一次反噬，扣除 16 点生命");
                yield return Until(()=>lamp.HasEnergy && lamp.CooldownRemaining==0,"等待反噬前护焰");
                yield return Tap(Key.E);
                yield return Until(()=>gate.WarningRemaining <= .45f,"等待光圈收束");
                yield return Tap(Key.F);
                yield return Until(()=>gate.WarningRemaining == 0,"等待护焰接住反噬");
                Check(lamp.JustBlocked && !lamp.WardActive && health.CurrentHealth==initialHealth-16,"收束时按 F 可抵消反噬并消耗本次守护");
                health.SetInvulnerable(invulnerable);
                for(int i=0;i<3;i++)
                {
                    Place(At(i));
                    Check(mission.InteractionHint.Contains("举灯"),"近处石柱给出举灯交互");
                    yield return Tap(Key.E);
                    Check(gate.Lit==i+1 && !gate.Open && MarksMatch(i+1),"按正确次序接通石柱与门印 "+(i+1));
                }
                Place(new Vector3(-3,1,4));
                yield return Until(()=>lamp.HasEnergy && lamp.CooldownRemaining==0,"等待护焰");
                yield return Tap(Key.F);
                Check(!gate.Open && gate.Pending,"远离封门施放护焰不会开门");
                Place(gate.Seal.position+Vector3.back*2.2f);
                yield return new WaitForSeconds(.7f);
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"sealed");
                yield return Until(()=>lamp.HasEnergy && lamp.CooldownRemaining==0,"等待封门前护焰");
                float energy=lamp.Energy;
                yield return Tap(Key.F);
                yield return Until(()=>gate.Open,"等待石门沉降");
                Check(lamp.Energy<energy-38 && !gate.Pending,"三印接通后近身护焰耗能，石门沉降并放行");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                yield return Until(()=>player.transform.position.z>gate.Seal.position.z+2,"步行穿过三印门");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return new WaitForSeconds(.4f);
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"inner-court");
                Check(mission.Objective=="夺回日冕圣坛","穿过门后进入内殿战斗目标");
            }
            finally
            {
                health.SetInvulnerable(invulnerable);
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
#endif
