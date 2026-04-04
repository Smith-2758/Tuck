param(
    [string]$ConfigPath = ".\samples\desktop-organizer.local.json",
    [string]$CoreMode = "m0-demo"
)

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $repoRoot

$defaultConfigPath = Join-Path $repoRoot "samples\desktop-organizer.local.json"
$sampleConfigPath = Join-Path $repoRoot "samples\desktop-organizer.sample.json"

if ($ConfigPath -eq ".\samples\desktop-organizer.local.json" -and -not (Test-Path $defaultConfigPath) -and (Test-Path $sampleConfigPath)) {
    Copy-Item $sampleConfigPath $defaultConfigPath
}

$resolvedConfigPath = Resolve-Path $ConfigPath -ErrorAction Stop
$dotnetPath = if (Test-Path "C:\Program Files\dotnet\dotnet.exe") {
    "C:\Program Files\dotnet\dotnet.exe"
} else {
    "dotnet"
}

$dashboardCommand = @(
    "Set-Location '$repoRoot'",
    "`$env:DESKTOP_ORGANIZER_CONFIG_PATH = '$resolvedConfigPath'",
    "& '$dotnetPath' run --project '.\src\DesktopOrganizer.Dashboard\DesktopOrganizer.Dashboard.csproj'"
) -join "; "

$coreCommand = @(
    "Set-Location '$repoRoot'",
    "`$env:DESKTOP_ORGANIZER_CONFIG_PATH = '$resolvedConfigPath'",
    "& '$dotnetPath' run --project '.\src\DesktopOrganizer.Core\DesktopOrganizer.Core.csproj' -- $CoreMode"
) -join "; "

Start-Process powershell.exe -ArgumentList @("-NoExit", "-Command", $dashboardCommand) | Out-Null
Start-Process powershell.exe -ArgumentList @("-NoExit", "-Command", $coreCommand) | Out-Null

Write-Host "Desktop Organizer 已启动。"
Write-Host "Config: $resolvedConfigPath"
Write-Host "Core mode: $CoreMode"
