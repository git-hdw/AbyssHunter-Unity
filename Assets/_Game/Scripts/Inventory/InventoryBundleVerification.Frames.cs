#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.UI;
using AbyssHunter.World;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private struct FrameSample
        {
            public double Milliseconds, ElapsedSeconds;
            public long MainNanoseconds, GcBytes, DrawCalls;
            public int Enemies, Rite, SovereignSpell;
            public bool Boss, Enraged, FixtureHit;
        }

        private IEnumerator VerifyMenuPacing()
        {
            int menuTarget = Application.targetFrameRate;
            Check(menuTarget == 60 && QualitySettings.vSyncCount == 0, "未启用垂直同步时主菜单目标为 60 FPS");
            string folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            var rows = new System.Collections.Generic.List<string> { "condition,seconds,frames,fps,process_cpu_seconds,cores" };
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            try
            {
                foreach (int target in new[] { -1, menuTarget, menuTarget, -1 })
                {
                    Application.targetFrameRate = target;
                    yield return new WaitForSecondsRealtime(1);
                    int initialFrame = Time.frameCount;
                    double start = Time.realtimeSinceStartupAsDouble;
                    double cpuStart = process.TotalProcessorTime.TotalSeconds;
                    yield return new WaitForSecondsRealtime(5);
                    double elapsed = Time.realtimeSinceStartupAsDouble - start;
                    int frames = Time.frameCount - initialFrame;
                    double cpu = process.TotalProcessorTime.TotalSeconds - cpuStart;
                    rows.Add(FormattableString.Invariant($"{target},{elapsed:F4},{frames},{frames / elapsed:F2},{cpu:F4},{cpu / elapsed:F4}"));
                }
                File.WriteAllLines(Path.Combine(folder, "menu.csv"), rows);
            }
            finally { Application.targetFrameRate = menuTarget; }

            yield return ChooseDeparture(LevelCatalog.All[0], HunterWeapon.Sword);
            yield return Until(() => GamePresentation.Current?.State == GamePresentation.ScreenState.Playing, "等待首关开场");
            Check(Application.targetFrameRate == -1, "装备猎剑并进入首关后恢复默认帧率目标");
            GamePresentation.Current.ShowPause();
            Check(Application.targetFrameRate == -1 && Time.timeScale == 0, "局内暂停保留原帧率目标并冻结时间");
            GamePresentation.Current.ReturnToMenu();
            yield return Until(() => GamePresentation.Current?.State == GamePresentation.ScreenState.Menu, "等待返回主菜单");
            Check(Application.targetFrameRate == menuTarget, "返回主菜单重新应用帧率上限");
        }

        private IEnumerator ProfileEntrance()
        {
            var mission=FindFirstObjectByType<AbyssExpedition>();
            var start=player.transform.position;
            Place(mission.Beacon.position+Vector3.up);
            try { yield return SampleFrames("exploration",FindFirstObjectByType<EnemyWaveSpawner>()); }
            finally { Place(start); }
        }
        private IEnumerator ProfileGuardian(AbyssExpedition mission, EnemyWaveSpawner waves)
        {
            var start=player.transform.position;
            var boss=mission.Guardian;
            Place(boss.transform.position+new Vector3(0,1,-2));
            yield return Until(()=>boss.Engaged,"等待守卫采样");
            yield return SampleFrames("boss",waves,boss);
            Place(mission.Beacon.position+Vector3.up);
            yield return Until(()=>!boss.Engaged,"等待脱战复位");
            Place(start);
        }

        private IEnumerator ProfileThroneRetinue(EnemyWaveSpawner waves)
        {
            var summoner = FindFirstObjectByType<GraveSummoner>();
            var start = player.transform.position;
            if (summoner == null || !summoner.GetComponent<NavMeshAgent>().Warp(new Vector3(-4, .05f, 29)))
                throw new InvalidOperationException("断冠台采样点缺少召祭者或导航。");
            Place(new Vector3(-4, 1, 24.5f));
            summoner.GetComponent<EnemyController>().SetTarget(player.transform, true);
            try { yield return SampleFrames("retinue", waves, summoner: summoner, warmup: 0, duration: 14); }
            finally { Place(start); }
        }

        private IEnumerator ProfileSovereign(AbyssExpedition mission, EnemyWaveSpawner waves)
        {
            var start = player.transform.position;
            var boss = (ThroneSovereign)mission.Guardian;
            Place(boss.transform.position + new Vector3(0, 1, -2));
            yield return Until(() => boss.Engaged, "等待无灯之王接战");
            yield return SampleFrames("sovereign-phase1", waves, boss, warmup: 0);
            yield return Until(() => boss.Current == ThroneSovereign.Spell.Rest && !boss.Vitality.IsInvulnerable,
                "等待可转阶段的无灯之王");
            yield return SampleFrames("sovereign-transition", waves, boss, warmup: 0, duration: 12,
                transition: () => boss.Vitality.TakeDamage(boss.Vitality.CurrentHealth - boss.Vitality.MaximumHealth / 2));
            Place(mission.Beacon.position + Vector3.up);
            yield return Until(() => !boss.Engaged && !boss.Enraged && boss.Vitality.CurrentHealth == boss.Vitality.MaximumHealth,
                "等待脱战恢复第一阶段和满生命");
            Check(true, "两阶段采样结束后脱战复位，可开始完整王座决斗");
            Place(start);
        }

        private IEnumerator ProfileImpacts()
        {
            var colors = new[] { Color.cyan, Color.magenta, new Color(1, .32f, .22f), Color.yellow, Color.cyan, Color.magenta };
            var ids = new HashSet<int>();
            var firstSlots = new HashSet<int>();
            var rows = new List<string> { "batch,spawn_wall_us,active_effects,materials_seen" };
            var point = player.transform.position + Vector3.up;
            bool reviewPool = Environment.GetCommandLineArgs().Contains("--impact-pool-review");
            var tint = new MaterialPropertyBlock();
            int baseColor = Shader.PropertyToID("_BaseColor"), spriteColor = Shader.PropertyToID("_Color");
            ParticleSystemRenderer[] ActiveImpacts() => FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None)
                .Where(renderer => renderer.name == "HitImpact").ToArray();
            int RetainedMaterials() => Resources.FindObjectsOfTypeAll<Material>().Count(material => ids.Contains(material.GetInstanceID()));

            bool visible = true, expired = true, reused = true, recolored = true;
            for (int batch = 1; batch <= 5; batch++)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                for (int i = 0; i < colors.Length; i++)
                    HitImpactVfx.Spawn(point + new Vector3(i * .5f - 1.25f, 0, 1.5f), colors[(i + batch - 1) % colors.Length]);
                double elapsed = 1_000_000.0 * (System.Diagnostics.Stopwatch.GetTimestamp() - start) / System.Diagnostics.Stopwatch.Frequency;

                var active = ActiveImpacts();
                foreach (var renderer in active) ids.Add(renderer.sharedMaterial.GetInstanceID());
                visible &= active.Length == colors.Length;
                rows.Add(FormattableString.Invariant($"{batch},{elapsed:F3},{active.Length},{ids.Count}"));
                var slots = active.Select(renderer => renderer.gameObject.GetInstanceID());
                if (batch == 1) firstSlots.UnionWith(slots);
                else reused &= firstSlots.SetEquals(slots);
                foreach (var renderer in active)
                {
                    int offset = Mathf.RoundToInt((renderer.transform.position.x - point.x + 1.25f) * 2);
                    var expected = colors[(offset + batch - 1) % colors.Length];
                    var particles = renderer.GetComponent<ParticleSystem>();
                    renderer.GetPropertyBlock(tint);
                    int channel = renderer.sharedMaterial.HasProperty(baseColor) ? baseColor : spriteColor;
                    recolored &= Vector4.Distance(particles.main.startColor.color, expected) < .01f &&
                        Vector4.Distance(particles.colorOverLifetime.color.Evaluate(0), expected) < .01f &&
                        Vector4.Distance(tint.GetColor(channel), expected) < .01f;
                }
                if (batch == 1)
                {
                    yield return new WaitForSeconds(.09f);
                    yield return new WaitForEndOfFrame();
                    WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)), "impacts");
                }
                yield return new WaitForSeconds(.9f);
                expired &= ActiveImpacts().Length == 0;
            }

            int retained = RetainedMaterials();
            if (reviewPool)
            {
                Check(reused && recolored, "五批效果复用同六个粒子对象并正确更新颜色");
                for (int i = 0; i < 8; i++)
                    HitImpactVfx.Spawn(point + new Vector3(i * .4f - 1.4f, 0, 1.5f), Color.cyan);
                var overflow = ActiveImpacts();
                Check(overflow.Length == 8 && overflow.All(renderer => ids.Contains(renderer.sharedMaterial.GetInstanceID())),
                    "八个同时出场时扩容，继续共享同一材质");
                GamePresentation.Current.ShowPause();
                yield return new WaitForSecondsRealtime(.45f);
                Check(ActiveImpacts().Length == 8, "暂停保持粒子生命周期");
                GamePresentation.Current.Resume();
                yield return new WaitForSeconds(.9f);
                Check(ActiveImpacts().Length == 0, "继续后结束发射并回收八个对象");
            }
            GamePresentation.Current.ReturnToMenu();
            yield return Until(() => GamePresentation.Current?.State == GamePresentation.ScreenState.Menu, "等待离开命中特效采样场景");
            yield return null;
            int afterScene = RetainedMaterials();
            string folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            File.WriteAllLines(Path.Combine(folder, "impact-spawn.csv"), rows);
            File.WriteAllLines(Path.Combine(folder, "impact-materials.txt"), new[] { $"retained_in_scene={retained}", $"retained_after_scene={afterScene}" });
            Check(visible && expired, "五批命中特效各同时出现六个并正常结束");
            if (reviewPool) Check(retained == 1 && afterScene == 0, "场景仅保留一个共享材质，离场后释放");
        }

        private IEnumerator SampleFrames(string phase, EnemyWaveSpawner waves, EncounterGuardian boss = null,
            GraveSummoner summoner = null, float warmup = 2, float duration = 8, Action transition = null)
        {
            // Buffer all data before writing so screenshot capture, file output and formatting stay outside the window.
            var samples=new FrameSample[32768];

            using var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);
            using var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);
            using var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1);
            Keyboard keys=null;
            int count=0;
            bool phaseChange = transition != null;
            bool fixtureHit = false, sawRite = false, sawShadeWithRetinue = false, sawFirst = false, sawSecond = false, sawEclipse = false;
            var king = boss as ThroneSovereign;
            try
            {
                if(phase=="exploration") { keys=InputSystem.AddDevice<Keyboard>(); keys.MakeCurrent(); }
                if (warmup > 0) yield return new WaitForSecondsRealtime(warmup);
                double start=Time.realtimeSinceStartupAsDouble, previous=start;
                int lastDirection=-1;
                while(count<samples.Length && previous-start<duration)
                {
                    if(keys!=null)
                    {
                        int direction=(int)((previous-start)*2)%2;
                        if(direction!=lastDirection)
                        {
                            InputSystem.QueueStateEvent(keys,new KeyboardState(direction==0 ? Key.D : Key.A));
                            lastDirection=direction;
                        }
                    }
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;
                    bool activeShade = summoner != null && summoner.HasShade;
                    bool preparingRite = summoner != null && summoner.Preparing;
                    bool engaged = boss != null && boss.Engaged;
                    bool enraged = engaged && boss.Enraged;
                    var spell = king != null ? king.Current : ThroneSovereign.Spell.Rest;
                    int live = waves.ActiveEnemies + (activeShade ? 1 : 0);
                    samples[count++]=new FrameSample {
                        Milliseconds=(now-previous)*1000, ElapsedSeconds=now-start,
                        MainNanoseconds=main.Valid ? main.LastValue : -1,
                        GcBytes=gc.Valid ? gc.LastValue : -1,
                        DrawCalls=draws.Valid ? draws.LastValue : -1,
                        Enemies=live, Boss=engaged, Enraged=enraged, Rite=preparingRite ? 1 : activeShade ? 2 : 0,
                        SovereignSpell=(int)spell, FixtureHit=fixtureHit
                    };
                    sawRite |= preparingRite;
                    sawShadeWithRetinue |= activeShade && live == 4;
                    sawFirst |= engaged && !enraged;
                    sawSecond |= enraged;
                    sawEclipse |= spell == ThroneSovereign.Spell.Eclipse;
                    fixtureHit = transition != null && now - start >= .5;
                    if (fixtureHit)
                    {
                        transition();
                        transition = null;
                    }
                    previous=now;
                }
            }
            finally
            {

                if(keys!=null) InputSystem.RemoveDevice(keys);
            }
            string folder=Path.GetDirectoryName(Path.GetFullPath(reportPath));
            File.WriteAllLines(Path.Combine(folder,"device.txt"),new[]{ SystemInfo.processorType,SystemInfo.graphicsDeviceName,
                SystemInfo.graphicsDeviceType.ToString(), $"{Screen.width}x{Screen.height}, quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync={QualitySettings.vSyncCount}, target={Application.targetFrameRate}, Unity={Application.unityVersion}"});
            using (var writer = new StreamWriter(Path.Combine(folder, phase + ".csv")))
            {
                writer.WriteLine("frame_ms,main_thread_ns,gc_bytes,draw_calls,live_enemies,boss_engaged,elapsed_seconds,rite,boss_enraged,sovereign_spell,fixture_hit");
                for (int i = 0; i < count; i++)
                {
                    var f = samples[i];
                    writer.WriteLine(FormattableString.Invariant($"{f.Milliseconds:F4},{f.MainNanoseconds},{f.GcBytes},{f.DrawCalls},{f.Enemies},{(f.Boss ? 1 : 0)},{f.ElapsedSeconds:F6},{f.Rite},{(f.Enraged ? 1 : 0)},{f.SovereignSpell},{(f.FixtureHit ? 1 : 0)}"));
                }
            }
            if (summoner != null) Check(sawRite && sawShadeWithRetinue, "断冠台采样覆盖紫环和残影与三名守军同场");
            if (king != null) Check(sawFirst && (!phaseChange || sawSecond && sawEclipse),
                phaseChange ? "无灯之王采样覆盖半血转阶段与永夜" : "无灯之王采样覆盖首阶段");
        }
    }
}
#endif
