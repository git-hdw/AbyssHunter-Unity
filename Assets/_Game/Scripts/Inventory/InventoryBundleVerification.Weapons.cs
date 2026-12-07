#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private static bool MatchesWeapon(PlayerMeleeAttack attack, HunterWeapon weapon) =>
            attack.UsesAxe == (weapon == HunterWeapon.Axe) && attack.UsesCrossbow == (weapon == HunterWeapon.Crossbow);

        private IEnumerator VerifyDodgeTravel()
        {
            yield return null;
            var entrance = player.transform.position;
            var origin = entrance + Vector3.back * 2f;
            var camera = Camera.main.transform;
            Vector3 CameraRight() => Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
            var health = player.GetComponent<Health>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int captureRate = Time.captureFramerate;
            GameObject barrier = null;
            try
            {
                keyboard.MakeCurrent();
                foreach (var (rate, turnBack) in new[] { (30, false), (47, false), (60, false), (47, true) })
                {
                    Time.captureFramerate = rate;
                    Place(origin);
                    yield return new WaitForSeconds(.85f);
                    Vector3 start = player.transform.position;
                    Vector3 right = CameraRight();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.Space));
                    yield return Until(() => player.IsDodging, "等待向右闪避");
                    Check(health.IsInvulnerable && Vector3.Dot(player.transform.position - start, right) > 0,
                        $"{rate} Hz 按下空格时立刻开始位移并进入无敌");
                    InputSystem.QueueStateEvent(keyboard, turnBack ? new KeyboardState(Key.A) : new KeyboardState());
                    if (turnBack)
                    {
                        Vector3 pausedAt = player.transform.position;
                        GamePresentation.Current.ShowPause();
                        yield return new WaitForSecondsRealtime(.3f);
                        Check(player.transform.position == pausedAt && player.IsDodging && health.IsInvulnerable,
                            "中途暂停冻结闪避位移和无敌状态");
                        GamePresentation.Current.Resume();
                    }
                    yield return Until(() => !player.IsDodging, "等待完成闪避");
                    Vector3 travel = player.transform.position - start;
                    travel.y = 0;
                    float distance = Vector3.Dot(travel, right);
                    Check(Mathf.Abs(distance - 2.4f) < .035f && (travel - right * distance).magnitude < .035f && !health.IsInvulnerable,
                        $"{rate} Hz{(turnBack ? " 期间换向" : "")}沿起步方向完成位移（前进 {distance:F3} 米，侧偏 {(travel - right * distance).magnitude:F3} 米），结束时解除无敌");
                    if (turnBack)
                    {
                        Vector3 endedAt = player.transform.position;
                        yield return null;
                        Check(Vector3.Dot(player.transform.position - endedAt, right) < -.025f, "闪避结束后按住 A 键可立即向左行走");
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    }
                }

                Place(origin);
                yield return new WaitForSeconds(.85f);
                Vector3 wallStart = player.transform.position;
                Vector3 wallDirection = CameraRight();
                barrier = new GameObject("闪避碰撞回归");
                barrier.transform.SetPositionAndRotation(wallStart + wallDirection * 1.45f, Quaternion.LookRotation(wallDirection));
                barrier.AddComponent<BoxCollider>().size = new Vector3(4f, 3f, .2f);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.Space));
                yield return Until(() => player.IsDodging, "等待向实体墙闪避");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Until(() => !player.IsDodging, "等待撞墙闪避结束");
                float blocked = Vector3.Dot(player.transform.position - wallStart, wallDirection);
                Check(blocked > .4f && blocked < 1.35f, $"闪避被实体墙挡住（{blocked:F3} 米）");
            }
            finally
            {
                if (barrier != null) Destroy(barrier);
                Time.captureFramerate = captureRate;
                InputSystem.RemoveDevice(keyboard);
                Place(entrance);
            }
        }

        private IEnumerator VerifyHandbook(HunterWeapon weapon)
        {
            var ui = GamePresentation.Current;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var module = (UnityEngine.InputSystem.UI.InputSystemUIInputModule)UnityEngine.EventSystems.EventSystem.current.currentInputModule;
            var actions = module.actionsAsset;
            var devices = actions.devices;
            IEnumerator KeyPress(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
            IEnumerator Click(string name)
            {
                var button = ui.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == name);
                var rect = (RectTransform)button.transform;
                var position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = 1 });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
                yield return null;
            }
            try
            {
                keyboard.MakeCurrent();
                mouse.MakeCurrent();
                actions.devices = new InputDevice[] { keyboard, mouse };
                yield return KeyPress(Key.Escape);
                yield return Until(() => ui.State == GamePresentation.ScreenState.Paused, "等待暂停菜单");
                yield return Click("Pause handbook");
                yield return Until(() => ui.State == GamePresentation.ScreenState.Handbook, "等待手册打开");
                var guide = ui.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "Weapon guide");
                string weaponName = weapon switch { HunterWeapon.Sword => "猎剑", HunterWeapon.Axe => "重斧", _ => "轻弩" };
                Check(guide.text.StartsWith(weaponName, StringComparison.Ordinal) && !guide.text.Contains("\n") &&
                    MatchesWeapon(player.GetComponent<PlayerMeleeAttack>(), weapon), "手册仅显示实际出战武器：" + weaponName);
                var controls = ui.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "Field controls");
                Check(controls.text.Contains("最多回复 15 点灯火") && controls.preferredHeight <= controls.rectTransform.rect.height,
                    "手册包含完美闪避说明，全部操作说明均适合当前版面");
                var start = player.transform.position;
                float time = ui.RunSeconds;
                yield return KeyPress(Key.W);
                yield return KeyPress(Key.I);
                yield return KeyPress(Key.M);
                Check(ui.State == GamePresentation.ScreenState.Handbook && Time.timeScale == 0 &&
                    GamePresentation.BlocksGameplay && player.transform.position == start && ui.RunSeconds == time,
                    "查阅时冻结远征，移动、背包及返回菜单按键被阻断");
                yield return new WaitForEndOfFrame();
                WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)), "handbook");
                yield return Click("Close");
                Check(ui.State == GamePresentation.ScreenState.Paused && Time.timeScale == 0, "点击返回仍保持暂停");
                yield return Click("Pause handbook");
                yield return KeyPress(Key.Escape);
                Check(ui.State == GamePresentation.ScreenState.Paused && Time.timeScale == 0, "手册中按 Esc 返回暂停菜单");
                yield return Click("Resume");
                Check(ui.State == GamePresentation.ScreenState.Playing && Time.timeScale == 1, "点击继续恢复远征");
            }
            finally
            {
                actions.devices = devices;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        private IEnumerator VerifyDepartureWard()
        {
            var lamp = player.GetComponentInChildren<AbyssHunter.World.LastLight>();
            var health = player.GetComponent<Health>();
            int before = health.CurrentHealth;
            Check(lamp != null && lamp.Energy == 100f && !health.IsInvulnerable, "出发时满灯火且可正常受击");
            if (lamp == null) yield break;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return Until(() => lamp.WardActive, "等待 F 键护焰生效");
                health.TakeDamage(12);
                Check(lamp.JustBlocked && !lamp.WardActive && health.CurrentHealth == before && lamp.Energy < 55,
                    "实际 F 输入消耗灯火，挡住一次伤害");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        private IEnumerator VerifyRekindle(int rank)
        {
            var lamp = player.GetComponentInChildren<AbyssHunter.World.LastLight>();
            var health = player.GetComponent<Health>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                IEnumerator Cast()
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                    yield return Until(() => lamp.WardActive, "等待回烬护焰");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                }
                yield return Cast();
                int hp = health.CurrentHealth;
                float spent = lamp.Energy;
                float cooldown = lamp.CooldownRemaining;
                health.TakeDamage(13);
                Check(lamp.Rekindled && lamp.JustBlocked && health.CurrentHealth == hp &&
                    Mathf.Abs(lamp.Energy - spent - (rank == 1 ? 20 : 30)) < .01f &&
                    Mathf.Abs(cooldown - lamp.CooldownRemaining - (rank == 1 ? 0 : 1.5f)) < .01f,
                    $"{rank} 级回烬精准格挡的灯火和冷却正确");
                float refunded = lamp.Energy;
                health.TakeDamage(1);
                Check(!lamp.WardActive && health.CurrentHealth == hp-1 && lamp.Energy == refunded,"一次护焰只触发一次回烬");
                yield return null;
                yield return new WaitForEndOfFrame();
                var hint = GamePresentation.Current.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "Flame ward");
                Check(hint.text.Contains("回烬") && hint.text.Contains(rank == 1 ? "+20" : "+30"),"战斗 HUD 显示本次回烬返还");
                if (rank == 2) WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)), "perfect-guard");
                yield return Until(() => lamp.CooldownRemaining == 0 && lamp.HasEnergy, "等待下一次护焰");
                yield return Cast();
                yield return new WaitForSeconds(.46f);
                spent = lamp.Energy;
                hp = health.CurrentHealth;
                health.TakeDamage(13);
                Check(lamp.JustBlocked && !lamp.Rekindled && health.CurrentHealth == hp && lamp.Energy == spent,
                    "超过精准窗口仍能格挡，保留原护焰消耗");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        private IEnumerator ChooseDeparture(LevelDefinition level, HunterWeapon weapon)
        {
            var menu = GamePresentation.Current;
            void Click(string name)
            {
                var button = menu.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == name);
                if (!button.interactable) throw new InvalidOperationException(name);
                button.onClick.Invoke();
            }
            if (Environment.GetCommandLineArgs().Contains("--handbook-review"))
            {
                yield return Until(() => menu.GetComponentInChildren<CanvasGroup>().alpha >= .99f, "等待主菜单淡入");
                Click("Controls");
                var guide = menu.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "Weapon guide");
                Check(menu.State == GamePresentation.ScreenState.Handbook && guide.text.Contains("重斩") &&
                    guide.text.Contains("重斧") && guide.text.Contains("轻弩"), "主菜单手册列出三种武器与重斩操作");
                yield return new WaitForEndOfFrame();
                WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)), "menu-handbook");
                Click("Close");
                Check(menu.State == GamePresentation.ScreenState.Menu, "出发前关闭手册回到主菜单");
            }
            menu.BeginRun();
            Click("Level " + level.Id);
            Check(menu.State == GamePresentation.ScreenState.WeaponSelect, "选关后等待选择出战武器");
            var capture = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--weapon-review=", StringComparison.Ordinal));
            if (capture != null)
            {
                var folder = capture.Substring("--weapon-review=".Length);
                Directory.CreateDirectory(folder);
                yield return new WaitForSecondsRealtime(.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "departure.png"));
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            Click("Equip " + weapon);
        }

        private IEnumerator CrossSporeGate(AbyssHunter.World.AbyssExpedition mission)
        {
            var gate = FindFirstObjectByType<AbyssHunter.World.SporeGate>();
            var lamp = player.GetComponentInChildren<AbyssHunter.World.LastLight>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Check(!gate.Cleared && gate.GetComponent<BoxCollider>().enabled, "出生点施放护焰后，远处菌隘仍然封闭");
                Place(new Vector3(0, 1, gate.transform.position.z - 3));
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return new WaitForSeconds(1.1f);
                Check(gate.InReach && player.transform.position.z < gate.transform.position.z &&
                    player.transform.position.z > gate.transform.position.z - 2, "持续向前移动被雾门挡在隘口");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Until(() => lamp.CooldownRemaining == 0 && lamp.HasEnergy, "等待驱雾护焰恢复");
                Check(mission.InteractionHint.Contains("驱散孢雾"), "靠近孢雾显示护火灯交互提示");
                string folder = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--forest-capture="))?.Substring("--forest-capture=".Length);
                if (folder != null) { yield return new WaitForEndOfFrame(); WriteFrame(folder,"01-sealed"); }
                float energy = lamp.Energy;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return Until(() => gate.Cleared, "F 驱雾");
                Check(energy - lamp.Energy > 45 && !gate.GetComponent<BoxCollider>().enabled, "一次近距离护焰耗能并解除阻挡");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return Until(() => player.transform.position.z > gate.transform.position.z + 2, "实际 W 键穿过菌隘");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Check(!gate.InReach && !mission.InteractionHint.Contains("驱散孢雾"), "穿过菌隘后移除驱雾提示");
                if (folder != null) { yield return new WaitForSeconds(1.7f); yield return new WaitForEndOfFrame(); WriteFrame(folder,"02-open"); }
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        private IEnumerator VerifyHunterWeapons(HunterWeapon expected)
        {
            var attack = player.GetComponent<PlayerMeleeAttack>();
            Check(player.GetComponentInChildren<HunterWeapons>() && MatchesWeapon(attack, expected), "入场持有出发时指定的武器");
            const string option = "--weapon-review=";
            var arg = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith(option, StringComparison.Ordinal));
            if (arg == null) yield break;
            var folder = arg.Substring(option.Length);
            Directory.CreateDirectory(folder);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var targets = new GameObject[2];
            var weapons = player.GetComponentInChildren<HunterWeapons>();
            bool record = Environment.GetCommandLineArgs().Contains("--weapon-motion");
            int originalCaptureRate = Time.captureFramerate;
            try
            {
                if (record) Time.captureFramerate = 30;
                GamePresentation.Current.ShowPause();
                yield return PressQ();
                Check(MatchesWeapon(attack, expected), "暂停时武器锁定");
                GamePresentation.Current.Resume();
                yield return PressQ();
                Check(MatchesWeapon(attack, expected), "战斗中按 Q 保持出战武器");
                Vector3 center = player.transform.position + Vector3.right * 1.35f;
                for (int i = 0; i < targets.Length; i++)
                {
                    targets[i] = new GameObject("武器回归靶");
                    targets[i].transform.position = center + Vector3.forward * i * .85f;
                    targets[i].AddComponent<SphereCollider>().radius = .35f;
                    targets[i].AddComponent<Health>();
                }
                Physics.SyncTransforms();
                var hp = targets[0].GetComponent<Health>();
                int before = hp.CurrentHealth;
                Vector2 aim = Camera.main.WorldToScreenPoint(center);
                if (expected == HunterWeapon.Sword)
                {
                    yield return Shoot(aim);
                    yield return new WaitForSeconds(.65f);
                    Check(hp.CurrentHealth == before - 25, "出战猎剑的动画事件造成 25 点伤害");
                    yield return Shoot(aim);
                    yield return new WaitForSeconds(.54f);
                    Check(attack.SwordStep == 2 && hp.CurrentHealth == before - 50, "第二次点按使横斩命中");
                    yield return Shoot(aim);
                    yield return Until(() => hp.CurrentHealth == before - 86, "等待猎剑突刺接触目标");
                    Check(attack.SwordStep == 3 && hp.CurrentHealth == before - 86, "第三刀突刺造成 36 点伤害");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "sword-thrust.png"));
                    yield return new WaitForEndOfFrame();
                    yield return new WaitForSeconds(.85f);
                    hp.RestoreFullHealth();
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2, position = aim });
                    yield return Until(() => attack.ChargeProgress == 1, "等待猎剑蓄满");
                    Check(hp.CurrentHealth == before, "重斩蓄满并等待松键时不扣血");
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "charged-sword.png"));
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = aim });
                    yield return new WaitForSeconds(.65f);
                    Check(hp.CurrentHealth == before - 58 && attack.SwordStep == 0, "松开右键后重斩仅结算一次 58 点伤害");
                    yield break;
                }
                if (expected == HunterWeapon.Axe)
                {
                    mouse.MakeCurrent();
                    if (record) StartCoroutine(RecordSwing(folder, "axe"));
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1, position = aim });
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = aim });
                    yield return PressQ();
                    Check(attack.UsesAxe && hp.CurrentHealth == before, "战斧前摇锁定武器，命中前无伤害");
                    yield return Until(() => hp.CurrentHealth < before, "等待重斧接触目标");
                    yield return new WaitForEndOfFrame();
                    var handle = weapons.AxeHandle;
                    float separation = Vector3.Cross(weapons.SupportGrip.position - handle.position, handle.up).magnitude;
                    float facing = Vector3.Dot(handle.up, player.transform.forward);
                    Check(separation < .06f && facing > .75f, $"横扫命中时双手贴柄，斧头经过身前（离柄 {separation:F2} 米，朝前点积 {facing:F2}）");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "axe.png"));
                    yield return new WaitForSeconds(.64f);
                    Check(targets.All(t => t.GetComponent<Health>().CurrentHealth == before - 42), "真实横扫动画事件对两个目标各结算一次 42 点伤害");
                    yield break;
                }
                Vector3 far = player.transform.position + Vector3.forward * 6;
                targets[0].transform.position = far;
                targets[1].transform.position = far + Vector3.forward;
                aim = Camera.main.WorldToScreenPoint(far);
                Physics.SyncTransforms();
                float muzzleGap = -1, barrelAngle = 180;
                void MeasureRelease()
                {
                    if (!attack.BoltInFlight) return;
                    muzzleGap = Vector3.Distance(weapons.Bolt.transform.position, weapons.Muzzle);
                    barrelAngle = Vector3.Angle(weapons.Bolt.transform.forward, weapons.BarrelDirection);
                }
                attack.BoltReleased += MeasureRelease;
                try
                {
                    if (record) StartCoroutine(RecordSwing(folder, "crossbow"));
                    yield return Shoot(aim);
                    yield return Until(() => attack.BoltInFlight, "等待动画事件发射轻弩");
                }
                finally { attack.BoltReleased -= MeasureRelease; }
                Check(muzzleGap >= 0 && muzzleGap < .02f && barrelAngle < 15,
                    $"弩矢从弩口沿瞄准方向飞出（起点误差 {muzzleGap:F2} 米，夹角 {barrelAngle:F1} 度）");
                Check(hp.CurrentHealth == before, "发射与远处受击之间有飞行时间");
                yield return new WaitForSeconds(.13f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "crossbow.png"));
                yield return new WaitForSeconds(.85f);
                Check(hp.CurrentHealth == before - 20 && targets[1].GetComponent<Health>().CurrentHealth == before,
                    "六米外首个目标受一次 20 点伤害，弩矢未穿透");
                var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    cover.transform.position = (player.transform.position + far) * .5f;
                    cover.transform.localScale = new Vector3(2, 2, .45f);
                    Physics.SyncTransforms();
                    yield return Shoot(aim);
                    yield return Until(() => attack.BoltInFlight, "等待第二支弩矢");
                    yield return new WaitForSeconds(1);
                    Check(!attack.BoltInFlight && hp.CurrentHealth == before - 20, "实体掩体截停射向远处目标的弩矢");
                    cover.transform.position = player.transform.position + Vector3.forward * .58f;
                    cover.transform.localScale = new Vector3(2, 3, .10f);
                    Physics.SyncTransforms();
                    bool blockedAtRelease = false;
                    void MeasureObstruction() => blockedAtRelease = !attack.BoltInFlight;
                    attack.BoltReleased += MeasureObstruction;
                    try
                    {
                        yield return Shoot(aim);
                        yield return new WaitForSeconds(1);
                        Check(blockedAtRelease && hp.CurrentHealth == before - 20, "弩口伸过近墙时弩矢仍被墙截停");
                    }
                    finally { attack.BoltReleased -= MeasureObstruction; }
                }
                finally { Destroy(cover); }
                int releases = 0;
                void CountRelease() => releases++;
                attack.BoltReleased += CountRelease;
                try
                {
                    yield return Shoot(aim);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                    yield return null;
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return new WaitForSeconds(1);
                    Check(releases == 0 && hp.CurrentHealth == before - 20, "起手时闪避可取消本次发射");
                }
                finally { attack.BoltReleased -= CountRelease; }
                Place(center - Vector3.right * 1.35f);
                player.GetComponent<Health>().SetInvulnerable(true);
            }
            finally
            {
                if (record) Time.captureFramerate = originalCaptureRate;
                foreach (var target in targets) if (target) Destroy(target);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }

            IEnumerator Shoot(Vector2 pointer)
            {
                mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1, position = pointer });
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            }

            IEnumerator PressQ()
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
        }

        private IEnumerator RecordSwing(string folder, string weapon)
        {
            string frames = Path.Combine(folder, weapon);
            Directory.CreateDirectory(frames);
            for (int frame = 0; frame < 27; frame++)
            {
                yield return new WaitForEndOfFrame();
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                try { File.WriteAllBytes(Path.Combine(frames, $"{frame:D3}.jpg"), texture.EncodeToJPG(92)); }
                finally { Destroy(texture); }
            }
        }
    }
}
#endif
