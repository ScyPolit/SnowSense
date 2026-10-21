# 设计职责对照

| 初始要求 | 交付位置 | 验证 |
| --- | --- | --- |
| 主菜单、模式、雪道、设置、校准、HUD、暂停、结算 | PresentationRoot.prefab，Runtime/PresentationRoot.cs | 八页实际截图、运行报告、独立导入 |
| 三模式区别与固定中文入口 | 三模式页面和运动/教学/竞技 HUD | 三模式截图；原生/PCVR 产品已实测 |
| AI 全状态、字幕与无麦克风/空结果 | 正式绑定、coach_* / microphone_* / no_history 截图 | 九状态与回退、六种麦克风状态、无缺字或溢出 |
| 日间高山、雪面、山体、松林、岩石、装备、旗门、护栏 | 独立环境与装备 Prefab、材质及原创网格 | 两张无 UI 环境图、六类模型图、松树 LOD 图 |
| 统一颜色、字体、尺寸、交互标识与轻量动效 | VISUAL-DIRECTION.md、可编辑 UGUI/TMP、PresentationButton | 五态截图，单次命令及无滑块反馈循环 |
| 源文件、可导入包、复现工具 | unitypackage、独立源工程 ZIP、预览程序 ZIP、Editor 工具 | 资源内容/GUID 对齐，导入独立工程编译检查 |
| 素材清单、许可与真实统计 | ASSET-SOURCES.md、download-manifest.json、字体 OFL、PERFORMANCE.md、asset-map.json | 已保留作者/来源/改动说明，统计来自 Unity 资产 |
| 版本交接、当前集成状态与已知限制 | CHANGELOG.md、RESOURCE-MAP.md、INTEGRATION.md、README.md | 当前主工程已接入，旧“待集成”说明已纠正 |

外设自检页、菜单字幕条由主工程 IntegratedBuild 在场景实例上扩展；它们不属于基础八页 Prefab 的职责。真实数据、服务、碰撞与计分继续由运行层提供。
