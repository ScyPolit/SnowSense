# 设计资源映射 · v003

统一根目录为 `Assets/Presentation`。导入时保留全部 `.meta`，不要将网格文件转换为新 GUID。机器可读的 Prefab GUID、尺寸、Renderer、材质、三角形、LOD 与碰撞统计见 `asset-map.json`。

| 资源 | 文件 | 用法 |
| --- | --- | --- |
| 正式界面 | `Prefabs/PresentationRoot.prefab` | 八个基础页面；由 ApplyState 渲染，按钮只发命令 |
| 菜单环境 | `Prefabs/MainMenuVisual.prefab` | 静止山景、雪地与松林，配合菜单显示 |
| 雪道环境 | `Prefabs/Alpine01Visual.prefab` | 放在 TrackRoot 下，局部变换归零；外围装饰，无碰撞 |
| 雪板 | `Prefabs/SkiVisual.prefab` | 米制，+Z 前、+Y 上，长度约 1.72 m |
| 雪杖 | `Prefabs/PoleVisual.prefab` | 原点位于握把，杖尖沿 -Y；最终触雪点由玩法绑定 |
| 旗门 | `Prefabs/GateVisual.prefab` | 底部中心原点，+Z 穿越，标准宽 8 m；只提供外观 |
| 护栏 | `Prefabs/SafetyFenceVisual.prefab` | 12 m 的 +Z 段，沿路线外侧摆放；不阻挡玩家 |
| 松树 | `Prefabs/PineTreeVisual.prefab` | 三档几何 LOD；不用透明叶片 |
| 岩石 | `Prefabs/RockVisual.prefab` | 原创覆雪石块，放在权威雪道外 |
| 雪面 | `Materials/Snow02-URP.mat` | 2K 颜色、GL 法线、金属/平滑度；UV 以 2 m 重复 |
| 顶点色地形 | `Materials/AlpineVertex.mat`、`Shaders/AlpineVertex.shader` | 山体/松林等实际几何；含 URP 雾与阴影 |
| 天空 | `Materials/AlpineSky.mat` | Unity 程序化天空；日间方向光与雾参数见生成工具 |
| 中文字体 | `Fonts/NotoSansCJKsc-Regular.otf`、`NotoSansSC-Dynamic.asset` | OFL 源字体及持久化 SDF 材质/图集 |
| 制作工具（设计套件内） | `Editor/PresentationBuilder.cs`、`AlpineBuilder.cs`、`DesignFinalDelivery.cs` | 仅在隔离的 design-preview 工程执行 |
| 预览（设计套件内） | `Scenes/DesignPreview.unity`、`Preview/PreviewDriver.cs` | 模拟数据均标“设计预览”；不得作为正式成绩或 AI 回复 |

主界面 1600×900，世界空间比例 0.0024，预览距离 3.1 m。主工程按当前用户姿态重新安置面板，不能强制旋转真实头部。基础 Prefab 没有 Camera、XR Rig、EventSystem、声音服务或玩法状态机。

装饰资产不包含滑行地面 Collider、门顺序或计分；真实雪道、旗门触发器与终点由主工程权威布局生成。预览路面代理仅供截图，不进入 Alpine01Visual。
