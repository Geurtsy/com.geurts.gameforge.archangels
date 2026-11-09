<# Maintainer-only portable export using the real previously compiled C# renderer and actual dependencies. No Unity API calls or stub implementation. #>
param([Parameter(Mandatory=$true)][string]$CompiledFixtureRoot)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath (Join-Path $CompiledFixtureRoot 'ArchangelsDisposableValidation.marker'))) { throw 'Select the explicitly marked disposable Archangels validation fixture.' }
$root = Split-Path $PSScriptRoot
$renderer = Join-Path $CompiledFixtureRoot 'Evidence\ArchangelsCandidate.dll'
if (-not (Test-Path -LiteralPath $renderer)) { throw 'Compile the current owning source first; Evidence/ArchangelsCandidate.dll is required. Native UI/dependency acceptance remains separate.' }
$assemblies = @(
    'C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Data\Managed\UnityEngine\UnityEngine.CoreModule.dll',
    (Join-Path $CompiledFixtureRoot 'Library\ScriptAssemblies\Geurts.GameForge.God.dll'),
    (Join-Path $CompiledFixtureRoot 'Assets\Plugins\Sirenix\Assemblies\Sirenix.OdinInspector.Attributes.dll'),
    $renderer
)
foreach ($assembly in $assemblies) { [Reflection.Assembly]::LoadFrom($assembly) | Out-Null }
$settings = [Geurts.GameForge.Archangels.Editor.ArchangelsSettings]::new()
$definitions = Join-Path $root 'RoleDefinitions~'
$common = [IO.File]::ReadAllText((Join-Path $definitions 'Common.md'))
$verification = Join-Path $CompiledFixtureRoot 'Evidence\GeneratedCurrent'
[IO.Directory]::CreateDirectory($verification) | Out-Null
foreach ($role in $settings.roles) {
    $folder = if ($role.identifier -eq 'gitflow_queue_steward') { 'ReadyToUse~\Optional' } else { 'ReadyToUse~\.codex\agents' }
    $destination = Join-Path (Join-Path $root $folder) ('geurts_' + $role.identifier + '.toml')
    $content = [Geurts.GameForge.Archangels.Editor.ArchangelsAgentGenerator]::Render($settings,$role,$common,[IO.File]::ReadAllText((Join-Path $definitions ($role.identifier + '.md'))))
    [IO.Directory]::CreateDirectory((Split-Path $destination)) | Out-Null
    [IO.File]::WriteAllText($destination,$content,[Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $verification ('geurts_' + $role.identifier + '.toml')),$content,[Text.UTF8Encoding]::new($false))
}
$settings.projectName = "Quotes `"`"`" and C:\game`nline"
$settings.projectRules = 'TOML \"""' + "`nname = `"injected`"" + [char]0 + [char]9 + [char]::ConvertFromUtf32(0x1F600)
$escaped = [Geurts.GameForge.Archangels.Editor.ArchangelsAgentGenerator]::Render($settings,$settings.roles[0],$common,'role instructions')
[IO.File]::WriteAllText((Join-Path $verification 'escaping.toml'),$escaped,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText((Join-Path $verification 'expected-rules.txt'),$settings.projectRules,[Text.UTF8Encoding]::new($false))
@{rendererAssembly=$assemblies[-1]; rendererSha256=(Get-FileHash -LiteralPath $assemblies[-1] -Algorithm SHA256).Hash; scope='Actual compiled Render method only, using current role text; no native UI or full changed-source compile claim.'} | ConvertTo-Json
