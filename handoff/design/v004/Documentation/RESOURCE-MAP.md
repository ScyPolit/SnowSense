# 资源映射 · v0.4

所有正式表现资产位于 Assets/Presentation，保留原有公共Prefab的GUID。实际Prefab尺寸、材质、三角形与LOD统计见 asset-map.json。

| 资源 | 路径 | 用法 |
|---|---|---|
|10页正式界面|Prefabs/PresentationRoot.prefab|仅渲染状态、发送命令|
|菜单雪场|Prefabs/MainMenuVisual.prefab|山景、松林、木屋、缆车和雪坡，无碰撞|
|雪道环境|Prefabs/Alpine01Visual.prefab|TrackRoot局部空间，山体、松林、岩石、护栏、木屋、升降椅、道标和起终点龙门|
|三套雪具|Prefabs/Ski-{id}.prefab / Pole-{id}.prefab|id为all_mountain、carving、racing；米制，雪板+Z前，杆尖-Y|
|旧公共雪具槽|Prefabs/SkiVisual.prefab / PoleVisual.prefab|保留GUID，内容更新为全山套装|
|旗门/护栏/树/岩石|Prefabs/GateVisual、SafetyFenceVisual、PineTreeVisual、RockVisual|无玩法碰撞，树有三档几何LOD|
|雪面|Materials/Snow02-URP.mat|4K颜色/法线/金属平滑度，Android导入2K|
|顶点地形|Shaders/AlpineVertex.shader|山体、树木，URP雾/阴影/立体渲染|
|雪雾|Shaders/SnowDust.shader、Materials/SnowDust/SnowTrail.mat|运行层创建有界粒子和短时滑痕|
|装备缩略图|Textures/Equipment-{id}.png|1024×600实际模型渲染|
|字体|Fonts/NotoSansCJKsc-Regular.otf、NotoSansSC-Dynamic.asset|OFL源字体与动态SDF|
|缆车动画|Runtime/ResortMotion.cs|表现层局部循环，无碰撞/玩法依赖|
|设计预览|Preview/PreviewDriver.cs、Scenes/DesignPreview.unity|设计套件内，明确标记的样例数据|

装备目录、SKU、使用权接口与替换逻辑在主工程 EquipmentDefinition / EquipmentCatalog / IEquipmentEntitlements / EquipmentRig；不把业务接口或密钥塞入表现Prefab。
