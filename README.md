# 雪境智感 · SnowSense

面向 PICO 4 与双手柄的 VR 滑雪项目，提供 Windows PCVR 与 Android APK。v0.4 增加实体双杆校准、撑杖/植杖运动、三种身体倾角来源、可执行界面操作的语音教练、三套雪具与更丰富的雪场。

![实际 Unity 运行画面](handoff/integration/v004/integrated-sport.png)

## 运行与操作

[运行、凭据配置和构建](DELIVERY.md)；[实体杆操作与产品接口](docs/POLE-CONTROLS-v004.md)。

每次启动先记录前向，再让两根真实杆竖直触地，分别测量杆长和安装方向。触地向后撑杖前移、向前推杖后移、向左撑杖右移、向右撑杖左移，可组合斜向位移；抬杖后回杆。植杖有阻力，左右差异影响转向。触地无需握持键，握持键可加强模拟杆压；扳机紧急刹车。

设置提供 **摇杆 / 头显姿态 / 无**，以及可保存的 **撑杖力度0.50×～2.00×**（默认1.00×，可一键恢复）。两只摇杆均控制模拟身体前后与左右倾角，不直接写入滑行偏航。B 可边滑边唤醒、打断教练，X 暂停。可说“帮我开一场竞技模式”“打开滑雪装备”等明确请求，应用验证后实际执行。

APK 独立渲染；AI 仍需联网、电脑端 OpenClaw/百炼语音桥接和 USB 8787 转发。未接入脚部/全身追踪、压力传感器或运动平台；身体倾角与雪具姿态为代理反馈。

## 工程

|目录|内容|
|---|---|
|Assets/SnowSense|输入、校准、运动、计分、装备目录、教练动作与集成构建|
|Assets/Presentation|正式界面、三维资源、材质、4K贴图、字体和许可|
|voice-bridge|中文ASR、OpenClaw、有限动作协议与TTS|
|design-preview|独立设计预览与状态/字体/布局验证|
|scripts|启动、构建、部署、下载校验、遥测记录与发行打包|
|docs / handoff/shared|操作、产品接口、共享契约与权威雪道布局|
|handoff/design/v004 / handoff/integration|实际截图、独立导入与分版本验收|

Unity6000.0.30f1 / URP17.0.3 / InputSystem1.11.2 / XRI3.0.7 / OpenXR1.14.3。环境依赖装在工作目录；本机密钥不进入仓库或客户端。

## 验证与发行

v0.4 当前：101项桌面整合检查、13项校准计算检查、45项后台测试通过。用户已确认PCVR校准、触地运动、边滑边语音、贴地/扬雪、三种身体来源及四向移动的手感；新增力度调节、原生APK完整滑行、边滑语音、贴地/扬雪与双手振动也已由用户确认正常。桌面探针和截图不替代头显体感验收。

[0.4.0发行包](https://github.com/ScyPolit/SnowSense/releases/tag/v0.4.0)提供本版源码、PCVR、APK、设计套件与验收资料；[0.3.0历史发行](https://github.com/ScyPolit/SnowSense/releases/tag/v0.3.0)保留。运行方式和验收范围见 DELIVERY.md；缓存、虚拟环境、安装工具及私有服务配置不提交。

资源与许可见 Assets/Presentation/Documentation/ASSET-SOURCES.md，字体OFL及内嵌PICO SDK许可证随源码保留。项目未额外授予统一开源许可。
