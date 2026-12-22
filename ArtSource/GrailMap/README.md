# 终焉圣杯战争 · 群岛沙盘

## 当前可玩地图

用 Blender 5.3.1 打开 [Sanctuary.blend](Sanctuary/Sanctuary.blend) 查看新版教堂、中心塔、祭坛、地形、林地、石拱桥和地图棋子。[教堂庭院渲染](Sanctuary/AbbeyCourt.png) 展示模型造型。云雾、格子纹理、交互物实例和光影由 Unity 的 GameBoard 场景负责。

在本目录执行 `D:/blender/blender.exe -b --factory-startup --python-exit-code 1 -P sanctuary.py -- proof`，会读取原始布局 `GrailMap.blend` 和 Unity 的 `ExplorationGrid.json`，重新生成 `Sanctuary` 目录内的源场景、预览和 8 个 FBX。手工修改过的场景请先另存。脚本不会改动 Unity 文件。

将 `GrailMap_Static.fbx` 和 `CoastBridges.fbx` 放入 `Assets/_HGW/Art/Locations/GrailMap`。其余六份 FBX 放入 `Assets/_HGW/Resources/IslandPieces`。保留原有 .meta 和节点名。场景禁用旧的 `Batch_22_Bridges`，实际八座桥由 `CoastBridges` 提供。运行时由关卡表决定交叉双剑等交互物的位置，Blender 文件中每种只展示一个实例。

## 初版地图与四视图归档

先用浏览器打开 [Index.html](Index.html) 预览事件落点、搜索对象或查看四视图。用 Blender 5.3.1 打开 [GrailMap.blend](GrailMap.blend) 可修改场景。源文件用材质颜色显示实体，按 F12 渲染可见程序化海水、光影。需要查看空物体时，在视图右上角打开叠加层。

## 选哪份文件

|用途|文件|结构|
|---|---|---|
|使用整张地图|[静态 FBX](Unity/GrailMap_Static.fbx)|16 个网格对象，岛区、植物、桥梁分批，水面和两座建筑各自独立|
|移动每个物件或拆 Prefab|[可编辑 FBX](Unity/GrailMap_Editable.fbx)|652 个网格对象，保留逐柱、逐树、桥面、桥头与桥墩|
|查模型位置|[Instances.csv](Instances.csv) 和 [Map.json](Map.json)|世界坐标为 Blender 米制，Z 向上。CSV 最后一列对应 Views 目录，水面单列为 PNG|
|全屏构图|[2560 × 1440](Preview/MainMap.png) 与 [岛群总览](Preview/Overview.png)|正交渲染|
|显示操作面板|[1600 × 900](Preview/Planner.png)|留出主要建筑和事件区，右边部分岛屿可被 UI 覆盖|

模型依据单张参考图重建，补齐遮挡的基座、柱底和桥脚，并按玩法调整了布局。实际制作 318 根浅色柱、133 根深蓝柱、32 个种植台、129 棵树、2 座建筑、8 座桥和 1 张水面。桥梁含 8 个桥面、16 个桥头和 13 根桥墩。钟楼加了四面表盘，额外的连接桥用于串联教堂岛和西南岛。远景和边界向画幅外延伸。柱中心间距 1 m，水位 -1.23 m，柱底 -1.60 m。沙盘按微缩模型比例制作，未做建筑内景、寻路或战棋单位。

## Unity 主地图

[GameBoard](../../Assets/_HGW/Scenes/GameBoard.unity) 由 IslandExploration 驱动。[地图任务栏](IslandObjective.png) 显示本岛教学目标、战斗进度和引路按钮。白色交叉双剑代表一组敌人。Index.html 和最初的 Blender 总图仅供查看原始资产。

- 在教堂祭坛召唤英灵后，西岸开放。左键点击格子寻路，点击双剑或密卷会走到附近，按 E 交互。击败本岛全部敌群后才能进入下一岛。撤退或失败保留未完成的敌群。密卷为可选收集，第二份会在中心岛解锁莫德雷德。
- WASD、方向键或中键拖动平移，右键旋转，滚轮缩放，空格回到角色。
- 教堂岛 → 西岸 → 南岛 → 码头 → 西南外岛 → 海湾 → 东南岬角 → 东岸 → 东北外岛 → 北部群岛 → 中心方尖塔。允许折返。外围和中心只通过北桥连接。
- [grid.py](grid.py) 根据 Instances.csv 生成 451 格和通路。用 Python 重建后，在 Blender 后台运行 [coast.py](coast.py) 更新 CoastBridges.fbx。场景内禁用了旧的 Batch_22_Bridges。原始 Map.json 的桥和事件坐标仅描述初版。
- [IslandPieces.blend](IslandPieces.blend) 包含七个独立模型。用 Blender 后台执行 [pieces.py](pieces.py) 会重建源文件及 Resources/IslandPieces 下的 FBX。手动修改后请先备份。
- 编辑器测试 GrailMapTests 检查所有格子的连通性、点选、岛区顺序、模型和桥梁。Unity 主地图使用动态水面和独立石材，战棋独立加载。

## 敌方棋子教学

[关卡配置](../../Assets/_HGW/Scripts/Tactical/IslandCampaign.cs) 包含 16 个战斗点，每个编队首位为本组重点敌人。按 Tab 或点“切换敌人”可查看不同黑棋。金框指向当前观察对象，红框标出预计落点。预判依据当前站位生成，先行动的单位可能改变后续敌人的路线。参见[黑兵预判](PawnLesson.png)和[双象斜线](BishopLesson.png)。

| 岛屿 | 敌群 | 观察与应对 |
|---|---:|---|
| 西岸 | 1 | 黑车直走两格，避开落点的十字邻格 |
| 南岛 | 1 | 两枚黑兵可先走再打，防止夹击 |
| 码头 | 2 | 黑象只在同色格活动，换色躲开斜线 |
| 西南外岛 | 2 | 黑马跳日字，前排无法挡住它 |
| 海湾 | 2 | 黑后能沿八方向走和打，用棋子阻挡射线 |
| 东南岬角 | 2 | 黑王能打斜邻格，保持距离 |
| 东岸 | 2 | 黑车偶数回合全队回血，集中火力 |
| 东北外岛 | 2 | 黑象奇数回合全队加盾，尽早击倒 |
| 北部群岛 | 2 | 黑马先放剑气再移动，避开起点两步内及落点日字格 |
| 中心塔 | 决战 | 拆散近卫，王炮蓄满前分散站位 |

## 视图与地面

[Views](Views) 收录 171 套共 684 张独立模型图，包括 103 种高度和颜色组合的六棱柱、2 座建筑、30 套桥梁及零件、36 套树木、种植台和树丛。相同模型复用一组图。Reference 是按沙盘角度重新渲染的完整模型，原图被遮挡部分为推定。Front、Side、Top 使用同一比例的轴对齐正交相机。桥面真实高差会在正视图中保留。背景为 #20152F。后续如需并行重绘，可使用 [独立提示词](Prompts.md) 并分别附上对应文件。

[纯俯视地面](Views/Ground_Top.png) 与 [透明地面](Unity/Ground_Alpha.png) 均为 3072 × 3072 的无光照顶面色图，覆盖 32 × 32 m，中心位于 Blender XY (-1.5, 0.8660254)。适合作为平面替代或小地图，不要与立体地形叠放。另有 [东部岛群](Views/10_Far_East.png)、[北部礁脊](Views/11_Far_North.png)、[西南边岛](Views/12_Far_West.png) 三张独立取景的背景图，各自居中，非同坐标叠图。

## 复现和验证

下列命令在此目录运行。重新生成会覆盖同名结果，手动修改后先另存副本。build.py 从空白场景重建，使用后台命令运行。可把 blender 替换为本机的 D:/blender/blender.exe。

```powershell
blender --background --factory-startup --python-exit-code 1 --python build.py -- final
blender --background --factory-startup --python-exit-code 1 --python build.py -- sheets
blender --background --factory-startup --python-exit-code 1 --python build.py -- ground
blender --background --factory-startup --python-exit-code 1 --python validate.py
python catalog.py --check
```

两份 FBX 已在 Blender 空场景回读，均含 93,870 个三角面、17 个材质，几何顶点双向最近距离最大约 0.000004 m，挂点检查通过。catalog.py 用 Python 3 和 Pillow 验证图片并重建索引与提示词。
