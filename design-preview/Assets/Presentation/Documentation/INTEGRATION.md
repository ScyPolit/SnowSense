# 雪境智感 · 设计资源接入

适用契约：`0.2.0-frozen`。制作环境：Unity 6000.0.30f1 / URP 17.0.3 / UGUI 2.0.0 / TMP 3.2.0-pre.10 / XRI 3.0.7。

## 当前主工程状态

2026-10-21 的整机联调已完成接入：正式类型已替换占位类型，运行程序集已引用 `SnowSense.Presentation`，正式 Prefab 已进入集成场景，TMP 依赖已导入。用户已确认 PICO APK 和 PCVR 的界面显示、射线点击及语音正常。已有主工程无需重复删除脚本或重新导入。

下列替换步骤只适用于仍保留旧骨架的工程。

若工程仍有 `Assets/SnowSense/Runtime/Presentation/PresentationRoot.cs` 占位类型，须先保存备份并移除占位类型，再导入正式类型。给 `SnowSense.Runtime.asmdef` 添加对 `SnowSense.Presentation` 的引用，重新关联 AppController 的正式组件引用并清理 Missing Script。保持两个同名类型不会同时参与编译。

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

源工程为独立 `design-preview`。`02 Complete Package` 从参数重建 v002；`03 Final Design Delivery` 保留当前已验证的网格、材质、字体和 Prefab，仅重建预览场景、资源映射、v003 导入包与预览程序。生成工具对工程路径有保护，导入主工程不会自动执行或更改其设置。完整源代码工具位于 Editor，预览状态驱动位于 Preview；运行界面位于 Runtime。

独立 Windows 预览仅验证桌面 UI、字体及渲染。使用 `--capture-directory <绝对路径>` 自动切换全部状态并导出实际运行截图与检查报告。演示数字、字幕均带“设计预览”标记。

## 主工程的场景扩展

`Assets/SnowSense/Editor/IntegratedBuild.cs` 在实例上添加“外设自检”页、设置入口和菜单字幕条；这三项属于集成场景扩展，并未写回基础 PresentationRoot.prefab。设备数据、触发振动、麦克风和真实回复继续由主工程传入。设计包不含硬件调用，也不在独立预览中伪造外设成功。

`nextGateOrder` 和可选 `statusToast` 为保持兼容而增加。旧状态快照可继续使用；新字段不改变 CommandRequested/ApplyState 接口。不要将 PreviewDriver 挂到正式 UI 上。

## 验收的适用范围

v003 桌面预览覆盖八页、三模式 HUD、九种教练状态及未知状态、六种麦克风状态和五种按钮状态，并提供实际网格的独立截图。它验证字体、布局和表现层交互，不代替头显测试。

本项目已另行完成 PICO APK 与 PCVR 人工验收，用户确认显示、射线、双手柄/左右振动、语音与滑行正常；证据见整机交付的 physical-acceptance.json。持续 GPU/CPU 帧时间与长期舒适度未认证。后续修改界面尺寸、材质或 XR 配置后，仍应重新进行真机验收。
