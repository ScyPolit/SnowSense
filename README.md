# 雪境智感 · SnowSense

面向 PICO 4 与双手柄的 VR 滑雪项目，提供 Windows PCVR 与 Android APK。v0.5 将语音和语言模型的请求编排、有限动作校验与音频播放放入应用：PICO 连接 Wi-Fi 即可使用在线 AI，无需电脑桥接或 USB 转发。保留实体双杆四向滑行、身体倾角、可执行界面操作的教练、三套雪具和完整雪场。

![实际 Unity 运行画面](handoff/integration/v004/integrated-sport.png)

## 运行与操作

[运行、凭据配置和构建](DELIVERY.md)；[独立 AI 与一次性配置](docs/STANDALONE-AI-v005.md)；[实体杆操作与产品接口](docs/POLE-CONTROLS-v004.md)。

每次启动先记录前向，再让两根真实杆竖直触地，分别测量杆长和安装方向。触地向后撑杖前移、向前推杖后移、向左撑杖右移、向右撑杖左移，可组合斜向位移；抬杖后回杆。植杖有阻力，左右差异影响转向。触地无需握持键，握持键可加强模拟杆压；扳机紧急刹车。

设置提供 **摇杆 / 头显姿态 / 无**，以及可保存的 **撑杖力度0.50×～2.00×**（默认1.00×，可一键恢复）。两只摇杆均控制模拟身体前后与左右倾角，不直接写入滑行偏航。B 可边滑边唤醒、打断教练，X 暂停。可说“帮我开一场竞技模式”“打开滑雪装备”等明确请求，应用验证后实际执行。

APK 独立渲染和编排 AI，语音识别、语言模型及语音合成通过头显 Wi-Fi 直接访问在线服务。密钥一次性导入头显私有存储并用 Android Keystore 加密，不编入共享 APK。没有实现断网大模型推理。未接入脚部/全身追踪、压力传感器或运动平台；身体倾角与雪具姿态为代理反馈。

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

v0.5 当前：101项桌面整合回归、26项直连策略/音频边界检查、9项Windows真实接口检查通过；PICO原生接口与拔线验收进行中，结果分别记录在handoff/integration/v005。v0.4的实体杆与外设人工验收作为既有基线保留，不能替代本版原生AI验证。

[0.4.0历史发行](https://github.com/ScyPolit/SnowSense/releases/tag/v0.4.0)保留实体杆改版与完整v004设计套件，v0.5增加独立在线AI。运行方式和验收范围见 DELIVERY.md；缓存、虚拟环境、安装工具及私有服务配置不提交。

资源与许可见 Assets/Presentation/Documentation/ASSET-SOURCES.md，字体OFL及内嵌PICO SDK许可证随源码保留。项目未额外授予统一开源许可。
