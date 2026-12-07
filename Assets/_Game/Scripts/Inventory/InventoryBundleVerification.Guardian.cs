#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.UI;
using AbyssHunter.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private IEnumerator VerifyGuardian(AbyssExpedition mission)
        {
            var boss=(FungalGuardian)mission.Guardian;
            var hp=player.GetComponent<Health>();
            var stand=boss.transform.position+new Vector3(0,1,-2);
            Place(mission.Beacon.position+Vector3.up); yield return null; yield return null;
            Check(!boss.Engaged && boss.Vitality.IsInvulnerable,"离开母床后守卫休眠，远处不能偷袭");
            Place(mission.Core.position+Vector3.up);
            Check(!mission.TryInteract() && !mission.HuntComplete,"清除守军仍须击败守卫才能取核");
            var keyboard=InputSystem.AddDevice<Keyboard>(); var mouse=InputSystem.AddDevice<Mouse>();
            var folder=Environment.GetCommandLineArgs().FirstOrDefault(s=>s.StartsWith("--guardian-capture="))?.Substring("--guardian-capture=".Length);
            try
            {
                hp.RestoreFullHealth(); keyboard.MakeCurrent();
                if(Environment.GetCommandLineArgs().Contains("--guardian-duel"))
                {
                    Place(stand);
                    yield return Until(()=>boss.Engaged,"等待正常开战");
                    Check(boss.Vitality.CurrentHealth==boss.Vitality.MaximumHealth && !hp.IsInvulnerable,"完整决斗从双方满血且可受击开始");
                    bool reachedSecond=false;
                    int presses=0;
                    float deadline=Time.realtimeSinceStartup+40;
                    while(!boss.Defeated && !hp.IsDead && Time.realtimeSinceStartup<deadline)
                    {
                        mouse.MakeCurrent();
                        var pointer=(Vector2)Camera.main.WorldToScreenPoint(boss.transform.position+Vector3.up*1.4f);
                        InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1,position=pointer});
                        yield return new WaitForSeconds(.09f);
                        InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});
                        yield return new WaitForSeconds(.35f);
                        reachedSecond|=boss.Enraged; presses++;
                    }
                    Check(boss.Defeated && reachedSecond && !hp.IsDead && mission.HuntComplete,
                        $"完整武器决斗通过两个阶段，攻击输入 {presses} 次，猎手剩余生命 {hp.CurrentHealth}");
                    yield break;
                }
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Roots,"守卫锁定地刺落点");
                GamePresentation.Current.ShowPause(); yield return new WaitForSecondsRealtime(1.1f);
                Check(boss.CurrentMove==FungalGuardian.Move.Roots && hp.CurrentHealth==100,"暂停冻结地刺前摇");
                GamePresentation.Current.Resume();
                if(folder!=null){yield return new WaitForEndOfFrame(); WriteFrame(folder,"01-roots");}
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Rest,"侧移避开地刺");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(hp.CurrentHealth==100 && !boss.SporesActive,"扎根阶段地刺可横移避开，结算后不留孢雾");
                Place(stand);
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Bloom,"守卫菌冠蓄势");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Rest,"护焰打断聚孢");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(player.GetComponentInChildren<LastLight>().CooldownRemaining>2.7f && hp.CurrentHealth==100,"近身 F 消耗灯火并提前打断聚孢");
                boss.Vitality.TakeDamage(boss.Vitality.MaximumHealth/2+1);
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Ring,"半血裂冠孢环");
                Check(boss.Enraged && boss.Engaged,"半血转入裂冠阶段");
                if(folder!=null){yield return new WaitForEndOfFrame(); WriteFrame(folder,"02-ring");}
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Rest,"在孢环内圈反击");
                Check(hp.CurrentHealth==100,"环形预警中央是安全区");
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Roots,"承受一次落点攻击");
                yield return Until(()=>boss.CurrentMove==FungalGuardian.Move.Rest,"落点结算");
                Check(hp.CurrentHealth==84 && boss.SporesActive,"裂冠地刺先造成 16 点伤害并留下孢雾");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(1.05f);
                Check(boss.SporesActive && hp.CurrentHealth==84,"暂停冻结孢雾和持续伤害");
                GamePresentation.Current.Resume();
                if(folder!=null){yield return new WaitForSeconds(.32f);yield return new WaitForEndOfFrame(); WriteFrame(folder,"03-lingering-spores");}
                yield return Until(()=>hp.CurrentHealth<84,"等待停留孢雾伤害");
                Check(hp.CurrentHealth==78,"持续停留孢雾损失 6 点生命");
                var lantern=player.GetComponentInChildren<LastLight>();
                Place(stand+Vector3.back*2.32f);
                yield return Until(()=>lantern.CooldownRemaining==0 && lantern.HasEnergy,"等待护焰就绪");
                Check(hp.CurrentHealth==78 && boss.SporesActive,"走出孢雾后停止受伤");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));
                yield return Until(()=>!boss.SporesActive,"从孢雾外按 F 驱散");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(lantern.CooldownRemaining>3f,"近处驱散孢雾沿用护焰冷却");
                if(folder!=null){yield return new WaitForEndOfFrame(); WriteFrame(folder,"04-dispersed");}
                Place(stand);
                hp.SetInvulnerable(true);
                yield return Until(()=>boss.SporesActive,"等待下一处孢雾");
                boss.Vitality.TakeDamage(boss.Vitality.CurrentHealth-1);
                mouse.MakeCurrent();
                var aim=(Vector2)Camera.main.WorldToScreenPoint(boss.transform.position+Vector3.up*1.4f);
                InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1,position=aim}); yield return null; yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=aim});
                yield return Until(()=>boss.Defeated,"武器输入与动画命中击败守卫");
                Check(mission.HuntComplete && !boss.Engaged && !boss.SporesActive && !boss.GetComponent<Collider>().enabled,
                    "击败守卫解除核心封印并清除孢雾与实体阻挡");
            }
            finally { InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keyboard); hp.SetInvulnerable(true); }
        }
    }
}
#endif
