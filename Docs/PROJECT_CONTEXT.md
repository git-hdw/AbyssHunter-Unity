# 项目长期知识

最近核对日期为 2026-12-07。路径均以仓库根目录为基准。先读根目录 [AGENTS.md](../AGENTS.md)，长期目标与阶段验收见 [PROJECT_VISION.md](PROJECT_VISION.md)，当前详细进度见 [HANDOFF.md](HANDOFF.md)。

编辑器回归套件在启动时把总报告标记为 RUNNING，每组开跑前也重置该组报告。退出 Play 时，只有当组报告同时有检查结果且末尾为 DONE 才继续。用户提前停止 Play 时，总报告说明中断的组并写入 DONE | FAILED。账号专项仅判定本次账号组，完整套件判定六组。运行记录见 HANDOFF。

## HUD 与独立包性能采样

沉没遗迹的护焰引导由 GamePresentation 读取首场遭遇进度并订阅 Health.GuardConsumed。初入关提示灯火消耗，进入遭遇后提示观察刀锋亮起和锁向。实战首次护焰成功时显示短暂确认，按远征计时自动收起。跳过操作并打完首场遭遇也会收起，重开远征时重新显示。

GamePresentation 在主菜单场景关闭垂直同步、且原帧率目标高于 60 或使用默认值时，为菜单设定 60 FPS。退出场景时还原进入前的目标。开发包可用 `--menu-pacing` 对照菜单的进程 CPU 开销并检查场景切换。

Windows 正式配置构建从 LevelCatalog.BuildScenes 取得主菜单与五关。PortfolioTools 随包复制角色、地牢及字体许可，有对应版本文档时一并复制为「版本说明.md」。当前本地候选版 v0.4.3 的附件和校验信息见 HANDOFF。

Windows 图形开发包的 `--campaign-review` 在首次场景加载前设置隔离账号域、内存猎手身份及独立本机档案，使用实际场景准入和界面逐关解锁。该模式跳过开发包的单关直达分支，复用独立包的远征检查，胜利时从结算进入下一关。正式构建排除验证驱动。命令行与证据说明见 [独立包回归](inventory-bundle-regression.md)。

本机主音量存于 PlayerPrefs 的 `AbyssHunter.Audio.MasterVolumeStep`，取值 0–10，默认 10。GamePresentation 在首个场景加载前初始化 AudioListener.volume，设置页每次调整立即保存。场景中的音乐、环境声与战斗声源继续使用各自的相对音量。

狩猎手册由 GamePresentation 管理。主菜单入口列出三种出战武器，远征暂停入口从玩家的 PlayerMeleeAttack 读取当前装备。Handbook 状态阻断玩法输入，返回时重建暂停菜单，继续狩猎才恢复时间。

GamePresentation 在创建 HUD 时填入初值，随后由 HealthChanged 更新生命文字，由 PlayerInventory.Changed 更新碎片和药水计数。暂停时这两个事件仍生效。血条插值逐帧运行，计时文字只在整秒变化时格式化，普通寻路文字只在方向或整数距离变化、或遭遇结束需要恢复时格式化。

五关 Windows 开发包的固定采样入口为 `--frame-profile`，参数与采样路线见 [独立包回归](inventory-bundle-regression.md)。逐帧 GC 指标来自整个 Player。复测时应核对设备、画质、分辨率、在场敌人数和守卫接战状态。

命中火花由 `HitImpactVfx` 管理。远征初始化时创建六个粒子对象和一个共享材质，遇到更高并发时按需扩容到该关的峰值。每次发射复用粒子配置和渐变，按命中类型更新顶点颜色和 MaterialPropertyBlock。发射结束自动停用并归还对象，场景卸载销毁共享材质。独立包的 `--throne-profile` 记录断冠台紫环、战斗残影、无灯之王转阶段和永夜。命中特效的同步发射耗时与材质存活数通过另一个专项测量。

## 后三关环境美术

`LateExpeditionArt` 接入三个关卡各自的生成器。已有场景用「环境 / 应用后三关美术」，保存前备份场景并比对碰撞体及玩法组件，重新计算信标至核心的 NavMesh 路径。美术层仅以专用根挂入各关，其资源由 `Assets/_Game/Art/LateExpeditions/` 保存。菌林地表和采药栈菌的显示 Mesh 从原碰撞 Mesh 复制添加 UV，颜色沿地表变化。菌林按入口、隘口、母床三段合批，新菌冠代码使用菌林地形的岸线数据。圣殿和王座复用已有许可齐全的 KayKit 模块作外层结构。开发包可用 `--late-art-review` 检查美术根、碰撞排除与实机画面。

## 深渊王座

第五关 `abyss-throne` 使用独立场景 `Assets/Scenes/AbyssThrone.unity`，前置为圣殿撤离。渡口与断冠台由偏东的悬桥相连。生成器从独立场景副本复用远征组件、敌池及火种交互，构建王座地形、石柱和独立导航。再次运行“创建或检查深渊王座”检查已有场景。

断冠台的法师池加载 `GraveSummoner`，沿用 RiftCaster 的火球和短退。紫环标记可走的召祭点，1.35 秒内受伤或被击退会打断。每名召祭者预先创建一名 `GraveShade`，召出后复用普通近战与独立生命，最多存在 9 秒，可被击杀。击倒召祭者立即清除仪式和残影。残影无掉落，不登记为远征守军，出现与消失时 HUD 会更新实时威胁数量。`ThroneSummonerSetup` 同时支持已有场景与初始生成器。以圣殿为模板新建王座时恢复原有守军阵容。

无灯之王沿用守卫战生命周期。加冕阶段交替释放锁定玩家落点的烬印和中央安全的王冠环。半血后首次施放永夜，并在后续循环中再次使用。蓄势期间王印封闭，若咏唱完成则回复 28 生命，范围内的玩家承受 24 点伤害。靠近王座按 F 可以打断咏唱，打开 3.2 秒反击窗口。终局胜利使用远征的单次结算及账号存档路径。

永夜用紫圈显示 7 米伤害范围，用内缘标明半径 5 米的护焰打断区。内缘青色表示护焰就绪，提示随玩家是否进圈而变。护焰冷却或灯火不足时内缘转灰并提示退出紫圈。打断距离以地面水平位移计算，与内缘外边界一致。打断、自然结算和脱战时隐藏内缘。

## 失落圣殿

`lost-temple` 对应 `Assets/Scenes/LostTemple.unity`，前置关卡为 `fungal-forest`。选关页使用双列排布。编辑器菜单“关卡 / 创建或检查失落圣殿”首次在独立场景副本建立外庭、门廊和内殿，复用已有 KayKit 柱、墙、石砖与祭坛材质，生成专用发光材质和导航。再次执行只打开并检查已有的圣殿。入口至核心的地面连续导航、封门的物理碰撞分别验证。

外庭和内殿各以一名石印仪卫替换普通骷髅。仪卫复用骷髅的动画事件和掉落，在追击及停步举盾时拦下正面约 110° 内的武器命中。近身停步后先固定盾面 0.72 秒，出刀与 0.85 秒收招时露出正面。玩家在 3 米内按 F 可拆盾 2 秒，照常消耗护焰能量并进入冷却。轻弩按弩矢入射方向判断抵挡。仪卫池只预热一名，回收时取消护焰订阅并清除符盾与音效。`TempleShieldbearerSetup` 由圣殿生成器调用，也可用“接入石印仪卫”添加至已有圣殿，保存前保留场景备份。

TempleRuneGate 初始化时从门板查找原有三道「门印」并按局部 X 排序。石柱和门印共用未点亮的石印蓝与接通后的日轮金。每次正确描印，从柱顶向对应门印呈现 0.55 秒导光，暂停时停在当前进度。失败时门印和石柱同时熄灭，导光立即中止，并启动原有反噬。生成器为新场景写入未接通状态，现有圣殿在运行时更新。

外庭清场后，玩家靠近三座有刻痕的石台，依次按 E 接通一纹、二纹、三纹。跳过前一印会熄灭已接通的纹路，并在玩家脚下锁定半径 2.4 米的反噬光圈。外圈标记伤害边界，内圈在 1.25 秒内收束。留在圈内会受到一次 16 点伤害，玩家可以走出外圈或在收束前施放护焰。预警期间暂停会冻结机关，连续交互也不会叠加伤害。完成后在门前施放 F 护焰，门体沉降后解除碰撞。机关使用当局状态，重开会复位。内殿守军掉落与信标扣费沿用远征背包和撤离结算。

西南角的归灯石龛是独立预制体，使用圣殿原有地面、KayKit 砌石模块和独立碰撞。到达封石可看到残月凹痕；取核后残月转金，在石龛北侧近身按 F，封石与顶板下沉。走入龛内并按 E，可收入两枚碎片。领取时记录背包未能装入的余量，取尽后显示守灯人遗刻。主路的三枚信标费用照常计算。每次出征重新装配石龛，仅成功撤离的余额计入账号。

“关卡 / 创建或检查归灯石龛”在独立预览场景生成 `Resources/TempleReliquary.prefab`。失落圣殿的生成入口也会检查该预制体。现有场景在远征启动时装配，无需重建关卡或烘焙整张导航。

## 两场守卫战

`EncounterGuardian` 管理接战、半血转阶段和脱战复位。各守卫定义自己的招式、前后摇、受击窗口与 HUD 文字。远征任务通过同一守卫引用控制取核、导航、血条及结算计数。菌林的场景引用继续指向原有守卫。带三印门的圣殿在当局初始化时，使用石印蓝与日轮金材质在圣坛前组装日冕仪，重开随场景复位。

圣殿内庭清场后，走近守卫会唤醒日冕仪。日轮先朝玩家锁定光轨，两端各延伸 8 米，半宽 0.95 米；蓄力 1.15 秒后命中造成 17 点伤害。轴心在蓄力时受保护，在收招时可以用武器击中。半血后，首道光轨结算才出现与其垂直的第二道预警，第二击后有 1.9 秒反击窗口。以护焰接住第一击，可以截断第二击，并将反击窗口延长至 2.75 秒。击败守卫后才能取核。

## 营地成长

远征成功撤离时，`GamePresentation.EndRun` 通过 `MatchResult.TryEnd` 领取一次结算权，将任务背包内余下的深渊碎片、关卡完成状态和最佳用时一起写入当前本机账号档案。信标已消耗的碎片只计入收集统计。失败或主动离场时随身碎片随本次远征结束而清空。

`AccountProgress` 的 v2 增加营地余额和体魄等级。v1 读入时保留关卡与最佳用时，两项成长初值为零，下次成功写入时升级文件。写入时取得该账号的独占文件锁，重新读取当前数据，再以临时文件替换主档。训练按玩家看到的等级校验报价。三个等级各增加 10 点出征生命上限，依次消耗 2、4、6 枚碎片。选关页是营地入口，生命加成在创建当局玩家时从档案应用。

v3 档案加入回烬等级，v1 和 v2 迁移时从未习得开始，保留原有关卡、最佳用时、营地余额与体魄。回烬与体魄共用碎片，习得与精通分别花费 2、4 枚。出征时将技能等级应用到玩家随身的 `LastLight`。按 F 后 0.3 秒内由 `Health.GuardConsumed` 确认实际挡下一击，一级回 20 点灯火，二级回 30 点并缩短本次剩余冷却 1.5 秒。精准窗口使用游戏时间，常规格挡窗口为 0.8 秒；后半段只格挡。施放护焰仍触发驱雾与菌林守卫打断。

## 腐化菌林

`LevelCatalog` 使用稳定 ID `fungal-forest`，前置为 `abyss-depths`。选关、出战和胜利后的下一关共用既有账号进度与武器流程。构建场景列表随目录生成。第三关有独立的 `Assets/Scenes/FungalForest.unity`、地形、导航和菌冠网格。编辑器菜单“关卡 / 创建或检查腐化菌林”在场景已有时只打开并检查导航。

菌隘位于两处遭遇之间。灯火支付护焰能量后由 `LastLight.WardCast` 通知雾门。门按灯与碰撞体表面的距离判定，三米内驱雾，粒子消散后通道保持开放至本次远征结束。母床沿用近战、重锤及咒师混编，关底目标是取核、投入三枚碎片并撤离。

两处遭遇各以一名菌角冲猎者替换普通骷髅。`FungalRusher` 近至约 5 米时锁定方向并预警 0.88 秒，随后沿导航推进至多 6 米，结束后收招约 1 秒。预警和位移都用导航边缘与实体裁剪。用扫掠碰撞体确认猎手接触，每次最多结算一击 18 点伤害，沿用闪避无敌和护焰格挡。蓄势受伤会中断，击退也能清除正在推进的冲锋。`FungalRusherSetup` 接入已有菌林并由生成器调用。圣殿创建器以菌林为模板时清除继承的冲猎者池和数量。

首处遭遇清场后，西岸菌芽会对三米内的随身灯产生反应。停留一秒即可照出栈道，暂停时显现进度冻结。主路雾门仍由 F 护焰驱散。支路复用现有药水、拾取与背包逻辑，营地的药水每次远征可取一次。专用生成源 `FungalTrailSetup` 也由菌林初始生成器调用。对已有菌林使用“接入菌林采药人支路”，仅增加支路及相关引用，更新前备份至 `Logs/p2-trail`。

菌林母床由场景组件 `FungalGuardian` 守护。两波遭遇清场、猎手进入八米内时开战，离开十五米重置战斗。守卫复用 `Health`、武器命中事件和地面预警着色器。扎根阶段交替释放锁定落点的地刺与近身聚孢，半血进入裂冠阶段，加入有安全内圈的孢环。近身 F 可打断聚孢并延长反击窗口。攻击计时随玩法暂停，任务以守卫死亡及守军清场共同解封核心。现有场景可通过“关卡 / 接入菌林守卫”补装，初始菌林生成器也会接入。

裂冠地刺在锁定落点留下半径 1.8 米的余孢区，持续 4.8 秒。区内每连续停留 0.85 秒损失 6 点生命，离开时清空本次暴露进度。护焰在距余孢中心 3 米内可驱散，沿用灯火消耗和冷却。暂停冻结余孢，脱战、猎手阵亡或守卫死亡会清除。范围沿用守卫预警网格，浮孢粒子复用菌隘的雾材质，每次战斗只复用一个余孢效果对象。

## 当前开发增量（2026-11-23）

长期范围更新为五关完整游戏，路线见 PROJECT_VISION 顶部；此处记录首轮盘点的两关基础。PlayerMovement 新增默认 0.15 秒空格缓冲，以 Time.time 计时，仅在冷却到期时消费一次；不延长现有 0.2 秒无敌和 0.8 秒冷却。暂停/背包等输入阻断清除排队输入，保留正在暂停的闪避；死亡、结算、组件禁用和坠落清除闪避与无敌。仍通过 DodgeStarted 取消未命中攻击。场景和角色 Prefab 无需重新生成，旧序列化组件使用新增字段默认值。

HeavyCombatVerification 新增实际 Input System 输入检查：冷却不得绕过、近结束缓冲、无敌结束、单次消费、过早过期、暂停清除、立即闪避、禁用清理、重新启用不重放。本次结果见 HANDOFF，不以代码存在视为验证通过。

`PlayerMovement` 在闪避起步时记住当帧的世界方向。闪避从按键帧立即移动，给水平位移单独分配 0.2 秒预算。每帧仅消耗剩余预算以内的步长，CharacterController 仍处理整个帧的重力与碰撞。闪避期间继续读方向，下一次正常移动或缓冲闪避可使用最新方向。

完美闪避使用本次闪避开始后的前 0.12 游戏秒。敌人先按自身距离、锁向和遮挡结算；直接攻击命中时由 `Health.TakeCombatHit` 检查时机，每次闪避最多触发一次。普通刀锋、落锤、火球、冲锋和守卫的直接攻击均可触发。孢雾、符文错序和永夜保留普通伤害入口。无敌判定优先，护焰继续等下一次有效伤害。成功时护火灯回复最多 15 点能量，短暂发亮，HUD 显示「完美闪避」，玩家音源播放专属提示音。闪避与 HUD、灯光反馈均按游戏时间计时。

## 产品与已确定设计

普通骷髅接近后先转身，面对目标 18° 内才起刀。抬手时记录正前方，刀刃转为暖色，挥砍动画前摇以原速的 70% 播放。沿用 KayKit 双手挥砍第 0.467 秒的伤害事件，约半秒后检查目标是否在锁定方向左右各 48° 和实际刀距内，并用已有非分配射线检查实体掩体。命中或落空后收招 0.28 秒。受伤或击退可打断，伤害事件只消费一次；被护焰或闪避免除伤害时不显示红色受击火星。

猎剑右键蓄力 0.55 秒，蓄力时移动速度为平时的 45%。满蓄可以保持，松开时锁定出刀方向并播放已有 SwordSweep。该剪辑以 2 倍速从 0.18 秒处释放，到剪辑 0.48 秒接触位置需要 0.15 游戏秒。PlayerMeleeAttack 使用这个阶段时钟结算一次 58 点伤害，和轻击共用碰撞体去重与重锤破绽反馈。松键到下一次可攻击间隔为 0.85 秒。过早松手放弃蓄力，闪避、实际受伤和界面输入阻断会取消尚未结算的重斩。

三个关卡共用的 LastLight 负责护焰输入与灯火能量。F 消耗 50 点，初始上限 100，每游戏秒恢复 5 点，冷却 4 秒。Health 在 0.8 秒内拦下第一次有效伤害并触发 GuardConsumed，闪避无敌优先，格挡成功会点亮灯火、迸出火星并在 HUD 显示确认。剩余照明不依赖能量。能量随本局角色创建初始化，暂停和背包冻结恢复与冷却。

选关后在出发页点击武器，或按 1、2、3 选择猎剑、重斧、轻弩。选择才会加载关卡，整局锁定。重开当前关沿用本次选择，结算页进入下一关时可重新选择。SceneFlow 仅在内存保留本局武器，HunterVisual 初始化时装备。猎剑连续点按左键，依次下劈、横斩、突刺，每目标伤害分别为 25、25、36。前两段间隔 0.5 秒，第三段收招 0.74 秒；从冷却结束起有 0.35 秒续段时间。闪避和受击会打断本次连击。横斩及突刺分别在剪辑 0.48、0.58 秒触发一次 ApplyAttackDamage，动作以二倍速播放。HunterWeaponSetup.ConfigureSwordChain 单独接入这两段，完整武器生成也调用它。重斧使用 KayKit 双手长柄斧和双手横扫，右手握住柄底，斧柄随左手握点校正。横扫剪辑以 1.25 倍速播放，剪辑第 0.44 秒触发伤害事件，每目标去重结算 42 点，间隔 0.92 秒、判定半径 1.75 米、普通敌人击退 1.8 米。轻弩使用单手射击动画，按下攻击时确定瞄准点，发射事件所在帧在骨骼更新后从弩口生成弩矢。角色与弩口之间及后续飞行路径均检查实体遮挡。射程 12 米、速度 19 米/秒、首目标伤害 20、间隔 0.85 秒。两种武器在接触或发射前保持攻击朝向，闪避可取消待结算攻击。两关共用 HunterVisual；角色生成器调用 HunterWeaponSetup 更新挂点、剪辑、播放速度和动画事件。

遭遇期间，三个关卡的 HUD 显示已出场且仍能攻击的敌人数。普通骷髅提示挥砍，重锤守卫提示躲锤反击，烬火法师提示观察杖头聚火，重锤与法师同场时并列提示。敌人开始死亡动画就移出威胁提示，掉落、回收和遭遇结算仍走原时序。遭遇开始后隐藏触发点方位，清场后恢复下一目标的方向。

第二关持核时，GamePresentation 每 0.25 秒使用既有 NavMesh 查询到信标的完整可走路线和剩余距离。在有序归航符文连线三米内，方向采用符文路线前方的可通行点，临近转角再提示转弯。离开符文路线或前方被阻挡时，使用导航路径拐点。暂时取不到完整路径时显示“沿桥返回归途信标”。到达提示和点灯交互共用信标距离判断。

第二关守望台清场时，若玩家受伤且西侧悬台的固定药水仍在，清场横幅提示绕行取药和北桥返回路线。其余情况继续提示前往祭坛。固定拾取物的引用由浮岛地图生成器绑定，使用既有背包和治疗规则。

《深渊猎手》（Abyss Hunter）是面向 Unity 游戏客户端求职展示的单人 3D 俯视角动作 Demo。通过源码、Windows 包和实机视频展示完整玩法、重击决策、资源管理及问题排查能力。首关名为“沉没遗迹追猎”。玩家是兜帽持剑猎手，两关均有普通骷髅与重锤守卫，第二关另有烬火法师，界面使用简体中文。

第二关的 `RiftCaster.prefab` 是普通骷髅的 Addressables 变体，沿用原掉落与回收流程。法师在 8 米内且视线畅通时锁向，蓄力 0.9 秒，火球以每秒 8 米直线飞行，单次命中造成 12 点伤害。实体掩体可挡弹，击退打断蓄力，死亡与回收清除在途火球。守望台与中央祭坛共用一个预热实例。烬火法师使用 Skeleton_Mage、Skeleton_Staff 和独立的 CinderMageAnimator。举杖时火种随杖头移动，发射时切换到 Ranged_Magic_Shoot。CinderSpell 着色器在复用的面片上绘制火舌、轨迹与命中火星，伤害沿原弹道结算。独立配置菜单与完整地图生成器均调用 `RiftCasterSetup.Configure`。

蓄火升调、出膛和碰撞由 `CombatSfx` 合成并缓存。`RiftCaster` 为每个池实例复用两个空间声源，分别跟随法师和定位实际碰撞点。暂停时两个声源保留播放位置，击退时停止被取消的蓄火声，死亡或回收时停止两处播放。

每次法师释放火球后，在冷却内且猎手距离不超过 2.7 米时，最多尝试一次后撤。EnemyController 用 NavMeshAgent 的类型和区域掩码采样背离玩家约 1.65 米的点，优先正后方，再检查左右两侧的斜后方。整段可沿平台直行才进入 Retreat，抵达或 1.1 秒超时后回到攻击判断。没有退路时留在原地。击退取消后撤，死亡与池回收清除施法和撤退状态。

- 三段遭遇按顺序接近触发：入口 2 普通 → 庭院 1 重击 → 祭坛 2 普通 + 1 重击。
- 清除全部敌人后 E 取核，返回入口消耗 4 枚碎片点灯，再 E 撤离；清场不直接胜利。6 名敌人各掉 1 枚碎片，消费后剩 2 枚。核心是任务状态，不占背包；药水随机掉落，经背包使用。
- 重击强调识别预警、闪避、后摇反击。`Assets/_Game/Combat/BruteAttack.asset`：蓄力 0.8 秒（追踪 0.3、随后锁向）、落锤 0.12 秒、范围 3 米/110°、伤害 25、后摇 1.1 秒；首次后摇受击可击退并延长 0.25 秒，不能无限延长。橙色预警、青色反击窗口与环境装饰配色保持可辨识。
- 环境装饰不应无意增加阻路碰撞，保留既有行走路线与导航。模型和环境已保存为资产，打开工程无需重新生成。
- 第二关起航浮岛入口的石拱门位于玩家往返路线上。左右拱墩各占门宽四分之一，中央门洞净宽 5.9 米。两墩与外侧两根高柱的实体由 `KayKitEntranceSetup` 随模型生成，各用一个盒形碰撞体和同尺寸的导航障碍。遮挡淡化仍由显示模型负责。运行包的入口回归同时覆盖角色与导航，回程从较窄引桥的可走区域斜向检查两侧拱墩。
- 重锤的地面扇形从蓄力起就显示完整危险区。HeavyAttackPresentation 在 LateUpdate 按控制器的 PhaseElapsed / windup 计算内弧半径，通过已有 MaterialPropertyBlock 传入 AttackTelegraph。锁向后保持暖红外框，落锤时隐藏内弧，后摇时整个扇形关闭。美术表现沿用同一个网格和材质，暂停与池复用沿用同一阶段时钟。
- 已造成伤害且重锤在后摇接受本次击退时，PlayerMeleeAttack 将该目标的迎剑侧火花改为青色，并在原 HitConfirmed 通知前汇总本刀是否命中过破绽。CombatSfxPlayer 每刀选择一次命中音，击杀优先于反击。HeavyAttackPresentation 读取控制器已有的后摇击退状态，在本次后摇余下时间显示“反击命中”。闪避不是反击的额外触发条件，侧移避锤后的有效反击同样生效。

左键按下时记录相机射线最先命中的非触发碰撞体。实际出刀时重新核对存活、启用、目标层和近战自动瞄准距离；点中有效近身目标则优先朝向它，点击空地或目标失效时沿用原近邻查询。选敌只控制朝向，伤害仍由动画事件的范围查询结算。重锤锁向末段的头顶文字改为浅金色“即将落锤”，与地面内弧共用阶段时钟，持续时间取 0.2 秒与锁向时长一半中的较小值。

## 环境与依赖

`ProjectSettings/ProjectVersion.txt`：Unity **6000.3.23f1**；`Packages/manifest.json`：URP **17.0.1**、Input System **1.16.0**、AI Navigation **2.0.9**、Addressables **2.9.1**、UGUI **2.0.0**。目标 Windows x64，`ProjectSettings/ProjectSettings.asset` 当前 bundleVersion 为 **0.3.0**（尚未发布）。

Test Framework、Timeline、Visual Scripting 的包存在不等于已建立对应测试/玩法体系。玩家目前直接读取 Input System 设备状态；敌人池为 `Queue<PooledEnemy>` 自建实现；加载等待使用协程和 AsyncOperationHandle，不应描述成 Task 多线程系统。本机编辑器历史路径为 `D:/6000.3.23f1/Editor/Unity.exe`，换机器须重新定位。

## 核心链路和生命周期

1. `Assets/Scenes/MainMenu.unity` → 邮箱登录 → 选关 → `SceneFlow.LoadLevel()` → SampleScene 或 AbyssDepths。无参 LoadGame 兼容第一关，RestartLevel 重开当前关。`SceneFlow` 切场景前恢复 `Time.timeScale`；菜单编辑态空场景是正常状态，人物与遗迹在 SampleScene。
2. `GamePresentation` 在运行时注册 `sceneLoaded`，为主菜单及关卡目录中的场景创建各自的展示管理器和 Canvas，停用旧屏幕 UI，保留世界空间血条。Login/LevelSelect/Menu/Intro/Playing/Paused/Inventory/Finishing/Result/Transition 统一管理输入和时间；HUD 数据来源仍是玩法组件。场景销毁解除订阅并恢复时间状态，重开重建场景状态。
3. `EnemyPool.Start()` 异步加载 Addressable Prefab，检查结果后预热；`EnemyWaveSpawner` 等两个池就绪再开始遭遇。池加载失败则停止生成。出池启用组件并重置状态；`Health.Died` 触发 `PooledEnemy` 延迟回收，`Defeated` 通知生成器扣减计数，然后停用入队；池销毁释放资源句柄。
4. 玩家输入 → `PlayerMovement`/`PlayerMeleeAttack` → Animator → `AttackAnimationEventRelay` → 物理查询、`HashSet<IDamageable>` 去重 → `Health` 事件 → 受击反馈/UI/死亡。闪避取消待命中攻击。敌人 `EnemyController` 使用 NavMeshAgent + FSM；重击阶段时钟负责伤害，旧动画命中事件被忽略。
5. `EnemyItemDrop` → `PickupItem` → `PlayerInventory`；`InventorySlot`、计数、扣除均使用 `ItemData.HasSameIdentity`。`ItemDatabase` 按 ID 查资产，`HealingItemData.TryUse` 通过多态实现治疗。
6. `AbyssExpedition` 读取遭遇进度和背包碎片，维护 HasCore/BeaconLit/Extracted；交互先检查存活、结算和 UI 阻断。公告/完成事件交给展示层，`MatchResult` 标记对局结束。`AbyssAtmosphere`、`LastLight`、`AbyssSoundscape` 跟随玩法状态驱动归途灯火、镜头和声音。

## 文件地图

下表中目录后的文件名均属于该目录，保持实际大小写。

| 领域 | 真实路径与入口 |
| --- | --- |
| 移动、闪避、镜头 | `Assets/_Game/Scripts/Character/`：`PlayerMovement.cs`、`PlayerAnimationController.cs`、`TopDownCamera.cs` |
| 命中与反馈 | `Assets/_Game/Scripts/Combat/`：`PlayerMeleeAttack.cs`、`AttackAnimationEventRelay.cs`、`IDamageable.cs`、`Health.cs`、`PlayerHitFeedback.cs`、`DamageFlash.cs` |
| AI、池、掉落 | `Assets/_Game/Scripts/Enemy/`：`EnemyController.cs`、`EnemyState.cs`、`EnemyAnimationController.cs`、`EnemyPool.cs`、`PooledEnemy.cs`、`EnemyWaveSpawner.cs`、`EnemyItemDrop.cs`、`HeavyAttackProfile.cs`、`HeavyAttackPresentation.cs` |
| 背包 | `Assets/_Game/Scripts/Inventory/`：`ItemData.cs`、`InventorySlot.cs`、`PlayerInventory.cs`、`PickupItem.cs`、`ItemDatabase.cs`、`HealingItemData.cs` |
| 物品资产 | `Assets/_Game/Items/`：`AbyssShard.asset`、`HealthPotion.asset`、`ItemDatabase.asset` |
| 任务和环境 | `Assets/_Game/Scripts/World/`：`AbyssExpedition.cs`、`AbyssAtmosphere.cs`、`LastLight.cs`、`AbyssOccluder.cs`、`AbyssSoundscape.cs` |
| UI 与场景流程 | `Assets/_Game/Scripts/UI/`：`GamePresentation.cs`、`PresentationTheme.cs`、`SceneFlow.cs`、`MatchResult.cs`、`GameFont.cs` |
| 账号与多关卡 | `Assets/_Game/Scripts/UI/`：`PlayFabAuthentication.cs`、`GamePresentation.Account.cs`、`LevelCatalog.cs`；`Scripts/Save/AccountProgress.cs`；`Resources/PlayFabConfig.json`（均位于 `Assets/_Game/` 下） |
| 第二关 | `Assets/Scenes/AbyssDepths.unity`、`Assets/_Game/Combat/AbyssDepthsNavMesh.asset`、`Assets/_Game/Editor/FloatingRiftMapBuilder.cs`、`Assets/_Game/Art/FloatingRift/`；旧地图迁移工具 `DepthsLevelSetup.cs` 保留 |
| 敌人逻辑根 Prefab | `Assets/_Game/Prefabs/Enemy.prefab`、`Assets/_Game/Prefabs/HeavyEnemy.prefab` |
| 显示 Prefab | `Assets/_Game/Prefabs/Characters/`：`HunterVisual.prefab`、`SkeletonVisual.prefab`、`GuardianVisual.prefab` |
| Animator | `Assets/_Game/Animations/`：`PlayerAnimator.controller`、`EnemyAnimator.controller`、`HeavyAnimator.controller` |
| 环境与导航 | `Assets/_Game/Art/Abyss/`、`Assets/_Game/Shaders/AbyssMist.shader`、`Assets/_Game/Combat/SunkenRuinsNavMesh.asset` |
| 构建配置 | `ProjectSettings/EditorBuildSettings.asset`、`Assets/AddressableAssetsData/`（敌人 Default Local Group） |
| 编辑器工具 | `Assets/_Game/Editor/`：`AbyssLevelSetup.cs`、`HeavyEnemySetup.cs`、`CharacterModelSetup.cs`、`ChinesePresentationSetup.cs`、`AbyssArtSetup.cs`、`PortfolioTools.cs` |
| 视频 | `Assets/_Game/Scripts/UI/PortfolioCapture.cs`、`Tools/Encode-Portfolio.ps1` |
| 遗留检查点 | `Assets/_Game/Scripts/Save/SaveManager.cs`、`Assets/_Game/Scripts/Save/GameSaveData.cs` |

## 技术决策与历史结论

- **物品使用稳定 ID**：场景与 AssetBundle 会生成同一物品的不同 ScriptableObject 实例。曾出现背包 6 枚、任务 0/4 的成品包故障。最终统一按同一对象或非空、Ordinal ID 匹配，覆盖堆叠/统计/消费；不足不扣除。实际包验证了 6 → 投入 4 → 剩 2 → 撤离。不可退回引用相等判断。详见 [独立包回归](inventory-bundle-regression.md)。
- **重击伤害与动画解耦**：重击追踪/锁向/落锤/后摇由时钟控制，避免动画事件重复结算；玩家攻击保留事件驱动。替换模型时保留逻辑根与 Addressables GUID，通过 Humanoid 和事件转发接入；`animationContact` 需随重击动画同步。
- **统一展示与暂停**：旧 UI 并存曾有维护风险；当前入口为 GamePresentation。中文裁切已通过调整文本框并检查实际可见字符修复。开场暂停镜头不动、载入大时间步跳过动画，采用受限非缩放时间解决；菜单相机深色背景解决天空盒闪现。
- **单次远征边界**：旧检查点仅在内存保存玩家与背包，不保存敌人、任务或整场生命周期，因此存在远征时禁止 F5/F9。历史死亡后加载造成状态不一致，现拒绝死亡/结算后回滚。不能宣称已支持中途存档。
- **构建资源只生成一次**：PortfolioTools 先 BuildPlayerContent，临时关闭 Player 阶段重复 Addressables 构建，finally 恢复；非 Succeeded 明确报错，防止将 Unknown 当成功。保留此顺序。
- **美术许可和旧依赖**：KayKit Adventurers/Skeletons 使用 CC0；Noto 字体使用 SIL OFL。许可分别在 `Assets/KayKit/Characters/Adventurers/License.txt`、`Assets/KayKit/Characters/Skeletons/License.txt`、`Assets/_Game/Resources/Fonts/OFL.txt`。旧机器人资源可能仍被动画引用，未完成依赖检查前保留。

## 编译与验证操作

用匹配版本 Unity 打开工程并等待编译，先排除 Console 编译错误；这是 Unity 工程，不以单独 `dotnet build` 代替资产导入和 Player 构建。已有编辑器打开工程时直接使用它。验证前保存场景，以下菜单在编辑器中进入 Play，完成后检查报告及运行异常；不要将异步 Play 验证直接套用 `-executeMethod ... -quit`。

菜单前缀均为 `Tools > 深渊猎手 >`：

| 修改范围 | 菜单 | 报告 |
| --- | --- | --- |
| 战斗、敌人池 | `Verify heavy combat` | `Logs/heavy-combat-verification.txt` |
| 任务、背包、重开 | `Verify sunken expedition` | `Logs/expedition-verification.txt` |
| UI、暂停、转场 | `Verify Chinese presentation` | `Logs/presentation-verification.txt` |
| 环境、灯火、镜头 | `环境 > 验证微光与环境表现` | `Logs/atmosphere-verification.txt` |
| 模型引用 | `角色 > 检查模型引用` | `Logs/character-model-validation.txt` |
| 实际资源包 | `验证 > 构建碎片回归开发包`，再执行 [PowerShell 复测步骤](inventory-bundle-regression.md#复测) | `Logs/inventory-bundle-verification.txt`；末行 `DONE \| PASSED` 且退出码 0 |
| 发布构建 | `构建 > 构建 Windows 发布版` | `Logs/portfolio-build.txt` |

集成驱动位于 `Assets/_Game/Scripts/Enemy/HeavyCombatVerification.cs`、`Assets/_Game/Scripts/World/ExpeditionVerification.cs`、`AtmosphereVerification.cs`（同目录）、`Assets/_Game/Scripts/UI/PresentationVerification.cs`；独立包驱动为 `Assets/_Game/Scripts/Inventory/InventoryBundleVerification.cs`，只在编辑器/开发构建编译且须传入 `--inventory-report=<绝对路径>`。独立回归使用无图形、受控移动、无敌和直接伤害，仅证明逻辑，不能替代人工操作、画面和听音。

发布输出 `Builds/Windows-v<bundleVersion>/AbyssHunter.exe`；碎片开发包输出 `Builds/InventoryVerification/`。`Builds/Portfolio/` 为旧入口产物，不能用作当前修复版依据。重建工具 `Configure sunken expedition`、角色配置和环境应用会覆盖生成区域的手工修改，不要为“启动游戏”执行。

## 限制、证据与维护

当前工作区新增第二关“裂隙回廊”和 PlayFab 邮箱认证入口；第一关成功撤离后按账号在本机解锁第二关，无整场持久化存档。Title ID 已配置为 1302F5，真实账号与恢复邮件仍待验收。屏幕 UI 集中于运行时创建，旧 UI/检查点代码仍留存；尚未做大规模拆分或清理。战斗时序、池复用、物品身份、暂停/结算、场景重建和 GUID 迁移均是高风险区域。

发布历史：`40f33a3` 为角色替换前基线，`e41e6b4` 发布 v0.2.0，`c31aed2` 补充视频入口。既有交付记录确认上传完成，参见 [v0.2.0 Release](https://github.com/git-hdw/AbyssHunter-Unity/releases/tag/v0.2.0)；本次未重新联网核验。用户原视频历史路径 `F:/AbyssHunter演示视频.mp4` 不属于仓库依赖。

`Builds/`、`Releases/`、`Logs/`、`Recordings/`、`Library/`、`Temp/` 等被忽略，新克隆不会获得本地报告、视频和运行包。关键验证结论须写入可提交文档，原始产物按需经 Release 分发。人工完整听音、视频评审及带硬件/分辨率/固定路线的 Player 性能报告尚缺记录；旧编辑器采样不能视为成品性能保证。当前证据和待办以 HANDOFF 为准。

详细设计按需阅读：`Docs/heavy-combat.md`、`Docs/sunken-expedition.md`、`Docs/character-models.md`、`Docs/abyss-atmosphere.md`、`Docs/presentation.md`；发布说明 `Docs/releases/v0.2.0.md`，历史变更 `CHANGELOG.md`。

## v0.3.0 工作区增量（2026-10-31）

- 账号和第二关的配置、职责及限制见 [accounts-and-depths.md](accounts-and-depths.md)。PlayFabConfig.json 已配置公开 Title ID 1302F5；缺少配置时不允许正式登录；不提供游客入口。
- 第二关使用独立场景与导航，主路连接三层浮岛，西侧补给悬台有固定药水。起航区 3 名普通骷髅，守望台 1 重锤与 1 火法师，中央祭坛 2 重锤、1 普通与 1 火法师。清场可收集 9 枚碎片，信标消耗 6 枚，余下 3 枚。
- GamePresentation.Account 负责账号表单、启动时恢复登录和选关。Windows Player 通过 WindowsLoginTicket 在当前系统用户的凭据管理器中保存 PlayFab 会话票据，PlayerPrefs 只保存自动恢复开关。PlayFabAuthentication 启动时向服务验证票据，按返回的 PlayFabId 打开 AccountProgress。退出账号清除登录记忆，通关进度仍按 Title ID/PlayFabId 隔离。LevelCatalog 管理关卡定义。
- HUD 碎片数量现在直接读取远征的稳定 ID 统计，修正旧版本将所有非治疗物品视为碎片的扩展风险。
- 新增字段保持第一关默认值：任务文案、声源坐标、镜头区域和归途点亮顺序。第二关创建工具不会重写第一关；新场景有单独 NavMesh 资产。
- 复制并移动关卡时，不能只移动预合并环境的 Transform：网格顶点可能仍使用第一关坐标。旧版第二关曾因此错位并重合批；该布局现已被全新多边形地图替代，新资产位于 `Assets/_Game/Art/FloatingRift/`。旧迁移工具遇到浮空地图标记会跳过，不可覆盖第一关环境合批资产。
- 验证结果以最新 HANDOFF 为准；账号夹具不是真实 PlayFab 认证，逻辑回归不代表完整人工听音或操作验收。

## 第一关美术增量（2026-11-02）

SampleScene 的光照、独立 Volume、石板/柱体显示网格、入口拱券、火盆、桥侧细节、祭坛断环与深渊岩层已优化。生成源为 AbyssArtSetup 及其 Portfolio partial，新资产在 Assets/_Game/Art/SunkenPolish/；不修改第二关或共享旧材质。326 个原碰撞体及其 Transform、第一关 NavMesh 和玩法配置保留。美术细节见 [abyss-atmosphere.md](abyss-atmosphere.md)，本轮运行证据见 HANDOFF。

## 第二关美术增量（2026-11-02）

AbyssDepths 已增加独立 RiftArtPolish 显示层：区域石材/裂纹、缺角护墙、倒悬岩瓣与碎片、三层深渊背景/雾/低量浮尘、起航青蓝晶簇/铜罗盘、中段紫色尖碑、终点橙金核心/仪式断环及独立 RiftVolume。新资产位于 Assets/_Game/Art/RiftPolish/，地图生成器同步调用精修流程。407 个原碰撞体和 Transform、独立 NavMesh、关卡 ID/流程保留，第一关场景未改。详见 accounts-and-depths 与 HANDOFF。

第二轮造型由 RiftArtPolish.Architecture.cs 同步生成：带斜切截面的分层石环、八角晶体设施与弧肋、肩切晶体、祭坛浮雕/开放悬冠、中段断续放射铺石及原井口内衬、沉积岩层与六处远景断拱。地面改用周期不规则石铺纹理。所有新增建筑为无碰撞显示网格；行走区仅有浅浮雕，较高祭坛悬冠前半部留空。继续按材质与空间区块合批，不增加动态灯或粒子预算；修改前后绘制采样及验收边界记录在 HANDOFF。

## KayKit 第二关入口资源接入（2026-11-02）

免费建筑资源为作者官方 KayKit Dungeon Remastered 1.0 仓库的七模型子集（包含后续新增门洞），固定版本与原始 CC0 许可记录在 Assets/ThirdParty/KayKitDungeon/SOURCE.md、LICENSE.txt、SHA256SUMS.txt。生成资产为 Assets/_Game/Art/KayKitEntrance，编辑器入口为 KayKitEntranceSetup.cs；Prefab 采用逻辑根/VisualRoot 分离且不添加碰撞。RiftArtPolish 在合批后调用入口显示生成；Architecture 在模型存在时略过旧入口石环/程序底座。第一关及既有导航不变，重建第二关仍保留此示范。当前覆盖入口与中段局部建筑，未迁移全关。已验证范围与人工/Player 待验项见 HANDOFF 最新记录。

入口资源后续扩大可见轮廓：KayKitEntranceSetup 生成开放石拱门、四根高低柱、31 块缺角铺石，仍只操作第二关入口显示层；七模型来源清单见 ThirdParty/KayKitDungeon/SOURCE.md。门洞模型自带木门在显示 Prefab 实例中移除。

入口融合迭代现由 KayKitEntranceSetup.Polish.cs 生成：71 块错缝石铺合成两个显示网格，边缘缺损与石缝底层衔接，使用低色差灰蓝石材；原起航地面仅更换显示材质。旧入口罗盘刻线停用显示，不修改归途符文引用。拱门与高柱从已导入 FBX 裁切出带封口的斜断面网格，原 FBX/导入设置保留；拱门、高柱和侧墙复用 AbyssOccluder，共七个遮挡组件，独立淡化，不能合并进铺石批次。生成器结构检查允许该显示子树新增淡化组件，其余原始玩法组件和碰撞仍严格比对。具体 Game、Player 与性能证据见 HANDOFF 最新记录。

中段由 KayKitWatchSetup.cs 单独生成，资产放 Assets/_Game/Art/KayKitWatch，场景显示根为“KayKit守望遗迹”。复用入口已有模型及断面 Prefab，在中段增加两个合批错缝铺石网格、东缘悬空残拱廊和原西侧受护井口内的石柱/衬墙；原守望台只更换显示材质。14 个启用 Renderer、10 个遮挡淡化组件，不新增碰撞、灯或粒子。独立菜单“环境 > 精修第二关守望战区”（Ctrl+Alt+Shift+J）只更新中段；入口和完整 Rift 生成会覆盖更大范围，不是启动步骤。完整 Rift 生成已在入口生成后调用同一中段源，重复应用检测原碰撞、玩法与入口/祭坛显示。祭坛于 2026-11-03 接入独立外围圣龛，见下文；中段工具仍不重建该区域。

后续左侧精修由 KayKitWatchSetup.Well.cs 生成“裂隙封印井”子树：后侧高残拱、西侧半拱、四根高低断柱、深色井壁与两层下沉拱券、三道断续封印和高处铭文。显示范围严格限制在原受护井口 x[-33,-28]、z[27.5,32.5] 内，保持两条侧桥及朝玩家方向开敞，不封盖井口、不添加灯/粒子/碰撞。中段总量因此变为 23 个启用 Renderer、15 个遮挡组件（上段 14/10 为初版）。铭文双面网格分别使用正反面顶点以避免法线抵消，生成时检查法线有效；不调整全局 Volume 掩盖网格异常。原 KayKitWatch 材质/铺石网格及入口/祭坛资源均保留，仅新增井专用资产。

井铭文的 URP/Lit 材质显式设置 BakedEmissive 标记并调用 FixupEmissiveFlag，再启用 _EMISSION；仅手动 EnableKeyword 会被当前 URP 的导入/构建校验按 GI 标记清除。此标记用于正确保留发光变体，本轮没有烘焙光照或新增灯。开发 Player 检查铭文材质的 _EMISSION 状态，避免 Shader 无报错却丢失发光表现。

## 第二关地板材质统一（2026-11-02）

RiftFloorSetup.cs 为第二关全部平台/桥面及入口、中段模块铺石统一冷灰石铺材质和世界坐标 UV（3.56 米重复单元，含两行/列错缝石纹）。20 个地面 Renderer 的上表面共享同一 Material，取消各区旧岩板纹理与尺度差异；已有模块石板造型保留。仅复制显示 Mesh 并改 UV/材质分组，平台竖侧/底面沿用深层玄武岩材质；不修改原 MeshCollider 网格、导航、Transform 或玩法组件，不替换符文/祭坛金属饰条。专用资产在 Assets/_Game/Art/RiftFloor，原美术资产和 GUID 保留。

独立菜单“环境 > 统一第二关地板材质”（Ctrl+Alt+Shift+U）重复应用并比对物理/玩法序列化和导航。RiftArtPolish、KayKitEntranceSetup、KayKitWatchSetup 在各自显示生成结束时调用同一地板源，局部重建也会恢复统一材质。正常打开工程无需重新执行生成器；本轮运行证据见 HANDOFF。

2026-11-03 审查收紧生成范围：只接受任务根下 16 个已知平台/桥面及入口、中段指定显示根下的铺石，不再仅凭存在 MeshCollider 判断地面；相同输出名称在写入前报错，避免不同对象覆盖同一显示 Mesh。当前 20 处地板资产保持不变。

## 第二关核心圣龛（2026-11-03）

KayKitAltarSetup.cs 复用既有 CC0 模型和断面 Prefab，独立生成“KayKit核心圣龛”。后方高残拱/旧铜浮雕、非对称长柱、下沉拱券与两侧低残柱位于原祭坛半径 14 米以外，中央战斗区、统一地板、核心交互、晶体及原仪式环全部保留。9 个 Renderer、4582 个模型三角形、6 个既有遮挡组件；没有新增碰撞、灯光或粒子。新材质独立位于 Assets/_Game/Art/KayKitAltar，不修改入口/中段资产或源 FBX。

独立菜单“环境 > 精修第二关核心圣龛”（Ctrl+Alt+Shift+L）只重建该显示根，重复执行并对比全部原场景组件，逐个 Renderer 检查不侵入平台；完整 RiftArtPolish 在入口/中段生成后调用同一源。原入口全场重建工具的快照只为该新显示根的 AbyssOccluder 增加例外，不放宽原玩法保护。AccountFlowVerification 增加实际 WASD 绕坛四点与视线检查；开发 Player 的 InventoryBundleVerification 新增显式 --altar-capture 参数，在第三遭遇仍有敌人时截图与验证材质/角色可见性，正式非开发构建不含该驱动。当前证据和完整人工品质待验项见 HANDOFF。


## 第二关晶体近身遮挡（2026-11-03）

RiftCrystalVisibility.cs 在原环境合批之后，将祭坛两侧六块“边缘晶簇”从两个显示批次中拆出，恢复源 Renderer 并添加 AbyssOccluder；原核心和六枚浮动晶体同样独立淡化，共 13 处。新批次 Mesh 单独保存于 Assets/_Game/Art/RiftVisibility，旧 RiftPolish Mesh、材质、晶体造型及变换保留，不增加碰撞、灯或粒子。六个独立 Renderer 增加少量绘制开销，实际性能仍须目标硬件评审。

AbyssOccluder 新增序列化 targetHeight，旧对象默认保持 0.35 米，祭坛晶体使用 1.1 米对准猎手上身；沿用缓存材质副本、遮挡射线和非缩放时间平滑恢复。生成器在 RiftArtPolish 完整生成末尾调用；局部菜单“环境 > 修正第二关晶体遮挡”（Ctrl+Alt+Shift+O）只改显示，重复应用并核对原碰撞/导航。正常打开场景不需要运行生成菜单。

开发 Player 的 --altar-capture 检查十三处组件、贴近核心淡化、暂停保持、离开恢复和西侧晶簇独立淡化；取核/撤离及死亡重开沿用现有真实资源包回归。正式非开发包不包含驱动。本轮最终验证状态见 HANDOFF，不能仅凭代码或历史报告宣称画面问题已解决。


## 第一关前厅模块化试用（2026-11-04 应用，2026-11-09 集中验证）

SunkenFoyerSetup.cs 仅接受 SampleScene，复用已导入且许可记录完整的 KayKitEntrance 显示 Prefab，通过独立显示根“沉没前厅模块建筑”替换入口旧柱/拱的显示；地板、原物理和任务对象保留。局部入口 Ctrl+Alt+Shift+F，完整 AbyssArtSetup 末尾接入同一源；完整生成前移除该显示根，避免被旧环境遍历/合批重复处理。场景及 SunkenFoyer 专用材质/门洞 Mesh 已实际保存；重复局部生成、原碰撞与入口至桥面的导航检查已执行，当前运行证据见 HANDOFF。

门廊、六根高低残柱、两侧下沉墙与拱券及旧铜浮雕共 12 个 Renderer，沿用 AbyssOccluder，不增加碰撞、灯或粒子。进口门洞的粗侧墩曾在实际镜头下造成道路视觉收窄；WidenGate 仅重映射该实例的显示网格横向顶点，保存独立宽门洞 Mesh，保留源 FBX/Prefab 与原通道碰撞。隐藏 21 个旧 Renderer，不删除逻辑对象或旧资产。

环境专项的恢复检查站位从 z=-5 移至 z=-7.5：原站位处于新门廊整块 Renderer 包围盒内，本应仍淡化；新站位完全离开门廊再验证恢复，没有放宽检查条件或修改运行时遮挡算法。2026-11-09 环境专项 23/0；首次失败记录保留在 Logs/foyer-environment-first-attempt.txt。

InventoryBundleVerification 新增第一关可选 --foyer-capture=<绝对目录>，需要有图形的开发 Player，记录入口/穿门后/战区侧面/通往桥面的四张图及材质、碰撞和视线检查。复用原真实包掉落、撤离和重开回归；不增加正式产品入口或免认证玩法。

前厅第二轮（11 月 9 日实现，11 月 13 日继续验收）：SunkenFoyerSetup 在宽门洞基础上以两个不同倾角的平面裁切原导入模型，补封断面并保留 UV，输出仍使用原专用 Mesh 的 GUID。侧面上层实墙改为开放门洞，前沿地板下方增加错位的浅/深两层拱券；显示量由 12 增至 14 个 Renderer，仍无新增灯、粒子或碰撞。浅层潮蚀石采用低亮度发光补足平台阴影下的可见性，深层维持暗色，未调整全局 Volume 或地板。生成 Mesh 名称与文件名保持一致以避免导入警告。实际运行结果及审美边界见 HANDOFF 最新条目。


## 第一关桥廊模块化显示层（2026-11-15）

SunkenBridgeSetup.cs 只接受 SampleScene，复用已有 CC0 KayKit 显示 Prefab，在 z=12、36 两座桥外设置下沉承重残拱、错落桥头断柱、旧铜浮雕及交替位于远侧的残拱。18 个 Renderer、四份独立材质位于 Assets/_Game/Art/SunkenBridge；无新增碰撞、灯光或粒子。桥面、护栏、地板材质、符文、环境声源与所有原场景组件保留；沿用 AbyssOccluder 处理近身遮挡，浅层微弱材质发光用于阴影轮廓。

独立菜单“环境 > 精修第一关桥廊”（Ctrl+Alt+Shift+B）重复应用并检查单一显示根、原物理与双桥三通行线的双向 NavMesh 路径。AbyssArtSetup 在完整生成开始移除旧桥廊根，在合批和前厅处理后接入相同源，避免下次重建丢失或混入旧环境合批。没有运行完整 Configure 或重建第二关。

“环境 > 桥廊集中验证与开发包”（Ctrl+Alt+Shift+H）先应用，再执行既有环境专项，通过后沿用 PortfolioTools 构建开发包。开发 Player 增加显式 --bridge-capture=<绝对目录>：第二段遭遇期间记录四处桥上画面、材质与视线，并以 CharacterController 连续移动检查两座桥的双向通行。受控移动/无敌并非人工操作或完整战斗验收，正式非开发包不包含该驱动。详细结果见 HANDOFF。

## 第一关终点祭坛（2026-11-18）

`SunkenAltarSetup.cs` 的局部菜单“环境 > 精修第一关终点祭坛”（Ctrl+Alt+Shift+K）打开 SampleScene，连续生成两次，检查单一显示根、11 个 Renderer 和零碰撞后保存。完整 `AbyssArtSetup` 在环境合批前清除旧祭坛显示根，在桥廊生成后重建祭坛。门洞和端柱位于末端护栏外，近景残石、旧铜纹及琥珀铜承印贴合既有仪式环与铜盘。材质沿用 KayKit 图集，只有承印使用专用的微发光材质。战斗与核心状态仍由原组件驱动。

在第一关有图形的碎片回归开发包命令中增加 `--sunken-altar-capture=<绝对目录>`，可保留 HUD，记录桥口、第三遭遇侧面、清场后取核前以及取核后走回桥口四处画面。回程使用玩家现有 CharacterController，截图检查打包材质及祭坛模型对猎手的视线。运行命令基础参数见 [独立包回归](inventory-bundle-regression.md)。
