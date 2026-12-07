#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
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
        private IEnumerator VerifyPerfectDodge()
        {
            var brute = FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Single(e => e.IsHeavy);
            var health = player.GetComponent<Health>();
            var lamp = player.GetComponentInChildren<LastLight>();
            var ui = GamePresentation.Current;
            var label = ui.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "Dodge");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var start = player.transform.position;
            bool wasInvulnerable = health.IsInvulnerable;
            int captureRate = Time.captureFramerate;
            int initialHealth = health.CurrentHealth;
            int perfectDodges = 0;
            void CountDodge() => perfectDodges++;

            IEnumerator RollOnSlam(float lead, bool ward)
            {
                Place(brute.transform.position + Vector3.back * 2.55f);
                yield return Until(() => brute.CurrentState == EnemyState.Windup &&
                    brute.PhaseElapsed >= brute.HeavyAttack.trackingTime, "等待重锤锁向");
                Place(brute.transform.position + brute.transform.forward * 2.55f);
                Vector3 toward = -brute.transform.forward;
                var camera = Camera.main.transform;
                Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
                float front = Vector3.Dot(toward, forward), side = Vector3.Dot(toward, right);
                Key direction = Mathf.Abs(front) > Mathf.Abs(side) ? (front > 0 ? Key.W : Key.S) : (side > 0 ? Key.D : Key.A);
                yield return Until(() => brute.CurrentState == EnemyState.Windup &&
                    brute.HeavyAttack.windup - brute.PhaseElapsed <= lead, "等待落锤前的闪避时机");
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard,
                    ward ? new KeyboardState(direction, Key.Space, Key.F) : new KeyboardState(direction, Key.Space));
                yield return Until(() => player.IsDodging, "等待空格闪避");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }

            health.PerfectDodged += CountDodge;
            try
            {
                Time.captureFramerate = 60;
                yield return Until(() => lamp.CooldownRemaining <= 0 && lamp.HasEnergy, "等待出发时护焰冷却");
                health.TakeCombatHit(9);
                Check(health.CurrentHealth == initialHealth && perfectDodges == 0,
                    "普通无敌可以免伤，未触发完美闪避");
                health.SetInvulnerable(false);
                yield return RollOnSlam(.18f, false);
                yield return Until(() => brute.CurrentState == EnemyState.Strike, "等待较早闪避后的落锤");
                Check(player.IsDodging && brute.IsInsideHeavySector(player.transform.position) &&
                    health.CurrentHealth == initialHealth && perfectDodges == 0,
                    "较早起滚可在扇区内躲开落锤，未触发完美闪避");
                yield return Until(() => brute.CurrentState == EnemyState.Recovery &&
                    player.DodgeReadiness >= 1, "等待闪避冷却结束");

                yield return RollOnSlam(.085f, true);
                float before = lamp.Energy;
                Check(lamp.WardActive && before < 85, "实按 F 消耗灯火，护焰覆盖接下来的落锤");
                health.TakeDamage(9);
                Check(perfectDodges == 0 && lamp.Energy == before && health.CurrentHealth == initialHealth,
                    "闪避期间普通环境伤害不触发回燃");
                ui.ShowPause();
                yield return new WaitForSecondsRealtime(.25f);
                Check(brute.CurrentState == EnemyState.Windup && player.IsDodging && perfectDodges == 0 && lamp.Energy == before,
                    "暂停冻结临击时机、攻击进度和灯火能量");
                ui.Resume();
                yield return Until(() => brute.CurrentState == EnemyState.Strike, "等待贴近命中的闪避结算");
                float restored = lamp.Energy - before;
                Check(brute.IsInsideHeavySector(player.transform.position) && health.CurrentHealth == initialHealth &&
                    perfectDodges == 1 && Mathf.Abs(restored - LastLight.PerfectDodgeRefund) < 1f && lamp.WardActive,
                    $"落锤前实按空格触发完美闪避 {perfectDodges} 次，回复 {restored:F1} 点灯火，生命 {initialHealth} → {health.CurrentHealth}，原护焰仍有效");
                health.TakeCombatHit(9);
                Check(perfectDodges == 1 && health.CurrentHealth == initialHealth, "同一次翻滚内的第二次命中不重复触发");
                yield return null;
                yield return new WaitForEndOfFrame();
                Check(label.text == "完美闪避" && lamp.JustPerfectDodged &&
                    label.text.All(c => label.font.HasCharacter(c)), "HUD 与灯效同时显示完美闪避");
                Check(player.GetComponent<AudioSource>().isPlaying &&
                    Resources.FindObjectsOfTypeAll<AudioClip>().Any(clip => clip.name == "Sfx_PerfectDodge"),
                    "完美闪避启动独立提示音");
                WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)), "perfect-dodge");
                Place(start);
                yield return Until(() => !lamp.JustPerfectDodged, "等待完美闪避提示收起");
                yield return null;
                Check(label.text == "空格  /  闪避就绪", "反馈结束后恢复闪避就绪提示");
            }
            finally
            {
                health.PerfectDodged -= CountDodge;
                health.RestoreHealth(initialHealth);
                health.SetInvulnerable(wasInvulnerable);
                Time.captureFramerate = captureRate;
                InputSystem.RemoveDevice(keyboard);
                Place(start);
            }
        }
    }
}
#endif
