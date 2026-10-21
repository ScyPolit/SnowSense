# 雪境智感 · 设计套件 v004

Unity6000.0.30f1 / URP17.0.3 / TMP3.2.0-pre.10 / XRI3.0.7，契约0.4.0-additive。正式表现资源与主工程逐字节及GUID对齐。

REVIEW.html浏览66张实际Unity截图，覆盖10页、三模式HUD、四向杖力与三档力度、教练/麦克风/按钮状态、三种身体来源、三阶段校准、三套装备、环境及实际模型。全部预览数字、字幕和测量值标为设计预览；预览程序不连接麦克风、AI或外设。

导入SnowSense-Presentation-v004.unitypackage前，安装匹配依赖与TMP Essential Resources；全部路径在Assets/Presentation，保留.meta。正式Prefab没有相机、XR Rig、EventSystem、玩法碰撞、服务凭据或AI调用。

0.4校准页必须由运行层传入directionReady/heightReady/calibrationReady及实际测量值，不能只换UI到旧0.3业务层。旧v003与0.3发行保留。

源工程ZIP保留design-preview与handoff/shared的同级关系。打开Assets/Presentation/Scenes/DesignPreview.unity可查看；菜单04 Current v004 Delivery或批处理PresentationBuilder.BuildFinal004重建预览与导入包。旧02 Complete Package会按旧参数生成资产，不用于重建本版模型；v0.4模型和集成UI生成器在完整主工程Assets/SnowSense/Editor/ResortArtBuilder.cs及ProductUiBuilder.cs。

预览程序加 --capture-directory <绝对目录> 可导出全部状态；runtime-report.txt记录按钮、滑块、缺字、溢出检查，FAILURE.txt表示失败。Documentation/import-validation.json记录独立工程实际导入/编译审计。

来源许可、实际面数/材质/贴图尺寸、接入与资源映射见Documentation。头显感受和本版外设结论仅以physical-acceptance.json为准；截图与静态面数不能推导持续帧率。
