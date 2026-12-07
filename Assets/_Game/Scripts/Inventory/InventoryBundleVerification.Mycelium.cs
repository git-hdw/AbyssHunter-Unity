#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.UI;
using AbyssHunter.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private IEnumerator ExploreMyceliumTrail(PlayerInventory inventory, AbyssExpedition mission)
        {
            var trail = FindFirstObjectByType<MyceliumTrail>();
            var pickup = trail.GetComponentInChildren<PickupItem>(true);
            var potion = pickup.Item;
            Check(!trail.Revealed && !pickup.gameObject.activeInHierarchy && potion.ItemId == "health_potion",
                "未发现的营地不提供拾取，奖励为生命药水");
            int before = inventory.GetTotalQuantity(potion);
            int shards = mission.CarriedShards;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            string capture = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--trail-capture="))?.Substring("--trail-capture=".Length);
            try
            {
                keyboard.MakeCurrent();
                Place(new Vector3(-5,1,-1));
                yield return Walk(Key.A, () => player.transform.position.x < -7.2f, "接近微光菌芽");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(1.25f);
                Check(!trail.Revealed, "暂停时菌脉停止显现");
                GamePresentation.Current.Resume();
                yield return Until(() => trail.Revealed, "随身灯照亮栈菌");
                Check(pickup.gameObject.activeInHierarchy, "灯照后开启可走的栈菌并显出营地");
                if (capture != null) { yield return new WaitForEndOfFrame(); WriteFrame(capture,"01-crossing"); }
                yield return Walk(Key.A, () => player.transform.position.x < -14.4f, "沿栈菌西行");
                yield return Walk(Key.W, () => player.transform.position.z > .3f, "沿弯道北转");
                yield return Walk(Key.A, () => player.transform.position.x < -17.5f, "抵达营地");
                yield return Walk(Key.W, () => player.transform.position.z > 1.15f, "接触药水");
                yield return Until(() => pickup == null, "药水拾取完成");
                Check(inventory.GetTotalQuantity(potion) == before + 1 && mission.CarriedShards == shards &&
                    mission.InteractionHint.Contains("旧灯座"), "发现刻字并获得一瓶药，碎片数保持正确");
                if (capture != null) { yield return new WaitForSeconds(.4f); yield return new WaitForEndOfFrame(); WriteFrame(capture,"02-camp"); }
                var hp = player.GetComponent<Health>();
                hp.SetInvulnerable(false); hp.TakeDamage(40); hp.SetInvulnerable(true);
                int injured = hp.CurrentHealth;
                int slot = Enumerable.Range(0,inventory.Slots.Count).First(i => !inventory.Slots[i].IsEmpty && potion.HasSameIdentity(inventory.Slots[i].Item));
                Check(inventory.TryUseSlot(slot) && hp.CurrentHealth == injured + 30 && inventory.GetTotalQuantity(potion) == before,
                    "探索药水可从背包使用，恢复 30 生命");
                yield return Walk(Key.S, () => player.transform.position.z < -.7f, "离开遗灯");
                yield return Walk(Key.D, () => player.transform.position.x > -7.5f, "原路返回主关卡");
                Check(trail.Revealed && trail.GetComponentInChildren<PickupItem>(true) == null && player.transform.position.y > .5f,
                    "连续移动往返，营地不会重复出药");
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            IEnumerator Walk(Key key, Func<bool> arrived, string description)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return Until(arrived, description);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
        }
    }
}
#endif
