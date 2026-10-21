# 雪境智感 · 最终设计套件 v003

此套件单独交付设计智能体负责的界面与三维视觉，适配 Unity 6000.0.30f1 / URP 17.0.3 / XRI 3.0.7、契约 0.2.0-frozen。主工程中使用的正式视觉资产与本包保持相同内容及 GUID。

## 查看设计

打开 `REVIEW.html`，按“页面与三模式”“AI / 麦克风 / 按钮”“环境与模型”筛选 43 张 1920×1080 的实际 Unity 截图。点击缩略图可看原图。桌面截图中的成绩、字幕和教练回复位置均标有“设计预览”，不冒充真实服务结果。

解压 `SnowSense-DesignPreview-v003-Windows.zip` 后运行 `PreviewBuild/SnowSense-DesignPreview.exe`，可以用鼠标操作世界空间菜单和设置；此独立程序不连接麦克风、手柄或 AI 服务。完整产品及 PICO 安装包另见项目 `DELIVERY.md`。

## 导入资源

空工程先安装匹配的 URP/XRI/TMP 依赖，并导入 TMP Essential Resources；具体版本见本页开头和 INTEGRATION.md。随后导入 `SnowSense-Presentation-v003.unitypackage`，全部路径位于 `Assets/Presentation`。保留 `.meta` 和 GUID；导入前保存项目。已集成的当前主工程无需重复导入。

包内包含正式 Runtime/Prefabs/Models/Materials/Textures/Fonts/Shaders、制作工具、隔离预览场景和文档。基础 Prefab 不含 XR Rig、Camera、EventSystem、碰撞、玩法状态机、密钥或服务调用。原始图标标识与界面文字均可编辑。

`Documentation/INTEGRATION.md` 说明命令与状态绑定；`RESOURCE-MAP.md` 和 `asset-map.json` 说明资源路径、GUID、尺寸与统计；`ASSET-SOURCES.md`、字体 OFL 文本及下载清单记录许可。`CHANGELOG.md` 说明版本兼容性。

## 编辑与重建

将 `SnowSense-DesignPreview-v003-source.zip` 解压到工作目录，保持顶层 `design-preview` 和 `handoff/shared` 为同级目录。用指定 Unity 版本打开 `design-preview`。

- 查看：打开 `Assets/Presentation/Scenes/DesignPreview.unity`，运行 Play。
- 验证：菜单 `SnowSense/Verify Presentation`。
- 按参数重建资源：菜单 `SnowSense/Build Presentation/02 Complete Package`，会重生成资产；修改前保存备份。
- 保留现有网格与 Prefab，重建终版预览和导入包：菜单 `SnowSense/Build Presentation/03 Final Design Delivery`。
- 导出完整截图：启动预览程序时加 `--capture-directory <绝对输出目录>`。完成后会自动退出，检查 `runtime-report.txt`，出现 `FAILURE.txt` 表示失败。

生成工具只允许在名为 `design-preview` 的隔离工程运行，不会在主工程自动改动场景或项目设置。

## 交付验收

基础八页、三模式 HUD、九种教练状态与未知回退、六种麦克风状态、五种按钮状态、空结果、中文缺字/布局、单次命令与滑块回传已运行检查。模型图覆盖雪板、雪杖、旗门、护栏、松树、岩石及松树 LOD1/LOD2。独立新工程使用 Unity ImportPackage 导入后再启动编辑器检查，结果见 `Documentation/import-validation.json`。

用户对 PICO/PCVR 的实际反馈见 `Documentation/physical-acceptance.json`。本版保持正式运行资产不变；不把桌面截图当成新增真机测试。模型/材质/贴图静态统计不能推导持续帧率，长期帧时间与舒适度未认证。
