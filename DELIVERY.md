# 雪境智感 0.4.0 · 运行与交付

Windows PCVR 与 PICO 4 原生 APK，包含雪岭初航雪道、运动/教学/竞技、实体双杆校准与运动、中文UI、振动、语音问答和受限界面操作。0.3.0发行保持不变，本页仅说明0.4改版。

## 本机启动

工程：D:/scyDevelop/project。PowerShell7：

```powershell
cd D:\scyDevelop\project
# PICO互联连接电脑“学习专用”，进入SteamVR后启动PCVR
.\scripts\Start-Demo.ps1
# 完成PCVR验收后，再安装并启动APK
.\scripts\Deploy-Pico.ps1
```

应用名“雪境智感”，包名com.snowsense.ski，versionName0.4.0 / versionCode400。首次语音需允许麦克风。USB转发看门狗会恢复8787映射；APK画面独立渲染，但AI仍依赖电脑与联网服务。

## 操作

1. 每次启动平视前方按右手A记录方向；双杆竖直、真实杆尖触地，再按A测量左右杆长与安装方向；按A完成。没有有效Floor地面、追踪缺失或高度不合理时不能开始。校准页A为逐步提交；其他页A提交当前射线选项，扳机始终可点击UI。
2. 触地后向后撑杖前移、向前推杖后移、向左撑杖右移、向右撑杖左移，可斜向组合；回杆前先抬杖。倒滑上限3m/s、侧滑上限3.5m/s，侧滑有阻力。静止植杖有阻力，左右撑杖/阻力差影响转向。无需按握持键，握持键可加强模拟杆压；扳机紧急刹车。
3. 设置的身体来源恰为“摇杆 / 头显姿态 / 无”。左右任一摇杆均控制前后、左右倾角；头显模式使用俯仰、侧倾和横向位移代理身体姿态；“无”保留双杆控制。相机跟随真实头显，地平线不随模拟侧倾。撑杖力度滑块范围0.50×～2.00×，默认1.00×，立即生效并保存；“恢复撑杖力度1.00×”可恢复刚刚验收的基准手感。
4. X暂停；暂停后Y重校准；菜单Y将UI移回面前。B边滑边唤醒/打断语音，不自动暂停。明确请求“打开设置”等页面操作仍会切换界面并停止滑行。
5. 装备页可切换全山巡航、弧线刻滑、雪线竞速；外观切换保留本次测得的实体杆长。设置→外设自检可试左右振动。

漏门每个罚5秒；重复/倒序过门不重复计分。暂停或重校准使竞技记录标为练习。正常语音问答不再因自动暂停而改变成绩性质。追踪丢失或应用进入后台仍暂停。

详见 docs/POLE-CONTROLS-v004.md。没有真实脚位/膝关节/全身重心数据，不输出未采集的全身动作诊断。

## 服务配置

Unity麦克风→本机8787/asr→OpenClaw18789→LLM→百炼TTS→Unity。LLM为用户指定的 http://ddns.trdyun.xyz:10003/v1、qwen3.8-flash；中国站百炼ASR qwen3-asr-flash、TTS qwen3-tts-flash / Cherry。

密钥仅在本机 .secrets/provider-credentials.json、voice-bridge/.env 与工作目录OpenClaw配置。服务只监听回环。新机器按 .env.example 安装 voice-bridge/.venv 依赖，并将工具装在工作目录 tools；凭据JSON字段为llm_base_url、llm_api_key、dashscope_api_key：

```powershell
.\scripts\Configure-Services.ps1 -CredentialsFile <凭据JSON绝对路径>
.\scripts\Start-Demo.ps1 -ServicesOnly
```

OpenClaw2026.10.5配置格式已在本机使用。教练返回有限动作，明确常用命令有有限意图兜底；Unity依据当前校准与界面状态验证、执行，再播报实际结果。未开放任意系统工具。

## 构建

Unity6000.0.30f1 / URP17.0.3 / InputSystem1.11.2 / XRI3.0.7 / XRManagement4.5.0 / OpenXR1.14.3。PICO SDK内嵌，包自报1.4.1（下载标签release_1.4.0）。Android NDK23.1.7779620，SDK/NDK/JDK、Gradle缓存及临时目录位于工作目录tools。

```powershell
.\scripts\Build-Project.ps1 -Target Windows
.\scripts\Build-Project.ps1 -Target Android
```

正式场景 Assets/SnowSense/Scenes/SnowSenseIntegrated.unity；IntegratedBuild重建配置与场景。ResortArtBuilder可重建平滑雪场和三套雪具，RenderEquipmentPreviews生成实际模型缩略图。独立设计工程用PresentationBuilder.BuildFinal004保留资产并生成预览/导入包。

PCVR为SinglePassInstanced、MSAA4、renderScale1.1；Android为ARM64/IL2CPP、GLES3/MultiPass、Linear、标准Activity、minSdk29、URP兼容模式、MSAA4、renderScale1，关闭optimizedFramePacing。PC贴图4K，Android导入上限2K/ASTC6×6。Vulkan此前出现驱动崩溃，本版保持GLES3。

当前均为Development构建，保留验收探针；不将模拟输入当作真实用户运动。原始遥测与运行日志留在Logs，公开交付只整理必要证据。平均/P95为应用主循环帧时，不是串流显示帧率或GPU专项认证。

## 本版验证状态

- 后台45项通过；校准合成检查13项通过，包含左右不同长度、安装角度、无地面拒绝，以及碰撞体根节点高12cm仍映射真实地面。
- Windows整合101项通过，含三模式、四向触地位移、力度滑块/范围/保存/运行时生效、倒滑/侧滑限速与制动、权威雪面贴地、内部暂停立即显示、计分、真实服务动作与取消旧请求。
- PCVR用户已确认校准、触地推进/阻力/转向、不中断滑行的B语音、雪板贴地/扬雪、三种身体来源及四向移动手感正常；新增可调力度、原生APK显示/操作/完整滑行/语音与左右振动也已由用户确认正常。
- 本版APK已安装到PICO 4，用户回复两项检查均“正常”；含可调力度、校准、四向位移、贴雪/扬雪、边滑语音、结算/重开、左右振动。完整反馈记录见handoff/integration/v004/physical-acceptance.json。
- 设计套件独立导入、字体/布局/状态截图与资源GUID比对另行记录在handoff/design/v004。
- 用户再次明确确认上述测试为原生APK；本机最近一次原生遥测停在休眠前的校准页，不能据此佐证完整滑行，也不用于持续性能结论。功能体感依据用户确认，自动检查与日志范围分别保留。

## 交付与产品入口

源码含EquipmentDefinition、EquipmentCatalog、EquipmentRig与IEquipmentEntitlements，可接商品SKU、内容版本和使用权。当前仅三套本地Demo外观，未实现支付、账号或在线库存。

```text
python scripts/package_delivery.py --version 0.4.0 --evidence handoff/integration/v004
python scripts/package_design_v004.py
```

发行文件为SnowSense-0.4.0-source.zip、Windows.zip、PICO4.apk、verification.zip及Design-v004.zip；源码/文档/截图提交Git，生成包经Releases分发。打包器用目录白名单并拒绝已知本机密钥，排除缓存、私有配置、虚拟环境和第三方工具安装目录。

新机器将Windows包的Windows文件夹放到源码Builds/下，APK复制为Builds/Android/SnowSense.apk，配置服务后即可使用脚本。设计REVIEW.html可本地浏览实际Unity截图；设计预览明确标记样例数据，不连接AI/外设。来源、许可和实际面数/材质/贴图统计见Assets/Presentation/Documentation。
