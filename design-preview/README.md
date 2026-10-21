# 雪境智感 · 独立设计预览工程

这是设计智能体专用工程，不是最终游戏主工程，也不得与开发方同时操作同一 Unity 实例。

## 固定版本
- Unity 6 LTS 6000.0.30f1
- URP 17.0.3
- TextMeshPro 3.2.0-pre.10
- XRI 3.0.7（契约兼容；预览 UI 不创建或接管 XR Rig）
- OpenXR 1.14.3

## 首次打开
用 `D:\scyDevelop\tools\Unity\Editors\6000.0.30f1\Editor\Unity.exe` 打开本目录。等待 Package Manager 与脚本编译完成后，编辑器脚本会自动：
1. 导入 TMP Essential Resources；
2. 创建并启用 URP Pipeline/Renderer Asset；
3. 从 Noto Sans SC 创建动态 TMP 字体资源；
4. 生成 `Assets/Presentation/Scenes/DesignPreview.unity`。

也可手动执行菜单 `SnowSense/Bootstrap Design Preview`。

## 边界
正式可交付资产仅放在 `Assets/Presentation/`。不得从本预览工程交付 `Library`、`Temp`、`Logs`、`Packages` 或 `ProjectSettings`。
