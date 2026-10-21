# 资产与显示统计 · v0.4

统计来自 Unity 编辑器中的实际 Prefab。三角形包括不同时显示的所有树木 LOD，不能当作单帧 GPU 面数。

| Prefab | Renderer（含 LOD） | 唯一材质 | 全部 LOD 三角形 | Collider |
|---|---:|---:|---:|---:|
| Alpine01Visual | 613 | 11 | 1784996 | 0 |
| GateVisual | 4 | 2 | 184 | 0 |
| MainMenuVisual | 165 | 9 | 417364 | 0 |
| PineTreeVisual | 3 | 1 | 6784 | 0 |
| Pole-all_mountain | 3 | 3 | 3088 | 0 |
| Pole-carving | 3 | 3 | 3088 | 0 |
| Pole-racing | 3 | 3 | 3088 | 0 |
| PoleVisual | 3 | 3 | 3088 | 0 |
| PresentationRoot | 0 | 0 | 0 | 0 |
| RockVisual | 1 | 1 | 140 | 0 |
| SafetyFenceVisual | 1 | 2 | 712 | 0 |
| Ski-all_mountain | 4 | 4 | 4012 | 0 |
| Ski-carving | 4 | 4 | 4012 | 0 |
| Ski-racing | 4 | 4 | 4012 | 0 |
| SkiVisual | 4 | 4 | 4012 | 0 |

山体最高网格为 161×161，51,200 三角形/块；松树有三档真实几何 LOD。雪板长约 1.68–1.88 m，雪杖资源的标称尖端为握把下 1.23 m，运行时按每次测得的左右杆长和安装方向适配。

PC 雪面颜色、法线和金属/平滑度为原生 4096²；Android 导入上限 2048²、ASTC 6×6。旧 2K 原图保留为来源与兼容资产。装备缩略图为 1024×600 的实际模型渲染。

PCVR：MSAA4 / renderScale1.1 / 4096 阴影图 / 100 m 阴影距离；Android：GLES3 MultiPass / MSAA4 / renderScale1 / 2048 阴影图 / 55 m 阴影距离。本版 PCVR 和当前原生 APK 的显示与操作均已由用户确认正常，详细反馈见 physical-acceptance.json。该功能验收不代表持续刷新率或 GPU 性能认证。

雪雾每只雪板最多160粒子，按速度、侧倾和制动改变发射率，并做透明度与尺寸生命周期过渡；短时滑痕最多保留12秒，切换菜单与重开时清除。没有实时雪体变形、体积云、透明树叶或运动模糊。

大场景与四倍抗锯齿提高渲染成本。613个Renderer为静态资源总数，包含非同时显示的LOD，不代表实际Draw Call；实例化收益和CPU/GPU专项帧时仍需Profiler测量。

遥测提供应用主循环的平均帧时、P95和样本数；仅在有头显与双手追踪、有效佩戴状态时积累。该数据不等于串流端实际显示帧率。v0.3的短时菜单89.6瞬时FPS结果不用于证明v0.4性能。
