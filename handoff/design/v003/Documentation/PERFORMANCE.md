# 实际资产统计

Unity 编辑器从最终 Mesh/Renderer/TextureImporter 读取；三角形包含不同时显示的 LOD，不能当作单帧 GPU 测量。

## 原创网格

| Mesh | 顶点 | 三角形 |
|---|---:|---:|
| MenuPeak0 | 10201 | 20000 |
| MenuPeak1 | 10201 | 20000 |
| MenuPeak2 | 10201 | 20000 |
| MenuPeak3 | 10201 | 20000 |
| MenuSnowDrift | 4225 | 8192 |
| Mountain0 | 6561 | 12800 |
| Mountain1 | 6561 | 12800 |
| Mountain2 | 6561 | 12800 |
| Mountain3 | 6561 | 12800 |
| Mountain4 | 6561 | 12800 |
| Mountain5 | 6561 | 12800 |
| Mountain6 | 6561 | 12800 |
| Pine-LOD0 | 2784 | 936 |
| Pine-LOD1 | 1146 | 390 |
| Pine-LOD2 | 462 | 162 |
| SafetyFence | 1064 | 712 |
| SkiShell | 84 | 164 |
| SnowBank1 | 1904 | 3510 |
| SnowBank-1 | 1904 | 3510 |
| SnowRock | 80 | 140 |

## Prefab

| Prefab | Renderer 数（含 LOD） | 唯一材质数 | 所有 LOD 三角形之和 | Collider |
|---|---:|---:|---:|---:|
| Alpine01Visual | 445 | 4 | 305804 | 0 |
| GateVisual | 4 | 2 | 184 | 0 |
| MainMenuVisual | 89 | 2 | 129856 | 0 |
| PineTreeVisual | 3 | 1 | 1488 | 0 |
| PoleVisual | 4 | 4 | 320 | 0 |
| PresentationRoot | 0 | 0 | 0 | 0 |
| RockVisual | 1 | 1 | 140 | 0 |
| SafetyFenceVisual | 1 | 2 | 712 | 0 |
| SkiVisual | 5 | 4 | 212 | 0 |

## 贴图

| 文件 | 尺寸 | sRGB | 类型 |
|---|---|---|---|
| Snow02-MetallicSmoothness.png | 2048×2048 | False | Default |
| snow_02_diffuse_2k.jpg | 2048×2048 | True | Default |
| snow_02_nor_gl_2k.jpg | 2048×2048 | False | NormalMap |
| snow_02_rough_2k.jpg | 2048×2048 | True | Default |

## 风险与建议

- 松树使用 3 个真实几何 LOD，无 Alpha 叠层；材质开启 GPU Instancing。SRP Batcher、阴影和实例化的实际收益待主工程 Profiler 验证。
- 所有环境装饰均无 Collider，未生成权威雪道、旗门触发器或计分对象；仅独立预览可使用无碰撞路面代理。
- 2K 法线和颜色有 mipmap，雪面 UV 按 2 m 重复；移动端应再测 1K 与 ASTC。
- 静态山体是几何体，远景接受雾化；阴影距离建议 80 m，远景关闭投影或烘焙。
- 未使用透明树叶、屏幕模糊、体积云、运动模糊和雪体形变。护栏以不透明细杆实现，远处应禁用或合批。
- 动态中文字库保留完整 Regular 源文件，可显示外部字幕；首次新字形生成和多 atlas 增长可能造成小幅停顿，正式演示前应预热预计字幕。
- 文本超长时字幕与复盘采用明确省略；字幕分页/滚动策略需由开发方业务层处理。
- 未测头显 GPU/CPU 帧时，不声称达到 90 Hz 或 APK 性能目标。

## 已完成的整机观察

最终 Android 使用 GLES3 MultiPass、URP 兼容模式、MSAA1、renderScale1；Windows 使用 SPI、MSAA4、renderScale0.9。PICO 菜单的 40 秒短时观察得到 31 个新遥测样本，未发现相关渲染错误，瞬时 FPS 中位数 89.6；ADB 唤醒期间包含低于 1 FPS 的样本。该结果不能推导持续 90 Hz、全程滑行帧时间或长期舒适度。模型/材质数量仍以本页静态统计为准。

