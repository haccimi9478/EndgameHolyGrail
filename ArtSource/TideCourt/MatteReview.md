# 白瓷棋庭 · 实机复核

战斗采用项目现有的 Built-in 管线、uGUI 和可旋转镜头。对照原有黑白瓷棋、主地图和 HGWPalette，保留浅蓝灰的石砌岸线与暖白棋盘。棋格中心保持干净，装饰集中在边框、角塔和桥柱。没有更改项目管线、安装包或调整地图进度。

## 画面

[小兵战斗](MatteBattle.png) · [引导显示](MatteHelp.png) · [宽屏斜视与选牌](MatteOrbit.png) · [Blender MCP 侧视渲染](MatteCoastMCP.png)

## 主观评估

下列分数限于战斗界面和棋盘，基准为有彩色笔触的中间稿。

| 项目 | 中间稿 | 定稿 | 复核依据 |
|---|---|---|---|
| 配色 | 2/5 | 4/5 | 去掉格面多色叠画，保留两档明度和边框少量青灰嵌线。 |
| 风格统一 | 3/5 | 4/5 | 角塔沿用白车轮廓，六棱岸线和大石桥呼应主地图。 |
| 光影层次 | 3/5 | 4/5 | 加深倒角、石柱侧面和落子阴影，修正合批导致的阴影错位。 |
| 轮廓 | 3/5 | 4/5 | 从正面和斜上方能区分黑兵、黑车、白王和王后。相邻棋子的血条会侧移。 |
| 界面 | 3/5 | 4/5 | 中央保留棋盘与手牌，状态和行动在两下角。 |
| 反馈 | 3/5 | 4/5 | 选牌后能区分白光目标、青色移动点、红色威胁角标。 |

## 功能检查

- Unity 6.4 中的完整 EditMode 测试在调整最终配色前通过 77 项。定稿后在运行中的编辑器直接重跑了两个表现层测试，检查 64 格网格、UV、材质资源和提示淡出。使用隔离的临时战斗，不改主地图的角色和战斗记录。
- 模拟持续按住及松开 Alt，提示组透明度在 0 和 1 之间变化。没有通过物理键盘发送按键。选牌攻击后，敌兵生命由 56 降到 36，手牌切换到炮形态，教学保持隐藏。
- 16∶9 和 21∶9 实机画面均可见完整棋盘。检查战斗场景中的网格渲染器，未出现默认灰色材质。临时场景已清理，Unity 控制台无报错。未构建独立游戏包。

## 文件与复核资料

- Blender 后台执行 [paint_court.py](paint_court.py) 生成 [OilCourt.blend](OilCourt.blend)、FBX 和三张贴图。运行中的 Blender 通过 MCP 载入了单独的白瓷棋盘预览，另一次渲染使用了斜视角。原场景保留。
- 使用 Unity 的 using-unity、craft-game-floors、art-direction.md 和 visual-scorecard.md，对照项目 HGWPalette.cs。参阅 unity-cli.md 及 [Unity 6.4 Application.runInBackground](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Application-runInBackground.html)。本机没有 unity 命令，使用 Unity MCP 和手动逐帧推进复核，未改后台设置。
