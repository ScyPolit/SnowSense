# v004 交付对照

|要求|资源与验证|
|---|---|
|10页中文世界空间界面|PresentationRoot.prefab；实际截图、命令与滑块检查|
|方向/高度/左右实体杆自适应|三阶段校准UI；运行逻辑在主工程PoleSkiController；人工反馈分开记录|
|摇杆/头显姿态/无|设置三选项、身体与双杆HUD；预览均为样例数据|
|可切换装备与产品入口|三套Ski/Pole Prefab与缩略图；主工程Catalog/SKU/Entitlements接口|
|更丰富雪场与动画|平滑山体、三LOD树、木屋、升降缆车、道标/龙门；雪板/扬雪在运行层|
|4K与抗锯齿|PC4K、Android2K/ASTC；PCVR与APK分别验证|
|AI状态与真实操作|全部教练/麦克风状态；有限动作由主工程执行，设计程序不假装联网|
|可导入/复现/许可|unitypackage、独立源工程/程序、导入审计、GUID比对、来源与统计|

本版修改运行逻辑，v0.3人工确认不替代0.4验收。最终状态以Documentation/physical-acceptance.json为准。
