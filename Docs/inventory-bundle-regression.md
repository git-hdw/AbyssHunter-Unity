# 独立包碎片计数回归

## Windows 五关连续解锁

图形开发包传入 `--campaign-review --inventory-report=<绝对文件>`。驱动在报告目录创建独立档案，从主菜单选首关，通过每次胜利的「进入下一关」直接推进。每关使用实际 Addressables 敌人和掉落、信标扣费、撤离与结算。逐关重读账号档案，检查锁定顺序、碎片和最佳用时。最后核对结局、返回选关及另一档的进度隔离。初始选关与结局画面分别为 `campaign-locked.png`、`ending.png`。

连续解锁模式使用原有场景准入规则和开发包内存身份，可同时启用 `--perfect-dodge-review --ward-lesson --caster-audio --caster-review=<绝对目录> --explore-trail --rusher-review --temple-reliquary --shield-review --eclipse-reads --summoner-review`。验收环境包括受控站位和击杀。正式非开发构建不包含驱动，真实账号认证及真人自由游玩单独验证。

## 玩家闪避方向与步长

使用图形开发包运行 `--inventory-level=sunken-ruins --start-weapon=Sword --dodge-review --inventory-report=<绝对路径>`，裂隙回廊用 `--inventory-level=abyss-depths`。专项从实际出战页入场，在入口稳定镜头后注入方向和空格。用 30、47、60 Hz 模拟步长测无遮挡位移，另测滚动中换向和暂停、恢复后行走以及实体墙碰撞。专项完成后结束进程，常规关卡流程另行运行。

首关常规回归附加 `--perfect-dodge-review`，在庭院用真实方向、空格与 F 输入验证落锤。重锤按原时钟和扇区结算，驱动在受控站位对比普通闪避和完美闪避，检查暂停、普通伤害、灯火返还、同一次闪避只触发一次、护焰保留、HUD 与提示音。实机截图 `perfect-dodge.png` 在报告同目录。

## 失落圣殿

圣殿使用 `--inventory-level=lost-temple --start-weapon=Sword` 和 `--inventory-report=<绝对路径>` 运行有图形开发包。驱动验证石门碰撞、错序、暂停、E 接印、F 开门、按 W 穿门及撤离，另在内殿清场后，用实际猎剑输入从满血打完圣殿守卫两阶段。机关预警、门前、内殿、日冕仪首轨和双轨截图都写入报告目录。该决斗包含受控初始站位、横移、正面承伤和 F 格挡截断。菌林回归另外检查胜利后进入圣殿出战选择。

增加 `--shield-review` 可在外庭从受控正面和侧面站位用真实武器输入测试石印仪卫。依次检查挡击声音、生命变化、近身 F 破盾、暂停、破盾后的正面命中、出刀及收招破绽。选 `Sword`、`Axe` 或 `Crossbow` 走各自的命中路径。报告目录有 `01-raised-shield.png` 和 `02-broken-shield.png`。两处遭遇还核对内殿仪卫是从外庭回收的同一实例。

圣殿默认从主路直接撤离。附加 `--temple-reliquary` 会先在取核前测试封石碰撞与 F 阻断，归途再以 F 开龛、以 S/W 步入和离开、用 E 收取供奉并重复交互。隔离测试档应在交费后读回 4 枚碎片；门前和龛内截图为 `moon-seal.png` 和 `keepers-offering.png`。

两条圣殿路线均检查石柱与门印初始熄灭、正确描印后逐一亮起、导光在暂停时冻结、错序同时重置门印和石柱。未接通和第一束导光分别保存为 `01-dormant-runes.png`、`02-rune-transfer.png`。

## 首关护焰引导

首关使用 `--ward-lesson --start-weapon=Sword` 验证护焰引导。等待骷髅亮刃后注入 F 键，检查实际敌人攻击被护焰消耗、生命未扣减、确认提示出现且清场后收起。报告目录保留入场和挡下攻击两张图。第二关使用相同开关检查引导不会重复。

## 裂隙回廊法师后撤

在图形开发包中使用 `--inventory-level=abyss-depths --start-weapon=Sword --caster-review=<绝对路径>`，同时设置独立包回归报告路径。守望台原有横移、掩体和施法打断检查跑完后，驱动在法师蓄力期间把猎手移到近处，观察出手后的后撤、暂停和下一次施法。截图 `04-retreat.png` 位于 `--caster-review` 指定目录，死亡后继续核对下一遭遇复用法师时的状态。

附加 `--caster-audio` 检查蓄火声源输出、暂停续播、出膛与实际碰撞点播放。等待 Unity 填充音频采样缓冲后再读峰值。`cast-cues.wav` 串接三段游戏原始音效，场景内距离衰减、其他声源及主音量需在实际游玩中试听。

## 出战与暂停手册

出战手册可在同一图形开发包中用 `--handbook-review --start-weapon=Sword` 检查。搭配首关和独立的 `--inventory-report=<绝对路径>`，另用 Axe、Crossbow 各运行一次。菜单按钮回调打开三武器总览；入场后通过 Input System 的鼠标、键盘事件打开与关闭暂停手册，检查当前装备说明、输入阻断和时间恢复。两张截图 `menu-handbook.png`、`handbook.png` 与报告同目录。

## Windows 开发包帧采样

主菜单可单独用 `--menu-pacing --inventory-report=<绝对路径>/player.txt` 复测。使用 Windows 图形开发包、关闭垂直同步，在同一进程中依次运行不限帧、60 FPS、60 FPS、不限帧四段。每段预热 1 秒、采样 5 秒，`menu.csv` 记录实测帧率和进程 CPU 时间。采样后从主菜单选择首关及猎剑，检查进入关卡、暂停和返回菜单时的帧率设置。

在常规独立包回归参数之外加 `--frame-profile`。固定图形模式、分辨率和出战武器，五关依次运行。角色在信标附近往返移动以测入口探索；最后一波敌人到齐后在场内站定承受攻击以测普通遭遇；有守卫的关卡额外靠近守卫触发战斗。后两种采样站位使用回归驱动的免伤状态，守卫采样覆盖满血阶段，采样后脱战，再运行关卡原有决斗验证。

每段预热 2 秒，在后续 8 秒记录相邻帧实际间隔、Profiler 主线程时间（可能含等待）、整帧 GC 分配和 Draw Calls，并记录存活敌人数与守卫接战状态。计数器不可用记作 -1。采样保持固定大小缓冲区，完成后才写入报告同目录的 `device.txt` 与 `exploration.csv`、`encounter.csv`、`boss.csv`。比较时核对实际分辨率、画质、垂直同步和硬件；不要把短窗口推断成完整自由游玩表现。

王座可加 `--throne-profile` 记录 `retinue.csv`、`sovereign-phase1.csv`、`sovereign-transition.csv`。断冠台保留三名守军行动，按帧记录紫环及第四个威胁。Boss 采样在接战后覆盖首阶段，再在窗口内用受控伤害触发半血和永夜。字段 `rite` 的 0、1、2 分别表示空闲、紫环蓄势和残影存活。字段 `sovereign_spell` 的 0–3 对应休整、烬印、王冠和永夜。`fixture_hit` 标记受控扣血后的首帧，单独记录以免混入正常阶段统计。采样结束后脱战复位，再执行完整王座决斗。召祭者专项 `--summoner-review` 有独立的受控击杀，另起一轮运行。

用 `--impact-profile --impact-pool-review` 比较命中火花的复用和同步发射开销。五批各并发六个，批间等待实际发射结束。报告输出 `impact-spawn.csv`、`impact-materials.txt` 和 `impacts.png`。另查八个并发、颜色更换、暂停复位，以及退出场景后材质释放。耗时字段只包围同步发射调用，整帧数据看王座采样。

## 王座与终局

用 `--inventory-level=abyss-throne --start-weapon=Sword --inventory-report=<绝对路径>` 从菜单进入王座。驱动用实际 W 穿越长桥、用 D 离开烬印，验证王冠内圈、以 F 破除永夜、用猎剑击败满血最终守卫、取核撤离、结局展示、失败重试及重读账号档案。守军采用受控击杀，Boss 决斗采用受控站位与真实武器输入。报告目录另存 `bridge.png`、`eclipse.png`、`ending.png`。编辑器账号专项负责验证按前置关卡解锁、连续跨关与账号隔离。

附加 `--eclipse-reads` 时，首次永夜在内缘外按 F，确认护焰未能打断、内缘转灰，并用实际 S 退出紫圈。观察自然结算后无灯之王恢复 28 点生命。下一次永夜进入内缘边界，确认提示改变并成功打断。额外画面为 `eclipse-outside.png`。

附加 `--summoner-review` 检查断冠台的紫环、暂停、受击打断和打断后火球。残影出场后检查碰撞与寻路、实际近战伤害、HUD 更新、无掉落及不计清场，再验证同一实例复用、自然消散和主人死亡清理。受控站位保留 `01-summoning-seal.png` 和 `02-summoned-shade.png`。

## 营地成长

使用 `--rekindle-review` 和 `--start-weapon=Sword` 复验灯火成长。驱动用首关真实撤离所得学习回烬，分别带两个技能等级出征，通过 F 输入和受控来袭伤害检查精准格挡、普通格挡、灯火返还、冷却及 HUD。为单独验证精通，在隔离测试档内另发放四枚碎片。报告旁保存营地与精准格挡实机画面。

在有图形开发包的碎片回归参数中加入 `--growth-review`，并指定 `--start-weapon=Sword`。驱动在报告目录创建独立本机测试档，从真实掉落开始验证撤离入账、阵亡丢失、营地购买、下次出征及重开生命上限，并保存营地画面到同目录的 `camp.png`。账号迁移与跨窗口写入另由编辑器综合回归的档案检查覆盖。

## 腐化菌林（2026-11-25）

附加 `--rusher-review` 可驻足观察菌角冲猎者，并用真实 D 键测试锁向后横移。驱动验证暂停、正面一次 18 点伤害、收招、临时实体掩体、林缘导航、受伤打断、死亡与母床池复用。截图 `01-locked-charge.png` 和 `02-blocked-charge.png` 位于报告目录。可与 `--explore-trail` 一起复验支路和常规撤离流程。

开发包使用 `--inventory-level=fungal-forest --start-weapon=Sword` 及 `--inventory-report=<绝对路径>` 从主菜单选关、选武器。需要画面时使用可见窗口，附加 `--forest-capture=<绝对目录>`，以驱雾前后的实际 Game 画面检查可读性。第三关验证 2 + 3 名守卫掉落 5 枚碎片，回程信标扣除 3 枚；窄道另用实际 W/F 输入检查碰撞与护焰。第二关报告也检查胜利后的菌林出战选择。本批结果见 [HANDOFF.md](HANDOFF.md)。

复验菌林支路时，给上面的菌林参数增加 `--explore-trail`，可另加 `--trail-capture=<绝对目录>` 保存栈道及营地画面。驱动在林缘战后以实际按键往返栈道，检查一次性药水、治疗量、碎片余量与重开复位。不加 `--explore-trail` 时验证跳过支路也可正常撤离。

菌林流程在拾取守军掉落后进入守卫战。默认驱动检查地刺、护焰打断、半血孢环与核心封印。裂冠余孢另查首次命中、暂停、持续伤害、走出停止承伤、圈外按 F 驱散，以及带着余孢击败守卫后清场。可附加 `--guardian-capture=<绝对目录>` 保留两阶段和余孢驱散前后的画面。使用 `--guardian-duel` 可切换为从满血开始的武器决斗，配合 `--start-weapon=Axe` 或 `--start-weapon=Crossbow` 检查各自的攻击输入、动画与伤害路径。

## 问题与修复

Windows 包中，左侧背包显示 6 枚碎片，任务却显示 0 / 4，信标提示还需 4 枚。

场景里的任务物品与 Addressables 敌人掉落的物品会反序列化为两个 `ItemData` 实例。旧逻辑使用对象引用判断物品种类，导致任务计数与扣除匹配不到背包中的碎片。

现在 `ItemData.HasSameIdentity` 使用非空、区分大小写的稳定 `ItemId`，并保留同一对象的匹配。背包堆叠、总量统计与扣除统一使用这一规则。数量不足时仍不扣除任何物品。不同物品必须配置不同 ID。

构建工具还修复了手动生成 Addressables 后，在 Player 构建阶段重复生成资源包的问题：暂时禁用第二次生成，结束后恢复原设置。构建结果不是成功时会明确抛出失败，避免把 `Unknown` 误报为完成。

## 2026-10-20 验证

Windows x64 开发包：16 项通过、0 项失败，退出码 0。

- 不同实例、相同 ID 共享堆叠；跨格汇总和扣除正确。
- 不同 ID、空引用、无效空 ID 不混同；数量不足时保持原数量。
- 加载实际 Addressables 敌人，完成三处遭遇并拾取六枚掉落。
- 确认场景与资源包内的碎片是同 ID 的不同实例。
- 背包和任务均计为 6；取得核心后交互提示允许投入 4 枚。
- 点亮信标后双方均剩 2 枚，再交互完成撤离，进入胜利结算状态。

此项为无图形自动回归，通过受控移动、无敌及直接伤害缩短验证时间；覆盖实际资源包、拾取、任务、交互和结算逻辑，不替代人工操作或画面检查。测试驱动仅在编辑器和开发构建中编译，且须显式命令行参数启动，正式非开发包不包含该驱动。

## 复测

在 Unity 菜单选择 `Tools > 深渊猎手 > 验证 > 构建碎片回归开发包`，然后在项目根目录的 PowerShell 执行：

```powershell
$project = (Get-Location).Path
$report = Join-Path $project 'Logs/inventory-bundle-verification.txt'
$log = Join-Path $project 'Logs/inventory-bundle-player.log'
$runner = Start-Process -FilePath "$project/Builds/InventoryVerification/AbyssHunter.exe" -ArgumentList @('-batchmode', '-nographics', "--inventory-report=`"$report`"", '-logFile', "`"$log`"") -WindowStyle Hidden -PassThru
$runner.WaitForExit()
$runner.ExitCode
Get-Content $report
```

报告末行应为 `DONE | PASSED`，且进程退出码为 0。正式包通过 `Tools > 深渊猎手 > 构建 > 构建 Windows 发布版` 构建，输出至 `Builds/Windows-v<版本号>/`。

## 第一关前厅图形回归（2026-11-09）

在第一关开发包原有 `--inventory-report=<绝对文件>` 参数之外，增加 `--foyer-capture=<绝对目录>` 和 `-screen-fullscreen 0 -screen-width 1600 -screen-height 900`；移除 `-batchmode`、`-nographics`，使用正常桌面图形窗口。开关只用于开发验证，正式非开发包不包含驱动。截图四站位覆盖入口、穿门后、战区西侧、桥前，检查新建筑无碰撞、材质及遮挡淡化；产出 `01-foyer.png` 至 `04-foyer.png`，需实际查看图片，不能只读布尔断言。

11 月 9 日 22:56–22:57 重建 Addressables、开发包及正式配置包均成功，0 错误/0 警告。第一关有图形 `Logs/inventory-foyer-graphical.txt` **29/0**，四张图 `Logs/foyer-player-review/` 已查看；第二关无图形 `Logs/inventory-depths-after-foyer.txt` **24/0**，均退出码 0。第一关 6→投入4→剩2，第二关 9→投入6→剩3，以及取核/撤离/死亡重开/返回菜单通过。使用合成身份和受控位置/击杀，不代表真实认证、完整人工战斗/听音或性能验收。构建日志的 Bee Analytics 文件占用提示及证据边界见 HANDOFF。

## v0.3.0 多关卡回归

2026-11-13 前厅断面与下沉层次精修：11:40 双包/Addressables 构建成功，0 错误/警告；第一关有图形 Logs/inventory-foyer-refine.txt 29/0，第二关无图形 Logs/inventory-depths-after-foyer-refine.txt 24/0，退出码均 0。沿用 --foyer-capture，四张实际图在 Logs/foyer-refine-player/，已查看。原物品身份、掉落、撤离与重开流程通过；受控位置/击杀不代替完整人工战斗、听音或性能评审。

2026-11-01 实际 Windows x64 开发包：第一关 23 项通过、第二关 24 项通过，均 0 失败、退出码 0；两份报告分别为 `Logs/inventory-v030-first.txt` 和 `Logs/inventory-v030-depths.txt`。Addressables 已重建，开发及正式构建均 0 错误、0 警告。此项不涉及真实账号认证。

当前驱动还检查两关导航、暂停、背包、胜利后重开、死亡后重开及返回菜单。第一关沿用上方命令，建议报告命名为 `inventory-v030-first.txt`；第二关在参数数组中增加 `--inventory-level=abyss-depths`，报告使用 `inventory-v030-depths.txt`。第二关验证 9 枚掉落 → 投入 6 枚 → 剩 3 枚，并检查侧廊导航连通。

2026-11-01 23:04 浮空裂隙从零重制后的最新回归：重建 Addressables 与两个 Player 成功，均 0 错误、0 警告。第二关 `Logs/inventory-floating-rift.txt` **24/0**、第一关 `Logs/inventory-floating-first.txt` **23/0**，退出码均 0。此项仍为无图形、受控击杀逻辑回归；新桥实际 WASD、护栏闪避和画面依据为 Editor 40/0 夹具及截图，详见 HANDOFF。

正式启动仍需要 PlayFab 联网认证；只有带显式回归参数的开发包使用测试旁路，且不创建真实账号或本机账号解锁记录。最新实际执行结果见 [HANDOFF.md](HANDOFF.md)，不得用旧版 16 项报告作为当前两关验证证据。

2026-11-02 第一关美术优化后的资源回归：重建 Addressables、开发包和正式包均成功（0 错误、0 警告）。第一关 Logs/inventory-first-art-polish.txt 23/0，第二关 Logs/inventory-depths-after-first-art.txt 24/0，退出码均 0；无图形受控验证，不代替美术人工验收。第二关场景没有修改。

2026-11-02 第二关美术精修后的实际 Player：Logs/inventory-rift-art-polish.txt 24/0、Logs/inventory-first-after-rift-art.txt 23/0，退出码均 0。Addressables 重建、开发及正式构建均成功，0 错误、0 警告。保持每次 Player 构建只生成一次资源的顺序；无图形受控逻辑回归不代替人工画面/战斗验收。

2026-11-02 12:19 第二关第二轮造型精修后的最新构建：Addressables、开发包、正式包均成功，0 错误、0 警告。实际独立 Player 第二关 Logs/inventory-rift-round2.txt 24/0、第一关 Logs/inventory-first-after-round2.txt 23/0，退出码均 0。仍为无图形受控逻辑回归；第二关实际输入/画面依据为本轮 Editor 40/0 和 Game 截图，不代表 Player 人工视觉或帧率验收。

2026-11-02 16:01 入口融合后的最新构建：Addressables、开发与正式 Windows 包均成功，0 错误、0 警告。第二关有图形受控回归 Logs/inventory-entrance-graphical.txt 27/0，新增入口淡化、Shader 和恢复三项；第一关无图形 Logs/inventory-first-after-entrance.txt 23/0，退出码均 0。第二关仍验证真实资源包掉落及 9→投入6→剩3/撤离/重开。

有图形回归从原有第二关命令移除 `-batchmode` 与 `-nographics`，加 `-screen-fullscreen 0 -screen-width 1600 -screen-height 900` 和 `--entrance-capture=<绝对目录>`。三张实际 Player 图在 Logs/entrance-player-review，已查看；受控位置、无敌与击杀仍不代替完整人工操作、战斗、听音或性能评审。正式非开发包无此驱动，也没有新增游客认证入口。

2026-11-02 16:38 中段守望台升级后再次重建 Addressables 与双包，均 0 错误/警告。第二关有图形 Logs/inventory-watch-graphical.txt **32/0**、第一关无图形 Logs/inventory-first-after-watch.txt **23/0**，退出码均 0；原物品身份、真实包掉落/撤离和入口淡化恢复继续通过。第二关在原有有图形参数与入口截图开关外增加 `--watch-capture=<绝对目录>`，在第二遭遇存活时检查中段无新增碰撞、Shader 及三处角色视线；截图 Logs/watch-player-review 已查看。截图位置受控、玩家无敌、击杀受控，不能代替完整人工战斗/听音或帧率评审；正式非开发包不包含此驱动。

2026-11-02 17:11 左侧封印井最终版重建 Addressables 与双包，均 0 错误/警告。第二关有图形 Logs/inventory-well-graphical.txt **37/0**、第一关无图形 Logs/inventory-first-after-well.txt **23/0**，退出码均 0。沿用 `--watch-capture`，另检查北桥遮挡淡化/南桥恢复、两处视线及铭文 URP 发光关键字；五处图存 Logs/well-player-review/，方井和两侧桥图已查看。发光材质需显式设置 GI 发光标记，否则当前 URP 在构建校验时会移除手动启用的 _EMISSION。该回归仍使用受控位置/无敌/击杀，不等同完整人工战斗、听音或性能验收。

2026-11-02 第二关统一地板材质后，17:44 开发包/Addressables 构建成功，0 错误/警告；第二关有图形 Logs/inventory-floor-graphical.txt **37/0**、第一关无图形 Logs/inventory-first-after-floor.txt **23/0**，退出码均 0。未改原回归驱动，沿用已有截图开关，图存 Logs/floor-player-review/ 与 floor-player-entry/；中段/左侧平台与桥面的统一纹理在实际 Player 图中已检查。正式包同次构建遇到配置文件占用后单独重试，17:51 Addressables 与正式包成功，0 错误/警告，报告 Logs/v030-release-build.txt 已更新为本次实际成功结果。


2026-11-03 祭坛圣龛版本：14:09 Addressables、开发和正式包均成功，0 错误/警告；第二关有图形 Logs/inventory-altar-graphical.txt **43/0**、第一关无图形 Logs/inventory-first-after-altar.txt **23/0**，退出码均 0。新增显式 --altar-capture=<目录>，在第三遭遇敌人存活时检查新圣龛材质、无碰撞及四机位猎手视线，截图 Logs/altar-player-review/；原入口/中段检查保留。新建筑可见性通过不代表原核心/紫晶近身遮挡已解决，完整人工战斗与性能仍待验收。


2026-11-03 21:19 晶体遮挡版本：Addressables、开发和正式包均成功，0 错误/警告；第二关有图形 Logs/inventory-crystal-graphical.txt **51/0**、第一关无图形 Logs/inventory-first-after-crystal.txt **23/0**，退出码均 0。沿用 --altar-capture，新增 13 处独立晶体组件、贴近核心淡化/暂停保持/离开恢复及西侧晶簇检查；四张实际图 Logs/crystal-player-review/ 均已查看。首次受限隐藏运行出现 12 次截图失败，记录保留 Logs/inventory-crystal-hidden-attempt.txt；正常桌面可见窗口复跑通过。截图开关需可实际渲染并写出图片的图形 Player；不能以状态布尔检查代替画面验收。完整人工战斗、连续镜头和性能仍待验收。


2026-11-15 桥廊版本：17:34 Addressables/开发包构建成功，0 错误/警告；第一关有图形 Player 39/0、第二关无图形 24/0，退出码均 0。报告 Logs/inventory-bridge.txt、inventory-depths-after-bridge.txt。第一关在 --foyer-capture 外增加 --bridge-capture=<绝对目录>，检查十八处模型与材质、四处角色视线、两座桥的实际胶囊双向连续移动；最终四图 Logs/bridge-player/ 已查看。首次测试以 y=0.1 放置中心原点的胶囊导致四次通行失败，改为按胶囊底部计算安全起点后通过，保留首次报告，未改桥面或玩家控制。受控移动/无敌/击杀不等同人工全流程与性能验收。本批未重建正式配置包。

有图形开发包可加 `--start-weapon=Sword`、`--start-weapon=Axe` 或 `--start-weapon=Crossbow` 走选关和选武器界面。一次运行选择一种武器，配合 `--weapon-review=<绝对目录>` 记录选择页、验证局内 Q 锁定及所选武器的攻击。重斧和轻弩可再加 `--weapon-motion`，按每秒 30 帧录制所选武器的一次攻击，共 27 帧。
