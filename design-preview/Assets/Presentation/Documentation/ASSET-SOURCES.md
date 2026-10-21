# 素材来源与许可

核对日期：2026-10-21。每个实际下载文件的 URL、尺寸及 SHA-256 见 download-manifest.json。

| 资源 | 作者/来源 | 许可 | 处理 |
|---|---|---|---|
| Snow 02 Diffuse / Normal GL / Rough，2K | Rob Tuytel / https://polyhaven.com/a/snow_02 | CC0，https://polyhaven.com/license | 仅下载 2K JPG；GL 法线不反转绿通道；粗糙度转换为 1-roughness 写入 MetallicSmoothness Alpha，R=0 |
| Snow 02 Diffuse / Normal GL / Rough，4K（v0.4） | Rob Tuytel / https://polyhaven.com/a/snow_02 | CC0，https://polyhaven.com/license | 三张原生 4096 JPG 经官方 MD5 校验；PC 使用 4K，Android 导入上限 2K/ASTC6×6。原图网址与哈希见 snow-4k-sources.json。粗糙度转换另存 Snow04-MetallicSmoothness.png |
| Noto Sans CJK SC Regular | The Noto Project Authors / https://github.com/notofonts/noto-cjk | SIL OFL 1.1，原文附 Fonts/OFL-NotoCJK-Original.txt | 未修改字形文件；生成动态 TMP SDF 及预热中文字形 |
| 先前提供的 Noto Sans SC Variable | 环境准备方提供；上游同为 Noto 项目 | SIL OFL 1.1，附原准备方许可文本 | 原源文件留在预览工程；正式 UI 使用 Regular 文件 |
| 山体、松树、岩石、雪板、雪杖、旗门、护栏 | 本项目程序化原创 | 项目自有源资源 | 在 Unity Editor 从固定种子与米制参数生成；无第三方模型 |
| 木屋、升降椅缆车、缆索/塔架、道标/龙门、三套雪具（v0.4） | 本项目程序化原创 | 项目自有源资源 | ResortArtBuilder 可重复生成；无下载模型；金属/木材/窗面为本地 URP 材质，装备缩略图为实际三维资源渲染 |
| UI 布局、图形标识、材质配置、脚本 | 本项目原创 | 项目自有源资源 | 均可编辑；未使用付费模板或外部图标包 |
| TMP Shader / UI / XRI | 主工程现有 Unity Package Manager 依赖 | 对应 Unity 包许可 | 由开发方工程提供，不作为外部素材重复分发；须导入 TMP Essential Resources |

Poly Haven 的 CC0 允许资源随项目再分发。本包保留作者与页面链接便于审计。没有下载 HDRI 或高模树；天空采用程序化背景，山体与树木为实际三维几何。预览截图由 Unity 运行画面生成，不包含网站示例图。
