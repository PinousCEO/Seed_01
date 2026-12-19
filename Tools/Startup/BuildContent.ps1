# Batch entry point for the Addressables catalog and asset bundles only.
[CmdletBinding()]
param(
    [string] $Unity,
    [string] $Target,
    [ValidateSet('Current','Local','Preview','Remote')]
    [string] $Mode = 'Current',
    [string] $Origin,
    [switch] $ValidateOnly
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath "$PSScriptRoot/../../Codex_01").Path
if (!$Unity) {
    $line = Get-Content -LiteralPath "$project/ProjectSettings/ProjectVersion.txt" -First 1
    $version = ($line -split ' ')[1]
    $Unity = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe"
}
if (!(Test-Path -LiteralPath $Unity -PathType Leaf)) { throw "Provide the Unity Editor executable with -Unity. Missing $Unity" }
if (Test-Path -LiteralPath "$project/Temp/UnityLockfile") {
    throw "Project open in Unity. Use Seven Bells > Addressables in the Editor or close this project first."
}
if ($Origin -and ($Mode -ne 'Remote' -or $ValidateOnly)) { throw 'Use -Origin only with -Mode Remote.' }
if ($Mode -eq 'Remote' -and !$ValidateOnly) {
    if (!$Origin) { $Origin = $env:SB_CONTENT_ORIGIN }
    if (!$Origin -or $Origin -notmatch '^https://[^?#@\s]+$') { throw 'Supply -Origin with a public HTTPS prefix (no keys or query parameters).' }
}
$method = if ($ValidateOnly) { 'Validate' } else { "Build$Mode" }
$marker = if ($ValidateOnly) { 'CONTENT validated ' } else { 'CONTENT built ' }
$logs = [IO.Directory]::CreateDirectory("$project/Logs")
$log = Join-Path $logs.FullName ("Content-" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '.log')
$arguments = @('-batchmode','-nographics','-quit','-projectPath', ('"{0}"' -f $project),
    '-executeMethod', "SevenBells.Editor.ContentBuild.$method", '-logFile', ('"{0}"' -f $log))
if ($Target) { $arguments += @('-buildTarget', $Target) }
Write-Output "Content log $log"
$previousOrigin = $env:SB_CONTENT_ORIGIN
try {
    if ($Origin) { $env:SB_CONTENT_ORIGIN = $Origin }
    $process = Start-Process -FilePath $Unity -ArgumentList $arguments -PassThru -WindowStyle Hidden -Wait
} finally {
    $env:SB_CONTENT_ORIGIN = $previousOrigin
}
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch $marker -Quiet)) {
    throw "Unity content command failed. See $log"
}
Select-String -LiteralPath $log -Pattern '^CONTENT ' | ForEach-Object { $_.Line }
