# 表现层接入 · v0.4

Unity 6000.0.30f1 / URP17.0.3 / TMP3.2.0-pre.10 / XRI3.0.7；契约 `0.4.0-additive`。

正式界面保留 `CommandRequested(string,string)` 与 `ApplyState(string)`。Prefab 不包含相机、XR Rig、EventSystem、服务凭据、运动状态机或碰撞体；仅发送命令并显示运行层提供的数据。

导入前安装匹配的依赖和 TMP Essential Resources，保留全部 .meta/GUID。Canvas 为1600×900世界空间，比例0.0024，预览距离3.1m；将 worldCamera 指向唯一XR相机并沿用唯一EventSystem。不要将 PreviewDriver 挂到正式产品。

v0.4共有10页，包含外设自检、全新的方向/触地校准、三种身体来源与装备。新校准页必须接入 directionReady、heightReady、calibrationReady 以及实际测量值；不能只替换到未实现这些字段的v0.3业务层。旧v003包仍保留。

命令新增 calibrate_direction、calibrate_height、select_equipment；设置增加 bodyControl，装备状态用 equipmentId。所有字段与取值见共享 integration-contract.json。状态回传不再触发滑块事件，未知字段忽略，非法JSON保留最近有效画面。

MainMenuVisual 和 Alpine01Visual 分别激活；雪场装饰放在 TrackRoot 下归零，无 Collider。权威可滑行地面、旗门和计分由主工程负责。Ski-* 的 +Z 为前、+Y为上；Pole-* 原点为握把，尖端沿 -Y。运行时按独立实测杆长、安装角度和雪面适配。

主工程 IntegratedBuild 会重建集成UI与场景，并将完整10页保存到 PresentationRoot.prefab。ResortArtBuilder 生成v0.4雪场与装备；源代码在完整主工程 Assets/SnowSense/Editor。独立 design-preview 用 BuildFinal004 保留现有资产并重建预览，不运行旧版02 Complete Package覆盖v0.4资源。

设计预览不连接硬件、麦克风或AI，样例数字、测量值与字幕标记为设计预览。截图/导入检查与整机验收分开记录，不能以旧版外设确认替代本版检查。

HUD 的 poleLateral/poleLongitudinal 分别显示带正负号的左右/前后杖力；polePower 保留正向推进分量以兼容旧接入。四向位移由主工程驱动，设计预览只显示样例状态。

update_settings / settings.poleStrength 为0.50～2.00倍，默认1.00；独立于身体倾角和振动，滑块支持大于1的数值。运行层负责持久保存和旧设置迁移；表现层保留无事件回环的快照更新。
