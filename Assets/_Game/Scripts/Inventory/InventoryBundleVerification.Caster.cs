#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using UnityEngine;
using UnityEngine.AI;
using AbyssHunter.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private RiftCaster watchCaster;
        private IEnumerator VerifyCaster(int area)
        {
            var caster = FindObjectsByType<RiftCaster>(FindObjectsSortMode.None).Single();
            var castSource = caster.transform.Find("烬火施法声源").GetComponent<AudioSource>();
            var impactSource = caster.transform.Find("烬火落点声源").GetComponent<AudioSource>();
            if (area == 3)
            {
                Check(caster == watchCaster && !caster.GetComponent<Health>().IsDead &&
                    caster.GetComponent<EnemyController>().CurrentState != EnemyState.Retreat && !caster.CanRetreat &&
                    !castSource.isPlaying && !impactSource.isPlaying,
                    "祭坛复用法师并清除上次撤退状态");
                yield break;
            }
            watchCaster = caster;
            const string prefix = "--caster-review=";
            string directory = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal))?.Substring(prefix.Length);
            if (directory == null) yield break;
            if (Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("Fire mage review requires a graphical Player");
            Directory.CreateDirectory(directory);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, "00-encounter.png"));
            var guard = FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Single(c => c.IsHeavy);
            guard.GetComponent<Health>().TakeDamage(1000);
            yield return null;
            var threatLabel = AbyssHunter.UI.GamePresentation.Current.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "Remaining");
            Check(threatLabel.text == "场上敌人  1  /  杖头聚火时横移", "守卫倒下即撤去落锤提示，只显示存活法师");
            var hp = player.GetComponent<Health>();
            Vector3 stand = caster.transform.position + Vector3.back * 5;
            stand.y = 2.55f;
            Place(stand);
            yield return new WaitForSeconds(2);
            yield return Until(() => !caster.IsCharging && !caster.InFlight, "等待火球结束");
            if (Environment.GetCommandLineArgs().Contains("--caster-audio"))
                yield return VerifyCasterAudio(caster, castSource, impactSource, directory);
            hp.SetInvulnerable(false);
            int initial = hp.CurrentHealth;
            yield return Until(() => caster.IsCharging, "等待火球锁向");
            yield return RecordFireball(caster, hp, initial, directory);
            Check(hp.CurrentHealth == initial - 12, "站在弹道上只受一次12点伤害");
            int remaining = hp.CurrentHealth;
            yield return Until(() => caster.IsCharging, "等待下一次锁向");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForSeconds(.7f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(1.9f);
                Check(Vector3.Distance(player.transform.position, stand) > 2 && hp.CurrentHealth == remaining, "锁向后真实横移可躲开火球");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
            Place(stand);
            yield return Until(() => caster.IsCharging, "等待掩体验证锁向");
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                cover.transform.position = (caster.transform.position + player.transform.position) * .5f;
                cover.transform.localScale = new Vector3(2, 3, .4f);
                Physics.SyncTransforms();
                Check(!caster.CanSee(player.transform), "实体掩体遮断视线");
                yield return Until(() => caster.InFlight, "等待向掩体发射");
                yield return Until(() => !caster.InFlight, "等待掩体截断火球");
                Check(hp.CurrentHealth == remaining, "实体掩体挡住已锁向火球");
            }
            finally { Destroy(cover); }
            hp.SetInvulnerable(true);
            yield return VerifyCasterRetreat(caster, directory);
            Place(stand);
            yield return Until(() => caster.IsCharging, "等待击退打断");
            caster.GetComponent<EnemyController>().ApplyKnockback(Vector3.right, .45f, .15f);
            Check(!caster.IsCharging && !caster.InFlight && !castSource.isPlaying, "击退打断蓄力和蓄火声");
            yield return Until(() => caster.IsCharging, "等待死亡打断");
            caster.GetComponent<Health>().TakeDamage(1000);
            Check(!caster.IsCharging && !caster.InFlight && !castSource.isPlaying && !impactSource.isPlaying,
                "死亡清除蓄力、弹体及两处火球声音");
        }

        private IEnumerator VerifyCasterAudio(RiftCaster caster, AudioSource castSource, AudioSource impactSource, string directory)
        {
            yield return Until(() => caster.IsCharging, "等待蓄火声");
            var samples = new float[512];
            // Unity starts collecting a source's output history on the first read.
            castSource.GetOutputData(samples, 0);
            yield return new WaitForSeconds(.22f);
            castSource.GetOutputData(samples, 0);
            float peak = samples.Max(sample => Mathf.Abs(sample));
            Check(castSource.isPlaying && castSource.clip.name == "Sfx_CinderCharge" && castSource.timeSamples > 0 &&
                peak > .002f, $"蓄火时声源实际输出升调信号（峰值 {peak:F4}）");
            AudioClip charge = castSource.clip;
            GamePresentation.Current.ShowPause();
            yield return null; yield return null;
            int pausedSample = castSource.timeSamples;
            yield return new WaitForSecondsRealtime(.28f);
            Check(caster.IsCharging && !castSource.isPlaying && castSource.timeSamples==pausedSample,
                "暂停时蓄火声音和咏唱停在当前进度");
            GamePresentation.Current.Resume();
            yield return Until(() => castSource.isPlaying, "等待蓄火声恢复");
            Check(castSource.clip==charge && castSource.timeSamples>=pausedSample, "恢复后从原位置继续蓄火声音");
            yield return Until(() => caster.InFlight && castSource.clip.name=="Sfx_CinderRelease", "等待实际发射声音");
            Check(castSource.isPlaying,"火球出膛播放独立发射声");
            yield return Until(() => !caster.InFlight && impactSource.isPlaying, "等待落点声音");
            Check(impactSource.clip.name=="Sfx_CinderImpact" &&
                Vector3.Distance(impactSource.transform.position,caster.transform.position)>2f,
                "火球在碰撞位置播放独立落点声");
            SaveCueSample(directory, charge, castSource.clip, impactSource.clip);
        }

        private static void SaveCueSample(string directory, AudioClip charge, AudioClip release, AudioClip impact)
        {
            // Export the exact runtime clips for review without recording system or microphone audio.
            int rate = charge.frequency;
            int gap = rate * 2 / 5;
            int bytes = (charge.samples + release.samples + impact.samples + gap) * sizeof(short);
            using var writer = new BinaryWriter(File.Create(Path.Combine(directory,"cast-cues.wav")));
            writer.Write(new byte[]{82,73,70,70}); writer.Write(bytes+36);
            writer.Write(new byte[]{87,65,86,69,102,109,116,32}); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(rate);
            writer.Write(rate*sizeof(short)); writer.Write((short)sizeof(short)); writer.Write((short)16);
            writer.Write(new byte[]{100,97,116,97}); writer.Write(bytes);
            WriteClip(charge); WriteClip(release);
            for(int i=0;i<gap;i++) writer.Write((short)0);
            WriteClip(impact);

            void WriteClip(AudioClip clip)
            {
                var pcm = new float[clip.samples];
                clip.GetData(pcm,0);
                foreach(float sample in pcm) writer.Write((short)Mathf.RoundToInt(sample*short.MaxValue));
            }
        }

        private IEnumerator VerifyCasterRetreat(RiftCaster caster, string directory)
        {
            var enemy = caster.GetComponent<EnemyController>();
            var agent = caster.GetComponent<NavMeshAgent>();
            yield return Until(() => caster.IsCharging, "等待法师向五米外的猎手锁向");
            Vector3 origin = caster.transform.position;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Vector3 feet = agent.nextPosition - Vector3.up * agent.baseOffset;
            Vector3 near = player.transform.position;
            bool foundLane = false;
            for (int angle = 0; angle < 360; angle += 45)
            {
                Vector3 away = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
                if (!NavMesh.SamplePosition(feet + away * 1.65f, out var exit, .3f, filter) ||
                    agent.Raycast(exit.position, out _) ||
                    !NavMesh.SamplePosition(feet - away * 1.8f, out var entry, .3f, filter) ||
                    agent.Raycast(entry.position, out _)) continue;

                near = entry.position + Vector3.up;
                Place(near);
                Physics.SyncTransforms();
                if (!caster.CanSee(player.transform)) continue;
                foundLane = true;
                break;
            }
            Check(foundLane, $"在守望台找到同时可贴近和短退的位置（法师站位 {origin}）");
            if (!foundLane) yield break;
            yield return new WaitForSeconds(.28f);
            Check(caster.IsCharging && enemy.CurrentState == EnemyState.Attack &&
                Vector3.Distance(origin, caster.transform.position) < .15f, "近身时法师站定蓄力，保留打断窗口");
            yield return Until(() => enemy.CurrentState == EnemyState.Retreat, "等待火球出手后的撤退");
            Vector3 start = caster.transform.position;
            GamePresentation.Current.ShowPause();
            yield return new WaitForSecondsRealtime(.25f);
            Check(Vector3.Distance(start, caster.transform.position) < .08f && enemy.CurrentState == EnemyState.Retreat,
                "暂停时法师停在当前撤退位置");
            GamePresentation.Current.Resume();
            yield return new WaitForSeconds(.22f);
            yield return new WaitForEndOfFrame();
            WriteFrame(directory, "04-retreat");
            yield return Until(() => enemy.CurrentState != EnemyState.Retreat, "等待撤退结束");
            Check(agent.isOnNavMesh && Vector3.Distance(near, caster.transform.position) > Vector3.Distance(near, start) + .7f &&
                !caster.CanRetreat, "法师沿平台短退并消耗本次后撤机会");
            yield return Until(() => caster.IsCharging, "等待撤退后重新施法");
            Check(enemy.CurrentState == EnemyState.Attack, "撤退结束后可重新施法");
        }

        private IEnumerator RecordFireball(RiftCaster caster, Health hp, int initial, string directory)
        {
            var mage = caster.GetComponentInChildren<Animator>();
            Check(mage.isHuman && mage.avatar.isValid && !mage.applyRootMotion &&
                mage.HasState(0, Animator.StringToHash("Base Layer.ReleaseFire")), "法师使用有效的人形骨架与放火动作");
            int previous = Time.captureFramerate;
            const int fps = 24;
            string frames = Path.Combine(directory, "cast");
            Directory.CreateDirectory(frames);
            bool sawFlight = false, sawImpact = false;
            int flightFrame = 0;
            try
            {
                Time.captureFramerate = fps;
                for (int i = 0; i < 48; i++)
                {
                    yield return new WaitForEndOfFrame();
                    var screen = ScreenCapture.CaptureScreenshotAsTexture();
                    try
                    {
                        byte[] png = screen.EncodeToPNG();
                        File.WriteAllBytes(Path.Combine(frames, $"{i:D3}.png"), png);
                        if (i == 10)
                        {
                            Check(caster.IsCharging && hp.CurrentHealth == initial, "举杖聚火期间未提前造成伤害");
                            File.WriteAllBytes(Path.Combine(directory, "01-windup.png"), png);
                        }
                        if (caster.InFlight)
                        {
                            sawFlight = true;
                            if (++flightFrame == 7) File.WriteAllBytes(Path.Combine(directory, "02-flight.png"), png);
                        }
                        else if (sawFlight && !sawImpact)
                        {
                            sawImpact = true;
                            File.WriteAllBytes(Path.Combine(directory, "03-impact.png"), png);
                        }
                    }
                    finally { Destroy(screen); }
                }
            }
            finally { Time.captureFramerate = previous; }
            Check(sawFlight && sawImpact, "连续画面覆盖放火与碰撞");
        }
    }
}
#endif
