# 《棋灵决》代码结构与设计取舍

**群岛版 · Unity 6 · C#**　｜　[跟一次首战下断点](CODE_READING_GUIDE.md) · [练习面试追问](INTERVIEW_GUIDE.md)

读项目先想一个问题，**为什么打完一场战斗，剑士的装备还在，技能冷却却清空了？** 装备属于本次探索，冷却属于单场战斗。沿着这两种数据的生命周期，就能看懂项目的主要结构。

以下说明基于当前场景、源码和程序集配置。设计理由是从实现效果归纳出的取舍。

## 1. 先看运行时，谁手里有什么

从 [Bootstrap 场景](Assets/_HGW/Scenes/Bootstrap.unity#L151) 启动，[BootstrapLoader.Start](Assets/_HGW/Scripts/Core/BootstrapLoader.cs#L10) 加载 MainMenu。[DemoMenu](Assets/_HGW/Scripts/UI/DemoMenu.cs) 负责标题、设置和暂停菜单。点击「开始远征」进入 [GameBoard](Assets/_HGW/Scenes/GameBoard.unity#L771)，调试地图时也可直接运行 GameBoard。

```text
GameBoard 场景
└─ IslandExploration                    地图控制器，挂在场景对象上
   ├─ grid / current / route            地图数据、所在格、待走路径
   ├─ encounters                        还留在地图上的事件和对应模型
   ├─ run → ChallengeRunState           本次探索，跨多场战斗
   │  ├─ DragonTeeth / Scrolls          龙牙、密卷等资源
   │  └─ Kit → ExpeditionKit            英灵选择、装备、卡组
   │     └─ Hex → HexProgression        强化等级、已领取记录和专属牌
   │
   └─ 遇敌时取得或添加 TacticalBattleDemo   战斗控制器，可重复使用
      ├─ run                            引用上面同一个探索对象
      ├─ battle → TacticalBattleState   每场重新创建的战局
      │  ├─ BattleUnitState             棋子位置、生命、护盾、行动次数
      │  ├─ BattleSkillStack            这场战斗的剩余次数和冷却
      │  └─ ActiveUnit / Mana / Round   当前行动者、魔力、轮次
      └─ 相机、棋子模型、手牌、动作记录    本场使用，退出时清理
```

这张图表示持有和调用关系。Unity 场景层级里看不到 `run` 和 `battle` 这样的普通 C# 对象。

**读代码容易认错的两个名字**

- [地图里的 `battle`](Assets/_HGW/Scripts/UI/IslandExploration.cs#L547) 是局部变量，指向 `TacticalBattleDemo` 组件。它负责启动、显示和结束战斗。
- [战斗组件里的 `battle`](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L29) 是字段，类型是 `TacticalBattleState`。它负责判断能不能行动、该扣多少血、是否获胜。

## 2. 再看目录，找对修改入口

主要代码在 [Assets/_HGW/Scripts](Assets/_HGW/Scripts)。下面按阅读优先级排列，省略了部分辅助文件。

```text
Assets/_HGW/
├─ Scenes/                         Bootstrap、GameBoard、MainMenu
├─ Scripts/
│  ├─ Core/                        启动脚本和早期通用规则
│  │  └─ BootstrapLoader.cs         当前启动入口
│  ├─ UI/                          Unity 交互、流程控制、场景表现
│  │  ├─ IslandExploration*.cs      地图、交互、整备、召唤、引导和强化界面
│  │  ├─ ExplorationGrid.cs         六角格数据、拾取、地图 BFS 寻路
│  │  ├─ TacticalBattleDemo*.cs     战斗交互、3D 棋盘、手牌、动画和特效
│  │  └─ OrbitView.cs、SkillFace.cs 等  镜头和可复用界面组件
│  ├─ Challenge/                   跨战探索进度，保留早期挑战逻辑
│  │  ├─ ChallengeRunState.cs       本次探索状态和地图事件类型
│  │  ├─ ExpeditionKit.cs           管理装备、卡组，把配置应用给新战局
│  │  └─ HexProgression.cs          强化选择、等级上限和专属牌
│  ├─ Tactical/                    关卡、战斗工厂和战棋规则
│  │  ├─ IslandCampaign.cs          内置遭遇、敌人阵型和数值
│  │  ├─ IslandLevelBook.cs         自定义关卡的读取、校验和回退
│  │  ├─ SaberBattleFactory.cs      创建普通战、莫德雷德试炼和最终战
│  │  ├─ TacticalBattleState.cs     战局、棋子、坐标、行动校验和胜负
│  │  ├─ Initiative.cs              速度、行动顺序、预览和行动交接
│  │  ├─ ChessRules.cs              走法、阻挡和敌方寻路
│  │  ├─ BridgeGuard.cs             首战守卫、攻击校验和敌方意图结构
│  │  ├─ BattleSkillDefinition.cs    技能定义、技能栈和卡组预算
│  │  ├─ FormationCards.cs          主角和龙牙棋子技能、自动攻击
│  │  └─ CouncilCards / CouncilCombat  议员技能定义与锤炮变形结算
│  ├─ Editor/                      关卡编辑器、初始化和美术导入工具
│  ├─ Tests/EditMode/              规则、关卡、资源和部分表现测试
│  └─ Cards / Events / Story / Turns  主要服务于早期剧情与日回合原型
├─ Art/Locations/GrailMap/          地图美术和 ExplorationGrid.json
└─ Resources/                      运行时加载的模型、贴图、着色器等
```

**三个常见误区**

1. 查当前战斗技能，先找 `Tactical/BattleSkillDefinition.cs`，查实际战斗规则，先找 `Tactical`。`Combat`、`Save`、`Summoning`、`Trials` 目前没有 C# 脚本。
2. [GameBoardDemo](Assets/_HGW/Scripts/UI/GameBoardDemo.cs) 对应早期剧情原型，[SaberChallengeDemo](Assets/_HGW/Scripts/UI/SaberChallengeDemo.cs) 对应六日挑战。当前群岛复用了挑战状态和部分规则，`ChallengeRunState` 里仍有天数、规划等字段。读到这些字段时先查当前入口有没有用它们。
3. [地图网格](Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json) 描述哪些格子相连。[关卡表](Assets/_HGW/Scripts/Tactical/IslandLevelBook.cs#L125) 描述哪一格触发哪场战斗。当前工作区没有 `Resources/IslandLevels.json`，因此使用 [IslandCampaign.Battles](Assets/_HGW/Scripts/Tactical/IslandCampaign.cs#L96) 的内置遭遇。

## 3. 为什么要这样构建

| 要解决的问题 | 当前做法 | 好处和代价 |
| --- | --- | --- |
| 打完一场，哪些数据要留下？ | [地图控制器](Assets/_HGW/Scripts/UI/IslandExploration.cs#L37) 持有长期的 run，每战创建新的 battle | 装备和强化可以沿用，冷却、血量等随战局重新初始化。自动存档会记录地图格和已完成的事件 ID。 |
| 同一关换不同英灵，如何避免写多套初始化？ | [工厂](Assets/_HGW/Scripts/Tactical/SaberBattleFactory.cs#L7) 决定战斗类型、初始阵容，[Kit.Apply](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs#L80) 再应用玩家配置 | 关卡设置和玩家搭配可分别变化。调试最终速度和护盾要看 Apply 之后。 |
| 动画还没播完，逻辑已经触发下一次攻击怎么办？ | 战局同步结算，每个动作发 `ActionResolved`，界面立即记录变化，再分段播放 | 可以保存中间状态，避免只看到最后一次扣血。记录时需要比较场上棋子的变化。 |
| 返回地图时怎样保留原进度？ | 同场景切换，隐藏地图，临时创建战斗相机、棋盘和 HUD，结束后恢复 | 不必重建地图和交互对象。要主动处理输入互斥、退订事件和销毁临时对象。 |
| 为什么要有编辑器和 EditMode 测试？ | [关卡编辑器](Assets/_HGW/Scripts/Editor/IslandLevelWindow.cs#L104) 用同一个工厂和规则生成预览，[规则测试](Assets/_HGW/Scripts/Tests/EditMode/InitiativeTests.cs#L25) 直接构造战局 | 改阵型或速度时可以快速验证。场景绑定、点击和动画时序仍需实际运行检查。 |

### 为什么技能又分三个类？

以剑士的“魔力放出”为例。假设策划改伤害，玩家改携带数量，战斗中又消耗了一次，这三件事应该改不同的数据。

| 问题 | 对象 | 例子 |
| --- | --- | --- |
| 这张牌本身是什么？ | [BattleSkillDefinition](Assets/_HGW/Scripts/Tactical/BattleSkillDefinition.cs#L14) | 伤害 42，消耗 18 魔力，射程 2 |
| 本次探索准备带几张？ | [SkillLoadoutState](Assets/_HGW/Scripts/Tactical/BattleSkillDefinition.cs#L92) | 配置张数、检查预算和核心牌要求 |
| 这场战斗还能用几次？ | [BattleSkillStack](Assets/_HGW/Scripts/Tactical/BattleSkillDefinition.cs#L64) | 每次使用后剩余次数减少，冷却变成 2 |

继续点进 [TryUseSkill](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L492)，会发现命中给剑士加 16 护盾的逻辑写在结算分支里。这个例子也说明，当前技能只有部分属性由定义对象描述，特殊效果仍有专门代码。

## 4. 追一场战斗，看模块怎么合作

| 步骤 | 跳转到源码 | 这一层解决什么问题 |
| --- | --- | --- |
| ① 地图初始化 | [Start](Assets/_HGW/Scripts/UI/IslandExploration.cs#L60) | 读地图网格，载入关卡，把祭坛、双剑、王冠注册成事件。 |
| ② 靠近双剑按 E | [Interact](Assets/_HGW/Scripts/UI/IslandExploration.cs#L463) → [EnterBattle](Assets/_HGW/Scripts/UI/IslandExploration.cs#L493) | 检查能否交互，传入本次探索、当前遭遇和结束回调。 |
| ③ 构建本场 | [Initialize](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L51) → [CreateBattle](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L253) → [Apply](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs#L80) | 构建棋盘和战局，应用装备及卡组，初始化手牌。 |
| ④ 玩家出牌 | [OnTileClicked](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L344) → [TryUseSkill](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L492) | 界面知道玩家点了哪格，战局判断是否合法，再更新资源与血量。 |
| ⑤ 播放结果 | [Report](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L217) → [RecordAction](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Motion.cs#L59) → [Playback](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Motion.cs#L129) | 收集每次动作产生的变化，按顺序播。交接行动时，协程还会逐个请求敌方结算。 |
| ⑥ 回到地图 | [界面 Finish](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L498) → [地图回调](Assets/_HGW/Scripts/UI/IslandExploration.cs#L569) → [RefreshObjective](Assets/_HGW/Scripts/UI/IslandExploration.Objective.cs#L58) | 普通胜利移除遭遇、发放龙牙，再按剩余敌群重算通路。撤退或失败保留遭遇、恢复本场消耗的龙牙。 |

**为什么既有事件又有回调？** 战斗过程会发生很多次移动、攻击、施法，适合用事件持续通知。地图只需要在这场战斗结束时拿到一次结果，所以传入一个完成回调。事件传的是动作，回调传的是战果。

## 5. 文件拆开了，代码真的独立了吗？

### partial 解决文件组织

`partial` 让一个类分散在多个文件。编译后仍然是一个类，所有部分都能访问同一份私有字段。

| 类型 | 文件分工 |
| --- | --- |
| `IslandExploration`，6 个文件 | 主文件管地图与交互，`.Menu` 管菜单，`.Summon` 管召唤，`.Objective` 管目标，`.Hex` 管强化选择，`.Hud` 管地图快捷栏。 |
| `TacticalBattleDemo`，9 个文件 | 主文件管初始化与输入，`.Hand` 手牌，`.Chess` 棋子和格子，`.Motion` 动作，`.Effects` 特效，`.Initiative` 行动条，`.Hud` 操作区，`.Lessons` 教学，`.Bridge` 首战界面。 |
| `TacticalBattleState`，6 个文件 | 主文件加 `Initiative`、`ChessRules`、`BridgeGuard`、`FormationCards`、`CouncilCombat`。后五个文件也参与定义同一个战局类。 |

例如 [Initiative.cs](Assets/_HGW/Scripts/Tactical/Initiative.cs#L23) 计算谁先动，[TacticalBattleDemo.Initiative.cs](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Initiative.cs#L109) 负责把结果画出来。想改速度规则找前者，想改行动条位置找后者。

### asmdef 决定哪些代码一起编译

- [HGW.Runtime](Assets/_HGW/Scripts/HGW.Runtime.asmdef) 包含地图、挑战、战斗和 UI 等运行时代码。它们按文件夹分工，共用同一个程序集。
- [HGW.Editor](Assets/_HGW/Scripts/Editor/HGW.Editor.asmdef) 引用运行时和 MCP 编辑器程序集，用于关卡编辑等工具。
- [HGW.ArtImport](Assets/_HGW/Scripts/Editor/ArtImport/HGW.ArtImport.asmdef) 单独编译美术导入相关工具。
- [HGW.EditModeTests](Assets/_HGW/Scripts/Tests/EditMode/HGW.EditModeTests.asmdef) 引用运行时，供编辑器测试使用。后三个程序集都限制在 Editor 平台。

### 当前边界与可以改进的地方

这套结构适合描述成 **按玩法组织代码，按生命周期拆状态，核心战斗规则与 Unity 表现部分分离**。三个具体例子能说明“部分”的含义。

1. [TrySummonDragon](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L261) 会直接扣 `run.DragonTeeth`，因此单场规则和跨战状态仍有联系。
2. [IslandLevelBook](Assets/_HGW/Scripts/Tactical/IslandLevelBook.cs#L86) 需要 [ExplorationGrid](Assets/_HGW/Scripts/UI/ExplorationGrid.cs#L8) 校验地图连通性，而网格类位于 UI 目录。若要单独编译规则层，可以先把网格的图数据和寻路独立出来。
3. [SettleVictory](Assets/_HGW/Scripts/UI/IslandExploration.cs#L596) 在移除事件后发奖并保存。首战弹窗和返回地图都会走这条路径，事件已移除时会提前返回。

## 6. 面试时如何用 30 秒讲完

> 我把项目按地图探索、跨战成长、单场战斗和 Unity 表现来理解。地图控制器持有一次探索的数据，每场遇敌时，工厂根据关卡创建新战局，再把装备和卡组带进去。这样装备能保留，上一战的技能冷却会自然清空。战斗中，规则对象负责校验和结算，界面通过动作事件记录并播放过程。结束时用一次回调把战果交还地图。关卡编辑器和测试也复用了这套战斗规则。

**第一遍阅读只看四处**　[谁创建 run](Assets/_HGW/Scripts/UI/IslandExploration.cs#L37) → [谁创建 battle](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L253) → [两者在哪里汇合](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs#L80) → [谁接收战果](Assets/_HGW/Scripts/UI/IslandExploration.cs#L569)。合上代码后，试着回答开头的装备和冷却问题。
