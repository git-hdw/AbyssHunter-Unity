#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private FungalRusher forestRusher;

        private IEnumerator VerifyForestRusher(int area)
        {
            var rusher = FindObjectsByType<FungalRusher>(FindObjectsSortMode.None).Single();
            var enemyHealth = rusher.GetComponent<Health>();
            if (area == 2)
            {
                Check(rusher == forestRusher && enemyHealth.CurrentHealth == enemyHealth.MaximumHealth && !rusher.Rushing,
                    "母床复用林缘冲猎者，恢复生命且不带入旧冲锋");
                yield break;
            }
            forestRusher = rusher;
            if (!Environment.GetCommandLineArgs().Contains("--rusher-review")) yield break;

            var controller = rusher.GetComponent<EnemyController>();
            var companion = FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Single(other => other != controller);
            var hunter = player.GetComponent<Health>();
            var agent = rusher.GetComponent<NavMeshAgent>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var start = player.transform.position;
            int originalHealth = hunter.CurrentHealth;
            bool invulnerable = hunter.IsInvulnerable;
            Transform warning = rusher.transform.Find("菌角冲锋预警");
            var renderer = warning.GetComponent<Renderer>();
            var folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            var anchor = new Vector3(0, 0, 5f);
            var line = new Vector3(0, 1, 1.15f);
            GameObject cover = null;

            IEnumerator LockOnAt(Vector3 launch, Vector3 victim)
            {
                rusher.ResetAttack();
                Place(victim);
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                if (!NavMesh.SamplePosition(launch, out var foot, 1f, filter) || !agent.Warp(foot.position))
                    throw new InvalidOperationException("林缘冲锋起点不在导航内。");
                controller.SetTarget(player.transform, true);
                yield return Until(() => rusher.Preparing && renderer.enabled, "等待冲锋锁向及预警");
            }
            IEnumerator LockOn() => LockOnAt(anchor, line);

            try
            {
                companion.enabled = false;
                keyboard.MakeCurrent();
                hunter.SetInvulnerable(false);
                yield return LockOn();
                Vector3 origin = rusher.transform.position;
                Vector3 direction = warning.forward;
                Check(rusher.WarningLength > 4.5f && Vector3.Dot(direction, Vector3.back) > .96f,
                    $"冲猎者用地面直线锁定猎手（{rusher.WarningLength:F2} 米）");
                yield return new WaitForEndOfFrame(); WriteFrame(folder, "01-locked-charge");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(.95f);
                Check(rusher.Preparing && renderer.enabled && rusher.transform.position == origin && hunter.CurrentHealth == originalHealth,
                    "暂停冻结冲锋蓄势，猎手尚未受到伤害");
                GamePresentation.Current.Resume();
                yield return Until(() => rusher.Rushing, "等待冲猎者起步");
                yield return Until(() => !rusher.Rushing, "等待直线冲锋结束");
                float distance = Vector3.Dot(rusher.transform.position - origin, direction);
                Check(hunter.CurrentHealth == originalHealth - 18 && distance > 4.5f && !renderer.enabled && rusher.Committed,
                    $"实际突进 {distance:F2} 米，猎手生命 {originalHealth}→{hunter.CurrentHealth}，正面只受一次 18 点伤害");
                yield return new WaitForSeconds(.4f);
                Check(rusher.Committed && !rusher.Rushing && !rusher.Preparing && hunter.CurrentHealth == originalHealth - 18,
                    "收招期间留出反击窗口，无重复伤害");

                yield return LockOn();
                int afterHit = hunter.CurrentHealth;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForSeconds(.47f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Check(Vector3.Distance(player.transform.position, line) > 1.5f && Vector3.Dot(warning.forward, direction) > .999f,
                    "锁向后真实横移离开直线，冲猎者不再追踪");
                yield return Until(() => !rusher.Preparing && !rusher.Rushing, "等待侧移后的冲锋结束");
                Check(hunter.CurrentHealth == afterHit, "横移躲开整次冲锋");

                yield return LockOn();
                origin = rusher.transform.position;
                float unobstructed = rusher.WarningLength;
                cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cover.transform.position = new Vector3(0, 1, 3.05f);
                cover.transform.localScale = new Vector3(2, 3, .3f);
                Physics.SyncTransforms();
                yield return null;
                Check(rusher.WarningLength < unobstructed - 2f, "冲锋预警在实体掩体前缩短");
                yield return new WaitForEndOfFrame(); WriteFrame(folder, "02-blocked-charge");
                yield return Until(() => !rusher.Preparing && !rusher.Rushing, "等待掩体挡住冲锋");
                Check(hunter.CurrentHealth == afterHit && rusher.transform.position.z > cover.transform.position.z &&
                    Vector3.Distance(origin, rusher.transform.position) < 2f, "冲猎者在实体前停住，掩体后的猎手无伤");
                Destroy(cover);
                yield return null;

                yield return LockOnAt(new Vector3(-4, 0, 2.6f), new Vector3(-7.3f, 1, 2.6f));
                float edgeLength = rusher.WarningLength;
                origin = rusher.transform.position;
                Check(edgeLength > 3f && edgeLength < 5.5f, $"冲锋预警收在林缘导航边界（{edgeLength:F2} 米）");
                yield return Until(() => !rusher.Preparing && !rusher.Rushing, "等待冲锋抵达林缘");
                Check(agent.isOnNavMesh && rusher.transform.position.x > -9 &&
                    Vector3.Distance(origin, rusher.transform.position) <= edgeLength + .2f, "冲猎者在林缘导航内停步");

                yield return LockOn();
                origin = rusher.transform.position;
                enemyHealth.TakeDamage(1);
                yield return new WaitForSeconds(.4f);
                Check(!rusher.Preparing && !rusher.Rushing && !renderer.enabled && rusher.transform.position == origin,
                    "蓄势受伤时打断突进并撤除预警");
                yield return LockOn();
                enemyHealth.TakeDamage(1000);
                yield return null;
                Check(!rusher.Committed && !renderer.enabled, "死亡立即清除冲锋和预警");
            }
            finally
            {
                if (cover != null) Destroy(cover);
                InputSystem.RemoveDevice(keyboard);
                Place(start);
                hunter.RestoreHealth(originalHealth);
                hunter.SetInvulnerable(invulnerable);
                companion.enabled = true;
                companion.SetTarget(player.transform, true);
            }
        }
    }
}
#endif
