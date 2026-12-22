# 棋灵决 · 群岛版读码指南

第一次读，先追一个问题。**在西岸击败黑车后，哪几行代码让双剑消失、背包多一枚龙牙、下一座岛开放？**

带着这个问题走一遍首战，就能看到地图、战斗和奖励如何交接。时间有限时，先读下面四处，再按兴趣往下钻。链接指向当前版本的源码行，代码移动后可以用方法名定位。

## 第一遍 · 用 15 分钟串起一场战斗

| 顺序 | 打开这里 | 只找这一件事 |
| --- | --- | --- |
| 1 | [IslandExploration.Start](Assets/_HGW/Scripts/UI/IslandExploration.cs#L60) | 找到 `Place`。祭坛、交叉双剑和王冠怎么变成地图事件？ |
| 2 | [IslandExploration.Interact](Assets/_HGW/Scripts/UI/IslandExploration.cs#L463) | 同样按 `E`，为什么祭坛开面板，双剑进战斗？ |
| 3 | [TacticalBattleDemo.Initialize](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L51) | 找到 `CreateBattle()` 和 `run.Kit.Apply(...)`。前者创建本场战局，后者带入探索中积累的配置。 |
| 4 | [EnterBattle 里的胜负回调](Assets/_HGW/Scripts/UI/IslandExploration.cs#L569) | 从 `if (!won)` 开始读。进入 `SettleVictory` 看奖励和存档，返回后看 `RefreshObjective()` 和 `OpenPage(4)`。 |

**最容易跟丢的是第 3 步到第 4 步。** 地图调用 `Initialize` 时传入了返回地图和首战胜利两个回调。战斗先用 `completed = onCompleted` 保存它。等到 [Finish](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L498) 恢复地图并调用 [callback?.Invoke(...)](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L533)，地图会恢复探索界面。想亲眼看到这次跳转，在 `Invoke` 那行按“单步进入”。

## 先认清三个对象

脚本集中在 [Assets/_HGW/Scripts](Assets/_HGW/Scripts)。三个对象决定了大多数数据该去哪里找。

| 对象 | 管多久 | 调试时看什么 |
| --- | --- | --- |
| [IslandExploration](Assets/_HGW/Scripts/UI/IslandExploration.cs) | 当前地图 | `current` 所在格、`route` 待走路径、`encounters` 剩余事件、`page` 当前面板 |
| [ChallengeRunState](Assets/_HGW/Scripts/Challenge/ChallengeRunState.cs) 即 `run` | 本次探索，跨多场战斗 | `ServantSummoned`、`DragonTeeth`、`Kit` 装备与卡组、`Kit.Hex` 强化进度 |
| [TacticalBattleState](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L212) 即 `battle` | 一场战斗 | `Allies`、`Enemies`、`ActiveUnit`、`Skills`、`Mana`、`IsFinished` |

读到 `partial class`，把同名类的多个文件当成同一个类。比如 `IslandExploration.Menu.cs` 可以直接读主文件的 `run`。更容易漏掉的是 [Initiative.cs](Assets/_HGW/Scripts/Tactical/Initiative.cs#L23) 和 [BridgeGuard.cs](Assets/_HGW/Scripts/Tactical/BridgeGuard.cs)，它们都在补充 `TacticalBattleState`。在 IDE 里用“转到定义”跟调用，用“查找所有引用”反查谁改了一个字段。

## 第二遍 · 在 Unity 里边玩边下断点

用 Unity `6000.4.6f1` 打开项目，双击 [GameBoard.unity](Assets/_HGW/Scenes/GameBoard.unity#L771)。在 Rider 或 Visual Studio 中选择“附加到 Unity 编辑器”，选中本项目，打好断点后再按 Play。断点停在某一行时，该行通常还没执行，单步跳过后再看变量变化。

想看完整启动流程，可以从 [Bootstrap.unity](Assets/_HGW/Scenes/Bootstrap.unity#L151) 开始。[BootstrapLoader.Start](Assets/_HGW/Scripts/Core/BootstrapLoader.cs#L10) 读取 `nextScene` 并加载 [MainMenu](Assets/_HGW/Scenes/MainMenu.unity)。[DemoMenu.Show](Assets/_HGW/Scripts/UI/DemoMenu.cs#L148) 创建标题按钮，点击「开始远征」后 [Travel](Assets/_HGW/Scripts/UI/DemoMenu.cs#L325) 异步加载 `GameBoard`。地图场景挂载了 `IslandExploration` 和暂停菜单。旧版的 `GameBoardDemo` 和 `SaberChallengeDemo` 留到查历史实现时再读。

### 1. 教堂 · 按 G 后为什么可能原地就能按 E？

1. [Start](Assets/_HGW/Scripts/UI/IslandExploration.cs#L60) 读取 [ExplorationGrid.json](Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json)，让 `current = grid.spawn`，再用 `Place` 注册祭坛。看一下 `current` 和 `altarIndex`，它们都是地图格索引。
2. [MenuInput](Assets/_HGW/Scripts/UI/IslandExploration.Menu.cs#L119) 收到 `G` 后调用 [GuideToObjective](Assets/_HGW/Scripts/UI/IslandExploration.Objective.cs#L103)。尚未召唤时，目标就是祭坛。
3. [MoveTo](Assets/_HGW/Scripts/UI/IslandExploration.cs#L326) 调用 [Route](Assets/_HGW/Scripts/UI/ExplorationGrid.cs#L65) 寻路。若站在事件旁边已够近，代码会删掉通往事件格的最后一步。起点就在旁边时，`route.Count` 可以是 0。
4. [Update 的 E 键分支](Assets/_HGW/Scripts/UI/IslandExploration.cs#L310) 只在走完后检查交互。[Nearby 和 InReach](Assets/_HGW/Scripts/UI/IslandExploration.cs#L314) 依次检查鼠标指向、上次选中的目标和其他事件。目标须已开放，且在同格，或在相邻格且两格顶面中心距离小于 `1.6`。
5. 祭坛调用 [OpenPage(2)](Assets/_HGW/Scripts/UI/IslandExploration.Menu.cs#L139)。未召唤时它会转到第 3 页。[Summon](Assets/_HGW/Scripts/UI/IslandExploration.Summon.cs#L28) 记录选了哪名英灵，将 `run.ServantSummoned` 改为 `true`，刷新目标，再打开第 2 页。

**观察点**　把断点放在 `Summon` 里的 `RefreshObjective()`，执行前后对比 `region` 和 `frontier`。玩家仍在教堂，`region` 保持 0，允许抵达的最远区域 `frontier` 已从 0 变成 1。

地图页码可以直接对照 [OpenPage](Assets/_HGW/Scripts/UI/IslandExploration.Menu.cs#L139) 查找。0 是探索，1 是背包（B），2 是英灵整备（C），3 是召唤，4 是海克斯（H）。`pendingHex != 0` 时要先选完奖励，普通菜单快捷键会被拦截。

### 2. 西岸 · 黑车从哪里来？

关闭整备面板，按 `G` 前往西岸，停稳后按 `E`。在 [EnterBattle](Assets/_HGW/Scripts/UI/IslandExploration.cs#L493) 检查 `item.Id` 和 `item.Encounter`。普通战斗会在运行时取得或添加 `TacticalBattleDemo`，再隐藏地图并创建棋盘。沿这条路径跟就能看到战斗如何开始，无需寻找另一个战斗场景。

| 要找的数据 | 读这里 | 当前内置首战 |
| --- | --- | --- |
| 关卡来源 | [IslandLevelBook.Load](Assets/_HGW/Scripts/Tactical/IslandLevelBook.cs#L125) | 优先加载 `Resources/IslandLevels.json`。缺失或校验失败时使用内置关卡。 |
| 地图位置和棋盘阵型 | [IslandCampaign 的 Combat_1](Assets/_HGW/Scripts/Tactical/IslandCampaign.cs#L97) | 西岸 `stage = 1`，地图格 `134`，黑车的棋盘坐标为 `(6, 4)`。这两套坐标用途不同。 |
| 双方初始属性 | [CreateStandardBattle](Assets/_HGW/Scripts/Tactical/SaberBattleFactory.cs#L25) → [Encounter.Deploy](Assets/_HGW/Scripts/Tactical/IslandCampaign.cs#L55) | 工厂先放主角和英灵，再由关卡放敌人。第 1 岛把守卫设为 `bridge_guard`，生命 160，攻击 24。 |
| 玩家配置 | [ExpeditionKit.Apply](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs#L80) | 应用剑士或议员卡组、海克斯、阵型、英灵速度与护盾。调试最终属性时请停在这次调用之后。 |

若只想看某一关，可以用 Unity 菜单 **HGW → 群岛关卡编辑器 → 试战**。入口在 [IslandLevelWindow.cs](Assets/_HGW/Scripts/Editor/IslandLevelWindow.cs)。[试战分支](Assets/_HGW/Scripts/UI/IslandExploration.cs#L96) 会准备测试配置，结束后直接退出播放模式。要追踪地图奖励回调，请从教堂正常进入战斗。

### 3. 完成部署 · 谁先行动？

先猜一次结果。保留默认站位，不穿装备，不带强化，不召唤龙牙单位。黑车速度 120、英灵 110、主角 80，**第一个行动的是黑车**。

- [EndTurn](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L439) 处理同一个按钮的两种用途。部署时调用 [CompleteDeployment](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L309)，开战后调用 `EndPlayerTurn`。查看其他棋子时点击它，可能只是把焦点切回当前行动者。
- [NextSlot](Assets/_HGW/Scripts/Tactical/Initiative.cs#L62) 比较每个存活单位的 `(TurnsTaken + 1) / Speed`，值最小者先动。实际代码用交叉相乘比较，抵达时间相同时速度高者优先，速度也相同时保留入队顺序。
- [StartNextAction](Assets/_HGW/Scripts/Tactical/Initiative.cs#L92) 设定行动者。棋子再次轮到自己时，刷新它的行动状态，并推进归它所有的技能冷却。行动条显示可以对照 [TacticalBattleDemo.Initiative.cs](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Initiative.cs)。
- [Playback](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Motion.cs#L129) 在敌方行动期间逐个调用 [ResolveEnemyTurn](Assets/_HGW/Scripts/Tactical/Initiative.cs#L138)。首战走 [PerformGuardTurn](Assets/_HGW/Scripts/Tactical/BridgeGuard.cs#L37)，把预判保存在 `LastGuardTurn`。看 `Destination`、`Target`、`Strikes` 就知道它要走到哪里、能否打中谁。

**动手验证**　看 [ExpeditionKit.ServantSpeed](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs#L16)。如果装备索引为 0，英灵会加 15 速度。重新开战时，检查 `ActiveUnit.Id` 是否由 `bridge_guard` 变成了 `servant`。

### 4. 点一张技能牌 · 从按钮跟到扣血

等轮到我方，点击当前行动棋子，选一张需要指定目标的攻击牌，再点目标格。按这个顺序设断点，每次只启用一两处。

| 断点 | 在调试器里看什么 |
| --- | --- |
| [RefreshSkillBar](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Hand.cs#L104) | `selectedUnit` 是正在查看的棋子，`battle.ActiveUnit` 是当前行动者。查看别人的手牌时，两者可以不同。 |
| [SelectSkill](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L270) | `slots[0]` 存的是第一张可见牌在 `battle.Skills` 中的索引。点第一张牌传入的 `index` 可能大于 0。 |
| [SkillReady](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L378) | 看 `message`、`UsesRemaining`、`CooldownRemaining` 和 `Mana`。牌点不亮时先看哪条检查提前返回。 |
| [OnTileClicked](Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs#L344) | `selectedSkillIndex >= 0` 时优先尝试施法。没有选牌时，再区分查看、部署、普攻和移动。 |
| [CanUseSkill](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L439) → [TryUseSkill](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L492) | 前者验证目标，后者再次校验并执行。单步观察目标生命、护盾、魔力与剩余次数。 |
| [RecordAction](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Motion.cs#L59) → [Present](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Motion.cs#L83) | `Snapshot` 留下动作前的状态，规则通过 `ActionResolved` 报告结果，界面记录变化，再播放位移、受击和特效。 |

如果数值正确但动画缺失，从 [InitializeHands 订阅事件的位置](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Hand.cs#L28) 往下查。如果目标生命就没变，先查规则层的判定和护盾。龙牙兵的自动普攻还要看 [CheckPawnReactions](Assets/_HGW/Scripts/Tactical/FormationCards.cs#L148)，它可以在其他棋子移动后触发。

### 5. 返回地图 · 解开开头的问题

首战有一页专门的 [ShowDebrief](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Bridge.cs#L118)。胜利弹窗出现时就调用 [SettleVictory](Assets/_HGW/Scripts/UI/IslandExploration.cs#L596) 发奖并写入存档。点“返回地图”后经过 `Finish` 到达[地图回调](Assets/_HGW/Scripts/UI/IslandExploration.cs#L569)。在这里分三次单步观察。

1. **双剑消失**　`Remove(index)` 销毁模型并从 `encounters` 删除事件。普通胜利给一枚龙牙，[Award](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs#L51) 首次还会给龙鳞护符。失败分支会恢复开战前的龙牙数并保留敌人。
2. **通路开放**　[Remaining](Assets/_HGW/Scripts/UI/IslandExploration.Objective.cs#L18) 统计该区域仍在地图上的敌对事件。[RefreshObjective](Assets/_HGW/Scripts/UI/IslandExploration.Objective.cs#L58) 从西岸往后找第一个尚未清空的区域，更新 `frontier`。西岸只有这一组敌人，所以胜利后 `frontier` 变为 2，玩家仍在西岸。
3. **海克斯出现**　清空第 1、3、5、7、9 岛时，[CanClaim](Assets/_HGW/Scripts/Challenge/HexProgression.cs#L23) 检查是否领过。选定强化后，[ChoosePath](Assets/_HGW/Scripts/UI/IslandExploration.Hex.cs#L70) 调用 [ClaimHex](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs#L31)，清除 `pendingHex`。下场战斗再由 `Apply` 读取新配置。

### 6. 退出重开 · 继续游戏怎么恢复进度？

跟着 [DrawTitle](Assets/_HGW/Scripts/UI/DemoMenu.cs#L222) → [LoadExpedition](Assets/_HGW/Scripts/UI/IslandExploration.Save.cs#L31) → [TryRestore](Assets/_HGW/Scripts/Challenge/ExpeditionSave.cs) 读。地图生成时跳过 `completed` 中的事件 ID，再用剩余敌群推导开放区域。保存时查看 `Checkpoint` 和 `WriteCheckpoint`。开战后消耗的龙牙在胜利结算时才写入。可在 [ExpeditionSaveTests](Assets/_HGW/Scripts/Tests/EditMode/ExpeditionSaveTests.cs) 里看坏档恢复和卡组还原。

## 按改动目标查文件

| 想改什么 | 从哪里开始 |
| --- | --- |
| 地图目标、背包入口、召唤面板 | [Objective](Assets/_HGW/Scripts/UI/IslandExploration.Objective.cs) · [Hud](Assets/_HGW/Scripts/UI/IslandExploration.Hud.cs) · [Menu](Assets/_HGW/Scripts/UI/IslandExploration.Menu.cs) · [Summon](Assets/_HGW/Scripts/UI/IslandExploration.Summon.cs) |
| 岛上敌人、教学文案、棋盘障碍 | [关卡编辑器](Assets/_HGW/Scripts/Editor/IslandLevelWindow.cs) · [关卡校验与加载](Assets/_HGW/Scripts/Tactical/IslandLevelBook.cs) · [内置关卡](Assets/_HGW/Scripts/Tactical/IslandCampaign.cs) |
| 走法、阻挡、射程、敌方选路 | [ChessRules](Assets/_HGW/Scripts/Tactical/ChessRules.cs) · [战局的移动与攻击入口](Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs#L571) |
| 主角和龙牙棋子技能、剑士卡组 | [FormationCards](Assets/_HGW/Scripts/Tactical/FormationCards.cs) · [BattleSkillDefinition](Assets/_HGW/Scripts/Tactical/BattleSkillDefinition.cs) · [ExpeditionKit](Assets/_HGW/Scripts/Challenge/ExpeditionKit.cs) |
| 议员锤炮变形 | [CouncilCards](Assets/_HGW/Scripts/Tactical/CouncilCards.cs) 定义卡牌，[CouncilCombat](Assets/_HGW/Scripts/Tactical/CouncilCombat.cs) 处理结算 |
| 卡面、边框、悬停、手牌切换 | [SkillFace](Assets/_HGW/Scripts/UI/SkillFace.cs) · [CardSurface](Assets/_HGW/Scripts/UI/CardSurface.cs) · [CardSheen](Assets/_HGW/Scripts/UI/CardSheen.cs) · [Hand](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Hand.cs) |
| 战斗棋子、动作、特效、新手提示 | [Chess](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Chess.cs) · [Motion](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Motion.cs) · [Effects](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Effects.cs) · [Lessons](Assets/_HGW/Scripts/UI/TacticalBattleDemo.Lessons.cs) |
| 教堂、祭坛与双剑模型 | [地图美术说明](ArtSource/GrailMap/README.md) · [Blender 建模脚本](ArtSource/GrailMap/sanctuary.py) · [地图静态资源](Assets/_HGW/Art/Locations/GrailMap) · [交互物模型](Assets/_HGW/Resources/IslandPieces) · [地图放置逻辑](Assets/_HGW/Scripts/UI/IslandExploration.cs#L149) |

## 不跑完整地图也能读懂规则

打开 Unity 的 **Window → General → Test Runner → EditMode**，按下表的方法名搜索并单独运行。读测试时先看最后的断言，猜出规则，再回头看它怎样摆棋和执行动作。

| 测试 | 可以验证什么 |
| --- | --- |
| [GuardAdvancesThenHitsThePredictedUnit](Assets/_HGW/Scripts/Tests/EditMode/BridgeGuardTests.cs#L51) | 黑车第一次只前进，下一次攻击命中预判目标。攻击 24，护盾 10，英灵生命从 160 降到 146。 |
| [EquipmentChangesTheOpenerOnlyForTheSummonedServant](Assets/_HGW/Scripts/Tests/EditMode/InitiativeTests.cs#L56) | 英灵装备怎样改变先手。 |
| [OnlyCurrentPieceMayMoveAttackOrCastAndDeadPiecesLeaveTheOrder](Assets/_HGW/Scripts/Tests/EditMode/InitiativeTests.cs#L75) | 谁可以移动、普攻或出牌，死亡棋子何时离开行动队列。 |
| [OneClaimPerMilestoneAndMaxRankDoesNotConsumeReward](Assets/_HGW/Scripts/Tests/EditMode/HexProgressionTests.cs#L24) | 同一岛能否重复领奖，选择已满级的流派会不会消耗机会。 |

**推荐的第一个练习**　打开首行测试，在 `b.ResolveEnemyTurn()` 前停下，先写下你预测的落点和伤害，再单步看结果。规则测试能帮你检查数值与行动顺序。要看交互提示、动画时序和返回地图后的奖励，仍要回到 GameBoard 实玩。
