# 雪境智感 · 设计资源接入

适用契约：`0.2.0-frozen`。制作环境：Unity 6000.0.30f1 / URP 17.0.3 / UGUI 2.0.0 / TMP 3.2.0-pre.10 / XRI 3.0.7。

## 开发方必须执行的替换

主工程目前有 `Assets/SnowSense/Runtime/Presentation/PresentationRoot.cs` 占位类型，与本包正式类型的完整名称完全相同。先移除该占位脚本及其 .meta，再导入本包；不要让两个类型同时参与编译。给主工程的 `SnowSense.Runtime.asmdef` 添加对 `SnowSense.Presentation` 的引用。重新为 AppController 赋值正式 Prefab 组件，并移除旧场景中的 Missing Script 占位组件。以上步骤由开发方在自己的主工程执行，设计方没有修改主工程。

## 导入与连接

1. 在版本控制中保存主工程后，导入最新完整 unitypackage。保留本包 .meta/GUID，升级不要重新生成 GUID。
2. 先通过 TMP 的 Import Essential Resources 命令安装工程自身的 TMP Shader/Settings。本包动态字体材质使用标准 `TextMeshPro/Mobile/Distance Field` Shader；这属于 TMP 运行依赖，不是额外字体或图像素材。
3. 放置 `Assets/Presentation/Prefabs/PresentationRoot.prefab`。它不包含 Camera、XR Rig、EventSystem、游戏逻辑或碰撞体。Canvas 默认世界空间，1600×900，缩放 0.0024，对应 3.84×2.16 m，距预览相机 3.1 m。正式项目需由开发方按头显视域调整位置；不得每帧强制旋转真实头部相机。
4. Canvas.worldCamera 指向开发方 XR Camera。沿用开发方唯一的 EventSystem/XRUIInputModule 和手柄 UI Ray；Prefab 已同时配置 GraphicRaycaster 与 TrackedDeviceGraphicRaycaster。不要再创建第二个 EventSystem。
5. 订阅 `root.CommandRequested += (commandName, payloadJson) => ...`；把开发方完整状态快照传入 `root.ApplyState(stateJson)`。正式 Prefab 默认没有模拟数据，不自行导航、不计算成绩、不生成教练回复。
6. UI 按钮发送共享契约中的原始命令及 JSON。设置 Slider 只发送改变的字段；回传状态时不会再次触发 Slider 事件。未知 JSON 字段被忽略，非法 JSON 保留最近有效画面并提示异常。

## 雪场资源（第二批）

- MainMenuVisual：静态雪山背景，菜单展示专用。由开发方安排激活时机。
- Alpine01Visual：以 TrackRoot 局部坐标制作，仅包含外围装饰。放在 TrackRoot 下并将局部变换归零；不要与主菜单背景重复加载。
- Snow02-URP 材质：交给开发方赋到其权威雪道网格上。贴图按 2 m 重复 UV；不要套在按整个赛道 0..1 UV 且未修正缩放的表面。
- SkiVisual：局部 +Z 为前、+Y 为上；PoleVisual：握把原点、杖尖沿 -Y；GateVisual：底部中心、穿越方向 +Z。GateVisual 只提供外观，开发方按自己的门宽及标定使用，不额外创建门触发器。
- 所有装饰无 Collider；赛道、旗门顺序、碰撞及计分仍由开发方负责。

## 预览与重建

源工程为独立 `design-preview`。只在该工程执行 `SnowSense/Build Presentation/02 Complete Package`。生成工具对工程路径有保护，导入主工程不会自动执行或更改其设置。完整源代码工具位于 Editor，预览状态驱动位于 Preview；运行界面位于 Runtime。

独立 Windows 预览仅验证桌面 UI、字体及渲染。使用 `--capture-directory <绝对路径>` 自动切换全部状态并导出实际运行截图与检查报告。演示数字、字幕均带“设计预览”标记。

头显可读性、双目表现、手柄实际射线点击及串流帧时均待真机测试；截图不能替代这些验收。
