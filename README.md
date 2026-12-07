# 深渊猎手 · Abyss Hunter

《深渊猎手》是一款面向 Windows x64 的单人 3D 俯视角暗黑奇幻动作冒险游戏，也是个人作品集项目。猎手携一盏护火灯深入五处遗迹，读敌人的前摇、闪避并反击，寻找核心，再以收集的深渊碎片点亮信标撤离。每次成功撤离解锁下一关，第五关通往终章「长夜尽处」。

当前源码版本为 **v0.4.3**。历次版本和本轮收官改动见 [更新记录](CHANGELOG.md) · [v0.4.3 版本说明](Docs/releases/v0.4.3.md)。

## 五关远征

| 关卡 | 玩法与场景 | Unity 场景 |
| --- | --- | --- |
| 沉没遗迹追猎 | 在断桥和遗迹庭院的三处遭遇中熟悉攻击、闪避与护焰，夺回祭坛核心。 | `SampleScene.unity` |
| 裂隙回廊 | 穿越浮岛与守望台，处理近战守卫和会拉开距离的烬火法师，也可绕行获取补给。 | `AbyssDepths.unity` |
| 腐化菌林 | 用护焰驱散孢雾，沿发光栈菌进入采药支路，再挑战两阶段菌林守卫。v0.4.3 重做了菌冠、菌褶、湿苔小径和洞底水面。 | `FungalForest.unity` |
| 失落圣殿 | 观察并按顺序激活三道门印，应对持盾仪卫和两阶段圣殿守卫，可另寻归灯石龛。残拱、暗铜地纹和日轮铜雕区分内殿的不同空间。 | `LostTemple.unity` |
| 深渊王座 | 越过余烬长桥，打断召祭并与无灯之王交战，在永夜中用护焰创造反击机会。桥下石构、玄岩断层和断冠背景衬托终战。 | `AbyssThrone.unity` |

## 战斗、成长与进度

- **战斗**　出发前选择猎剑、双手重斧或轻弩。猎剑可连续接三段攻击，也可蓄力重斩。压准敌人命中时机的完美闪避可回复灯火。普通守卫、重锤、施法者、冲猎者、盾卫和召祭者有各自的攻击节奏。
- **护火灯**　随身灯照亮遗迹，也能显露隐蔽栈道。主动护焰消耗灯火，可抵挡来袭伤害、驱散孢雾，并打断特定首领招式。
- **成长**　拾取碎片和药水，完成撤离后可在归途营地将带回的碎片投入体魄或护火灯技能「回烬」。成功过关后可重玩，并保留最佳时间。
- **存档与界面**　PlayFab 用于登录，通关解锁、最佳用时和训练按账号保存在本机。关卡采用单次远征，退出后重新开始本局。主菜单与暂停菜单提供狩猎手册和主音量设置。

| 操作 | 按键 |
| --- | --- |
| 移动与闪避 | WASD、空格 |
| 攻击、猎剑重斩 | 鼠标左键攻击，猎剑按住右键蓄满后松开 |
| 释放护焰、交互 | F、E |
| 背包、暂停 | I、Esc |
| 出发前选择猎剑、重斧、轻弩 | 1、2、3 |
| 结算后重开、回到选关 | R、M |

## 从源码运行和构建

1. 用 Unity Hub 打开工程，选择 **Unity 6000.3.23f1**，安装 Windows Build Support，并等待资源导入。
2. 在 `Assets/Scenes/` 打开 `MainMenu.unity`，进入 Play。首次启动需要联网登录或注册 PlayFab 邮箱账号。
3. 构建 Windows x64 包时，使用 Unity 菜单 `Tools > 深渊猎手 > 构建 > 构建 Windows 发布版`。构建会重建 Addressables，输出到 `Builds/Windows-v<版本号>/`。完整解压运行包后启动 `AbyssHunter.exe`。

工程主要使用 URP、Input System、AI Navigation、Addressables 和 UGUI。运行时代码位于 `Assets/_Game/Scripts/`，编辑器、场景生成与构建工具位于 `Assets/_Game/Editor/`。角色和部分遗迹模型使用 CC0 KayKit 资源，中文字体使用 SIL OFL。[项目长期知识](Docs/PROJECT_CONTEXT.md) · [角色模型来源](Docs/character-models.md) · [地牢模型来源与许可](Assets/ThirdParty/KayKitDungeon/SOURCE.md)

## 验收记录

- **v0.4.3** 的 Windows x64 正式候选包构建为 0 错误、0 警告，已解压启动至登录界面并正常退出。对应的图形开发包后三关共通过 233 项受控实机检查。
- **v0.4.2** 的图形开发包此前已从隔离新档连续解锁五关并到达终章，覆盖存档重读与通关后的重玩。
- **待人工验收**包括正式包真实账号登录后的五关连续试玩、混战手感和听音平衡。

[验收与交接记录](Docs/HANDOFF.md) · [独立包回归方法](Docs/inventory-bundle-regression.md) · [项目愿景与阶段进度](Docs/PROJECT_VISION.md)

早期展示版保留了首关实机演示和运行包。[v0.2.0 GitHub Release](https://github.com/git-hdw/AbyssHunter-Unity/releases/tag/v0.2.0) · [v0.2.0 实机演示视频](https://github.com/git-hdw/AbyssHunter-Unity/releases/download/v0.2.0/AbyssHunter-Demo-v0.2.0.mp4)
