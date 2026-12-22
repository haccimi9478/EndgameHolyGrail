# 终焉圣杯战争 · 旧版原型阅读清单

当前版本请先读[群岛版读码指南](CODE_READING_GUIDE.md)。

> 本文保留三日剧情和六日挑战的历史实现。当前群岛地图、棋盘战斗和测试入口见 [README](README.md)。下文的启动步骤与测试计数仅适用于旧版本。

> 工程：`D:\Unity Projects\EndgameHolyGrail`  
> Unity：`6000.4.6f1`  
> 当前版本：2.5D 沙盒地图 + Saber 六日挑战重构  
> 最近验证：`17/17` EditMode 测试通过

## 新版 Saber 挑战实现状态

Unity 入口已切换到 `SaberChallengeDemo`，旧的三日剧情演示 `GameBoardDemo` 保留但已禁用。

当前已经实现：

- Boss 职介公开、三件圣遗物轮廓三选一、三个召唤地点选择。
- 主角与英灵各自的 5 段行动序列。
- 同序号、同事件自动组成联合行动。
- 每天生成 10 个事件：5 战斗、3 情报、1 教会、1 特殊。
- 100 点魔力上限、战斗扣除、非战斗恢复、重伤与治疗状态。
- 莫德雷德两条线索、50% 掉落与第三次情报保底。
- 8×8 战术战棋状态、独立移动和攻击、主角保护。
- 类似《明日方舟》的高角度 2.5D 战斗相机、3D 棋盘与 HUD。

当前新版核心文件：

| 文件 | 职责 |
|---|---|
| `Assets/_HGW/Scripts/UI/SaberChallengeDemo.cs` | 六日挑战 UI、2.5D 地图、事件选择和行动序列 |
| `Assets/_HGW/Scripts/Challenge/ChallengeRunState.cs` | 挑战状态、行动计划、魔力、重伤和线索 |
| `Assets/_HGW/Scripts/Challenge/ChallengeContentFactory.cs` | 每日事件生成与地图位置 |
| `Assets/_HGW/Scripts/Tactical/TacticalBattleState.cs` | 8×8 战棋状态与基础战斗规则 |
| `Assets/_HGW/Scripts/UI/TacticalBattleDemo.cs` | 2.5D 战斗镜头、3D 棋盘、点选移动与攻击 |
| `Assets/_HGW/Scripts/UI/TacticalTileMarker.cs` | 战斗地面格的坐标与点击识别 |
| `Assets/_HGW/Scripts/Tests/EditMode/ChallengeAndTacticalTests.cs` | 新版规则测试 |

下一阶段需要把普通战斗事件正式接入可视化的 8×8 战棋界面，再实现亚瑟王王座场景与光炮、掩体规则。

## 先看结论

当前工程的目标已经明确为《苏丹的游戏》式单人叙事策略：

```text
有限资源
  + 2.5D 沙盒地图
  + 卡牌选择
  + 事件卡槽
  + 可追溯后果
  + 日回合推进
  + 多结局
  = 七日叙事 Roguelike 的最小可玩骨架
```

当前版本完成了三日垂直切片：

```text
地图出现礼拜堂事件
  → 点击圣堂区节点
  → 选择承担屏障突破的卡牌
  → 进入下一日
  → 钟楼事件出现
  → 点击钟楼区节点
  → 选择调查真相的卡牌
  → 进入下一日
  → 圣杯事件出现
  → 点击大圣堂节点
  → 根据旗标进入结局
```

核心执行链：

```text
CardDragView
  → GameBoardDemo.TryPlaceCard
  → ResolveEventCommand
  → EventResolutionRule.Evaluate
  → EventCommandHandler.Handle
  → 领域事件
  → GameReducer.Apply
  → GameState
  → UI 刷新
```

## 当前功能状态

| 模块 | 状态 | 当前实现 |
|---|---|---|
| 2.5D 沙盒地图 | 已完成 | 正交相机、低多边形城市、世界地标点击 |
| 卡牌拖放 | 已完成 | 多张手牌、合法/非法槽位反馈、取回 |
| 事件卡槽 | 已完成 | 类型和标签双重约束 |
| 结算预览 | 已完成 | 属性、难度、分数、资源和后果旗标 |
| 规则层 | 已完成 | 纯 C#，不依赖场景对象 |
| 日回合 | 已完成 | 行动点恢复、魔力 +2、上限 10 |
| 持续后果 | 已完成 | 剧情旗标与历史记录 |
| 多结局 | 已完成 | 四种结局判定 |
| 内容数据 | 已完成 | 4 张卡、3 个事件、1 个 Campaign |
| 自动化测试 | 已完成 | `11/11` |
| 七日流程 | 待扩展 | 当前为三日垂直切片 |
| 试炼期限 | 待开发 | 目录已预留 |
| 圣遗物/召唤 | 待开发 | 目录已预留 |
| 存档/多周目 | 待开发 | 目录已预留 |

## 推荐阅读顺序

### 1. 先运行再读代码

1. 打开 [GameBoard.unity](Assets/_HGW/Scenes/GameBoard.unity)。
2. 进入 Play Mode。
3. 点击地图上发光的橙色事件地标，打开右侧事件档案。
4. 将卡牌拖入事件卡槽，观察预览和资源变化。
5. 执行事件并进入下一日，观察新地图节点出现。
6. 抵达结局后重新开始。

当前界面截图：

- [2.5D 地图初始界面](Assets/_HGW/Art/UI/Sandbox25DScreenSpaceCamera.png)
- [点击世界事件地标后的界面](Assets/_HGW/Art/UI/Sandbox25DInteraction.png)
- [第二天新地标出现](Assets/_HGW/Art/UI/Sandbox25DDay2.png)
- [2.5D 地图结局界面](Assets/_HGW/Art/UI/Sandbox25DEnding.png)

### 2. UI 与一次玩家操作

[GameBoardDemo.cs](Assets/_HGW/Scripts/UI/GameBoardDemo.cs)

这是当前最重要的入口，负责：

- 从 `Resources/HGW/Campaign` 加载内容。
- 创建 2.5D 正交相机城市、发光世界地标和 uGUI 档案。
- 按事件配置生成 3D 地标，并控制出现、交互和完成状态。
- 使用相机 raycast 处理世界点击，Enter/Space 也可打开当天事件。
- 接收拖拽和卡槽放置。
- 展示规则预览。
- 调用结算命令。
- 推进到下一天。
- 汇总剧情旗标和历史。
- 展示结局。

重点方法：

- `Start()`：加载内容并构建界面。
- `BuildInterface()`：建立响应式地图桌面布局。
- `BuildWorldMap()`：建立正交相机、灯光、道路和城市建筑。
- `BuildMapNode()`：生成事件光柱、点光源和世界空间标签。
- `UpdateMapNodes()`：切换出现、交互中、已处理及碰撞状态。
- `OpenCurrentEvent()`：点击发光地标后打开事件档案。
- `BeginEvent()`：装载当前事件和卡槽。
- `TryPlaceCard()`：把卡牌放入合法槽位。
- `ResolveEvent()`：提交规则命令。
- `UpdatePreview()`：在执行前计算代价和结果。
- `AdvanceDay()`：推进日回合。
- `ShowEnding()`：根据旗标展示结局。

[CardDragView.cs](Assets/_HGW/Scripts/UI/CardDragView.cs)

- 手牌尺寸和卡槽尺寸分别保存。
- 拖拽时临时提升到 Canvas 顶层。
- 未成功放入时返回原手牌位置。
- 结算后锁定当前卡牌。

[EventSlotDropView.cs](Assets/_HGW/Scripts/UI/EventSlotDropView.cs)

- 接收拖放。
- 悬停时根据合法性改变颜色。
- 点击已占用槽位时取回卡牌。

[WorldEventMarker.cs](Assets/_HGW/Scripts/UI/WorldEventMarker.cs)

- 标记世界地标对应的事件索引。
- 相机 raycast 命中后由 `GameBoardDemo.Update()` 转交给事件档案。

### 3. 规则与状态变化

[EventResolutionRule.cs](Assets/_HGW/Scripts/Events/EventResolutionRule.cs)

- 检查事件日期、槽位数量、卡牌有效性和资源。
- 根据事件配置的属性计算检定值。
- 当前支持 `magic` 和 `insight`。
- 只返回 `RuleResult`，不修改状态。

[EventCommandHandler.cs](Assets/_HGW/Scripts/Events/EventCommandHandler.cs)

- 先调用规则校验。
- 汇总资源消耗。
- 根据分数选择成功或代价旗标。
- 生成资源、剧情旗标和历史三类领域事件。
- 通过 `GameReducer` 应用事件。

[GameEvents.cs](Assets/_HGW/Scripts/Core/GameEvents.cs)

- `DayStartedEvent`
- `ResourcesSpentEvent`
- `StoryFlagSetEvent`
- `HistoryAppendedEvent`

[GameReducer.cs](Assets/_HGW/Scripts/Core/GameReducer.cs)

- 唯一集中修改 `GameState` 的位置。
- 后续新增资源、关系、侵蚀、试炼状态时继续在这里扩展。

[GameState.cs](Assets/_HGW/Scripts/Core/GameState.cs)

- 日期、双方行动点、魔力、令咒、随机状态、旗标和历史。

### 4. 日回合

[AdvanceDayCommand.cs](Assets/_HGW/Scripts/Turns/AdvanceDayCommand.cs)

- `AdvanceDayCommandHandler` 负责日推进。
- 每日御主和英灵行动点恢复到 2。
- 每日魔力恢复 2 点。
- 魔力上限为 10。
- 到达最后一日后拒绝继续推进。

### 5. 数据内容与结局

[CampaignDefinition.cs](Assets/_HGW/Scripts/Story/CampaignDefinition.cs)

- 配置主线标题、最后一日、起始卡组和事件序列。
- 运行时资产位于 `Assets/_HGW/Resources/HGW/Campaign.asset`。

[DemoCampaignFactory.cs](Assets/_HGW/Scripts/Story/DemoCampaignFactory.cs)

- 定义当前三日垂直切片的内容。
- 编辑器生成器和运行时兜底共用这套内容定义。

[CampaignEndingResolver.cs](Assets/_HGW/Scripts/Story/CampaignEndingResolver.cs)

- 根据 `clock_truth` 与 `grail_sealed` 判定结局。
- 当前结局：断轮者、许愿者、共契者、无尽夜。

### 6. 卡牌与事件定义

[CardDefinition.cs](Assets/_HGW/Scripts/Cards/CardDefinition.cs)

- 卡牌类型、标签、行动点、魔力和属性修正。

[RuntimeCard.cs](Assets/_HGW/Scripts/Cards/RuntimeCard.cs)

- 一局游戏中的卡牌实例。
- `remainingCharges = -1` 表示当前原型中的无限使用。

[EventDefinition.cs](Assets/_HGW/Scripts/Events/EventDefinition.cs)

- 事件描述、日期、难度、检定属性、成功/代价旗标和卡槽条件。

### 7. 编辑器生成与测试

[InitialProjectGenerator.cs](Assets/_HGW/Scripts/Editor/InitialProjectGenerator.cs)

- 菜单：`HGW > Generate Initial Project Content`
- 更新卡牌、事件和 Campaign 资产。
- 保留已有场景。
- 修复 Build Settings。

当前测试：

- `DayCycleTests`
- `CampaignEndingTests`
- `CampaignContentTests`
- `EventResolutionTests`
- `SeededRandomSourceTests`

测试结果：

```text
Total: 11 | Passed: 11 | Failed: 0 | Skipped: 0
```

## 当前内容配置

起始卡牌：

| 卡牌 | 类型 | 优势 | 消耗 |
|---|---|---|---|
| 见习御主 | 角色 | 魔术 8、洞察 5 | 御主 AP 1、魔力 1 |
| 残页札记 | 情报 | 洞察 6 | 魔力 1 |
| 破界符 | 魔术 | 魔术 4 | 魔力 2 |
| 无主从者 | 角色 | 魔术 7、洞察 3 | 英灵 AP 1、魔力 2 |

事件序列：

| 日 | 地图地点 | 事件 | 检定 | 难度 | 成功 | 代价 |
|---|---|---|---:|---:|---|---|
| 1 | 圣堂区 | 礼拜堂结界 | 魔术 | 7 | `chapel_open` | `chapel_exposed` |
| 2 | 钟楼区 | 钟楼少女 | 洞察 | 6 | `clock_truth` | `clock_erased` |
| 3 | 大圣堂 | 圣杯守夜 | 魔术 | 8 | `grail_sealed` | `grail_taken` |

## 阅读自检清单

- [ ] 能说明为什么拖入卡牌时不会立即扣资源。
- [ ] 能说明确认执行后由哪个类更新状态。
- [ ] 能区分 `RuleResult.IsValid` 和 `RuleResult.Score`。
- [ ] 能解释负分为什么仍可能是一次合法结算。
- [ ] 能指出现有卡牌中谁适合第一日、谁适合第二日。
- [ ] 能说明日终行动点和魔力如何恢复。
- [ ] 能追到剧情旗标如何影响结局。
- [ ] 能说出新增一张普通卡需要改哪些资产。
- [ ] 能运行并解释 10 个 EditMode 测试。

## 当前实现边界

1. 当前是三日垂直切片，不是完整七日 MVP。
2. `GameBoardDemo` 仍同时承担界面构建和演示编排，内容继续增长后应拆分 Presenter 与 View。
3. Campaign 使用 `Resources.Load`，适合原型；正式内容应改为直接资产引用或 Addressables。
4. 剧情事件仍是顺序推进，尚未实现条件筛选、互斥组、冷却和事件队列。
5. 试炼期限、圣遗物三选一、英灵召唤、存档和多周目继承尚未实现。
6. 当前 uGUI 使用动态系统字体，正式版本应统一制作中文 TextMeshPro 字体图集。
7. 2.5D 城市当前由运行时低多边形几何搭景，下一阶段应替换为正式地图场景、建筑模型与光照预设。

## 下一阶段优先级

1. 把三日垂直切片扩展为七日事件链。
2. 引入 `TrialDefinition`、`DeadlineDay` 和成功/失败解决方案。
3. 加入存档与读档，保存 Campaign、GameState、事件游标和 RNG 状态。
4. 加入圣遗物三选一与三名英灵的范围随机召唤。
5. 将 `GameBoardDemo` 拆成内容装载、界面显示和应用层编排。
6. 完成至少两种可实际通关的七日结局路线。
