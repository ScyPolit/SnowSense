param([string]$CredentialsFile)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$workspaceRoot = Split-Path -Parent $projectRoot
if (!$CredentialsFile) { $CredentialsFile = Join-Path $projectRoot '.secrets\provider-credentials.json' }
if (!(Test-Path -LiteralPath $CredentialsFile)) { throw 'Create a local credentials JSON with llm_base_url, llm_api_key and dashscope_api_key, then pass -CredentialsFile.' }
$credentials = Get-Content -LiteralPath $CredentialsFile -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
foreach($name in @('llm_base_url','llm_api_key','dashscope_api_key')) { if (!$credentials[$name]) { throw "Missing credential field: $name" } }
$openclawRoot = Join-Path $workspaceRoot 'tools\OpenClaw'
$configPath = Join-Path $openclawRoot 'state\openclaw.json'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $configPath) | Out-Null
$config = if(Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable } else { @{} }
if (!$config.models) { $config.models = @{} }
if (!$config.models.providers) { $config.models.providers = @{} }
$config.models.providers['ski-local'] = @{baseUrl=$credentials.llm_base_url.TrimEnd('/');apiKey=$credentials.llm_api_key;api='openai-completions';models=@(@{id='qwen3.8-flash';name='Ski Coach Flash';reasoning=$false;input=@('text');contextWindow=131072;maxTokens=1024})}
if (!$config.agents) { $config.agents=@{} }
if (!$config.agents.defaults) { $config.agents.defaults=@{} }
$config.agents.defaults.model=@{primary='ski-local/qwen3.8-flash'}
if (!$config.agents.entries) { $config.agents.entries=@{} }
$config.agents.entries['ski-coach']=@{name='ski-coach';workspace=(Join-Path $openclawRoot 'workspace-ski-coach');agentDir=(Join-Path $openclawRoot 'state\agents\ski-coach\agent');tools=@{allow=@()};skills=@();contextInjection='never';identity=@{name='雪境教练'}}
if (!$config.gateway) { $config.gateway=@{} }
$config.gateway.mode='local';$config.gateway.bind='loopback';$config.gateway.port=18789
if (!$config.gateway.auth -or !$config.gateway.auth.token) { $config.gateway.auth=@{mode='token';token=([Guid]::NewGuid().ToString('N')+[Guid]::NewGuid().ToString('N'))} }
if (!$config.gateway.http) { $config.gateway.http=@{} }
if (!$config.gateway.http.endpoints) { $config.gateway.http.endpoints=@{} }
$config.gateway.http.endpoints.chatCompletions=@{enabled=$true}
$config | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $configPath -Encoding utf8NoBOM
$envValues=@{
    VOICE_BRIDGE_HOST='127.0.0.1';VOICE_BRIDGE_PORT='8787';VOICE_BRIDGE_LOG_LEVEL='INFO';
    VOICE_BRIDGE_OPENCLAW_BASE_URL='http://127.0.0.1:18789';VOICE_BRIDGE_OPENCLAW_CHAT_PATH='/v1/chat/completions';
    VOICE_BRIDGE_OPENCLAW_MODEL='openclaw/ski-coach';VOICE_BRIDGE_OPENCLAW_API_KEY=$config.gateway.auth.token;
    VOICE_BRIDGE_DASHSCOPE_API_KEY=$credentials.dashscope_api_key;VOICE_BRIDGE_ASR_MODEL='qwen3-asr-flash';
    VOICE_BRIDGE_TTS_MODEL='qwen3-tts-flash';VOICE_BRIDGE_TTS_VOICE='Cherry';VOICE_BRIDGE_OPENCLAW_TIMEOUT_SECONDS='25'
}
$envLines=foreach($entry in $envValues.GetEnumerator()) { $entry.Key+'='+($entry.Value | ConvertTo-Json -Compress) }
$envLines | Set-Content -LiteralPath (Join-Path $projectRoot 'voice-bridge\.env') -Encoding utf8NoBOM
Write-Output 'Service configuration saved locally. Restart the bridge to apply. Credentials were not printed.'
