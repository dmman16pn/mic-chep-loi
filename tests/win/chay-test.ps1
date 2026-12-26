# Test bản Windows: máy chủ giả + Codex giả, dữ liệu ở thư mục tạm (không đụng dữ liệu thật).
#   powershell -ExecutionPolicy Bypass -File tests\win\chay-test.ps1            -> lõi
#   ... -That   thêm phép gọi cổng thật bằng token sai + Codex/Claude Code thật đã cài
#   ... -App    thêm phép chạy app thật (tự bấm phím, cần micro và loa)
param([switch]$That, [switch]$App, [string]$Anh = "$env:TEMP\mic-anh")
$ErrorActionPreference = 'Stop'
$goc = (Resolve-Path "$PSScriptRoot\..\..").Path
$T = Join-Path $env:TEMP ('mic-test-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $T, $Anh -Force | Out-Null
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$nguon = 'Loi', 'Claude', 'GhiAm', 'Phim' | ForEach-Object { "$goc\win\$_.cs" }
& "$net\csc.exe" /nologo /codepage:65001 /out:"$T\test.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:"$net\WPF\UIAutomationClient.dll" /r:"$net\WPF\UIAutomationTypes.dll" /r:"$net\WPF\WindowsBase.dll" $nguon "$PSScriptRoot\Test.cs"
if ($LASTEXITCODE) { throw 'Biên dịch test lỗi' }
$py = (Get-Command python).Source
$srv = Start-Process $py -ArgumentList "`"$goc\tests\may-chu-gia.py`"" -RedirectStandardOutput "$T\port" -NoNewWindow -PassThru
try {
    for ($i = 0; $i -lt 300 -and -not (Get-Content "$T\port" -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 100 }
    $P = (Get-Content "$T\port").Trim()
    Set-Content "$T\codex.cmd" "@`"$py`" `"$PSScriptRoot\codex-gia.py`"" -Encoding ascii
    $env:MIC_DU_LIEU = "$T\du lieu"; New-Item -ItemType Directory $env:MIC_DU_LIEU | Out-Null
    $env:MIC_CODEX_AUTH = "$T\auth.json"; Set-Content $env:MIC_CODEX_AUTH '{"tokens":{"access_token":"tk","account_id":"acc"}}' -Encoding ascii
    $env:CODEX_GIA_BIN = $env:MIC_CODEX_BIN = "$T\codex.cmd"; $env:MIC_TRANSCRIBE_URL = "http://127.0.0.1:$P/ok"; $env:MIC_URL_LOI = "http://127.0.0.1:$P/loi"
    $env:MIC_CLAUDE_URL = "ws://127.0.0.1:$P/ws-ok"; $env:MIC_WHISPER_BIN = 'Z:\khong'; $env:CLAUDE_CODE_OAUTH_TOKEN = $null
    $hong = 0
    Write-Host '== Lõi'; & "$T\test.exe" loi; $hong += $LASTEXITCODE
    if ($App) {
        $env:MIC_DU_LIEU = "$T\du lieu app"; New-Item -ItemType Directory $env:MIC_DU_LIEU | Out-Null; Write-Host '== App thật'
        $env:MIC_WAV_PHAT = 'C:\Windows\Media\Alarm01.wav'; $env:MIC_BO_MAY = 'claude'
        & "$T\test.exe" app "$env:LOCALAPPDATA\MicChepLoi\MicChepLoi.exe" $Anh; $hong += $LASTEXITCODE; $env:MIC_BO_MAY = $null
    }
    if ($That) { $env:MIC_TRANSCRIBE_URL = $env:MIC_CLAUDE_URL = $env:MIC_CODEX_BIN = $null; Write-Host '== Cổng thật'; & "$T\test.exe" that; $hong += $LASTEXITCODE }
    if ($hong) { exit 1 }
} finally { Stop-Process -Id $srv.Id -Force -ErrorAction SilentlyContinue }
