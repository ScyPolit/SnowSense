# 中文字体

- 字体：Noto Sans SC Variable (`NotoSansSC-VF.ttf`)
- 用途：设计预览工程中的简体中文 UI 与 TextMeshPro 动态字体图集。
- 许可：SIL Open Font License 1.1，详见 `OFL-NotoSansSC.txt`。
- 来源：目标机已安装的 Noto Sans SC；上游项目：https://github.com/notofonts/noto-cjk
- 分发要求：字体文件随软件分发时必须一并保留版权声明和 OFL 文本；不得单独售卖字体。
- Unity 配置：首次打开工程后，`PreviewProjectBootstrap` 自动创建动态 TMP Font Asset，字符按需加入图集，避免预先烘焙完整 CJK 字库。
