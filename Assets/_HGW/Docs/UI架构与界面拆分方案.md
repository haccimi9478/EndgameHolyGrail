# 终焉圣杯战争 UI 架构

## 界面层级

```text
Bootstrap
└── UIFlowRoot
    ├── StartScreen
    ├── SandboxScreen
    │   ├── SandboxSceneLayer
    │   ├── ResourceHUD
    │   ├── DayTimeline
    │   └── EventInteractionMarkers
    ├── EventDetailScreen
    ├── TacticalBattleScreen
    ├── ChurchShopScreen
    ├── SkillLoadoutScreen
    └── ResultScreen
```

## 核心原则

- 3D 沙盘只负责场景、镜头、事件标记和空间点击。
- 每个界面拥有独立的 Canvas Prefab，背景使用 `HGWPlaceholderBackground`，以后替换为 Blender 渲染场景或导入材质。
- 游戏状态由 `ChallengeRunState` 和 `TacticalBattleState` 持有，界面只读取状态并发出用户操作。
- 界面之间通过 `UIFlowController` 切换，避免在地图脚本中直接创建商店、战斗和结算界面。
- 事件按钮先打开事件详情，再由玩家确认进入战斗、商店或情报处理。

## 玩家流程

```text
开始界面
→ 选择圣遗物与召唤地点
→ 进入 3D 沙盘
→ 点击事件标记
→ 事件详情界面
→ 战斗 / 商店 / 情报 / 特殊事件
→ 返回沙盘
→ 结束当天
→ 第六日进入王座战
→ 结算界面
```

## 事件按钮状态

每个事件标记需要支持可用、已安排、执行中、已完成和不可用五种状态。状态必须同时通过颜色、图标和文字表达。事件详情需要显示收益、代价、行动角色和可能解锁的后续内容。

## 背景替换约定

占位背景组件挂在每个独立界面的根节点上。美术完成 Blender 场景后，可以替换 Sprite、RenderTexture 或材质，界面控件和交互脚本保持不变。

## 拆分顺序

1. 开始界面
2. 沙盘 HUD 与事件标记
3. 事件详情
4. 商店界面
5. 战斗 HUD 与技能配置
6. 结算界面
7. UIFlowController 和返回逻辑
