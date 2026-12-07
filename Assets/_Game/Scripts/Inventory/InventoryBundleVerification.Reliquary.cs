#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using AbyssHunter.UI;
using AbyssHunter.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private IEnumerator InspectSealedReliquary()
        {
            var chamber=FindFirstObjectByType<TempleReliquary>();
            var origin=player.transform.position;
            var entrance=chamber.Threshold.position;
            Place(new Vector3(entrance.x,1,entrance.z+1.3f));
            yield return VerifyDepartureWard();
            Check(!chamber.Open && chamber.Hint.Contains("凹痕"),"未取核时在残月前释出护焰仍保持封闭");
            var keyboard=InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.S));
                yield return new WaitForSeconds(.75f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(player.transform.position.z > entrance.z,"封石碰撞阻止提前步入密室");
                yield return null;
            }
            finally { InputSystem.RemoveDevice(keyboard); Place(origin); }
        }

        private IEnumerator VisitReliquary(AbyssExpedition mission)
        {
            var chamber=FindFirstObjectByType<TempleReliquary>();
            var lamp=player.GetComponentInChildren<LastLight>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var entrance=chamber.Threshold.position;
            var folder=Path.GetDirectoryName(Path.GetFullPath(reportPath));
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
                Place(new Vector3(entrance.x,1,entrance.z+1.3f));
                yield return Until(()=>lamp.HasEnergy && lamp.CooldownRemaining==0,"等待月纹前护焰");
                yield return new WaitForSeconds(.55f);
                Check(mission.InteractionHint.Contains("启龛"),"核心在身时残月提示用护焰启龛");
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"moon-seal");
                GamePresentation.Current.ShowPause(); yield return Tap(Key.F);
                Check(!chamber.Open && lamp.CooldownRemaining==0,"暂停时 F 不开启石龛");
                GamePresentation.Current.Resume();
                yield return Tap(Key.F);
                yield return Until(()=>chamber.Open,"等待石龛封顶下沉");
                Check(lamp.CooldownRemaining>0,"近身实际 F 消耗护焰并打开石龛");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.S));
                yield return Until(()=>player.transform.position.z<chamber.Altar.position.z+.9f,"步行进入石龛");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return new WaitForSeconds(.3f);
                int before=mission.CarriedShards;
                Check(mission.InteractionHint.Contains("供奉"),"走到供台可收取供奉");
                yield return new WaitForEndOfFrame(); WriteFrame(folder,"keepers-offering");
                yield return Tap(Key.E); yield return Tap(Key.E);
                Check(chamber.Emptied && mission.CarriedShards==before+2 && chamber.Hint.Contains("遗刻"),"重复 E 只收两枚碎片，空龛留下守灯人遗刻");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                yield return Until(()=>player.transform.position.z>entrance.z+1,"步行离开石龛");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
                Check(mission.HasCore && !mission.BeaconLit,"完整往返后仍可到归途灯交费");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }
    }
}
#endif
