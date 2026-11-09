<#
Optional machine-local Archangels boot supervisor. Existing game runner owns all queue writes and checks.
No credentials are written to source, logs or config. Windows stores a supplied task password securely.
#>
[CmdletBinding()]
param(
    [ValidateSet('Install','Update','Enable','Disable','Status','ConfigureCredentials')][string]$Action = 'Status',
    [string]$ProjectRoot,
    [string]$Python,
    [string]$StateDirectory,
    [string]$TaskName,
    [PSCredential]$Credential
)
$ErrorActionPreference = 'Stop'
if (-not $Python) {
    $candidates = @((Join-Path $env:USERPROFILE '.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe'),'C:\Python314\python.exe')
    foreach ($candidate in $candidates) { if (Test-Path -LiteralPath $candidate -PathType Leaf) { $Python=$candidate; break } }
    if (-not $Python) { throw 'Select an existing supported Python executable with -Python. No interpreter is automatically installed.' }
}
if (-not $ProjectRoot -and (-not $StateDirectory -or -not $TaskName)) { throw 'Supply the existing project root, or both exact machine state directory and task name.' }
if ($ProjectRoot) {
    $projectLeaf = Split-Path -Leaf ([IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\','/'))
    if ($projectLeaf -notmatch '^[A-Za-z0-9][A-Za-z0-9 _.-]{0,59}$') { throw 'Use explicit StateDirectory/TaskName for this unusual project folder name.' }
    if (-not $StateDirectory) { $StateDirectory = Join-Path $env:ProgramData ('GeurtsGameForge\Archangels\' + $projectLeaf) }
    if (-not $TaskName) { $TaskName = 'Geurts Archangels Queue - ' + $projectLeaf }
}
$StateDirectory = [IO.Path]::GetFullPath($StateDirectory)
$worker = Join-Path $PSScriptRoot 'queue_worker.py'
$configuration = Join-Path $StateDirectory 'config.json'
$deployedWorker = Join-Path $StateDirectory 'worker\queue_worker.py'
if ($deployedWorker.Length -gt 220) { throw ('Choose a shorter machine state path; reserve temporary names below 260 characters: ' + $deployedWorker) }
for ($ownedPath=[IO.DirectoryInfo]::new($StateDirectory); $ownedPath; $ownedPath=$ownedPath.Parent) {
    if ($ownedPath.Exists -and ($ownedPath.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Linked machine state directory preserved.' }
}
if ((Test-Path -LiteralPath $configuration) -and $ProjectRoot) {
    $existingConfiguration = Get-Content -Raw -LiteralPath $configuration | ConvertFrom-Json
    if (-not [string]::Equals([IO.Path]::GetFullPath($existingConfiguration.repo),[IO.Path]::GetFullPath($ProjectRoot),[StringComparison]::OrdinalIgnoreCase)) { throw 'Existing machine configuration belongs to another project; it and its task were preserved. Select the exact owning scope.' }
}
$identity = [Security.Principal.WindowsIdentity]::GetCurrent().Name

function Invoke-Worker([string[]]$WorkerArguments) {
    & $Python -X utf8 $worker --config $configuration @WorkerArguments
    if ($LASTEXITCODE -ne 0) { throw 'Archangels worker operation failed; original queue/candidate preserved.' }
}

function Register-BootTask([PSCredential]$ProtectedCredential) {
    $arguments = '-X utf8 "' + $deployedWorker + '" --config "' + $configuration + '" serve'
    $taskAction = New-ScheduledTaskAction -Execute $Python -Argument $arguments -WorkingDirectory (Split-Path $deployedWorker)
    $trigger = New-ScheduledTaskTrigger -AtStartup
    $settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    $description = 'User-authorized optional Archangels supervisor. Reuses the configured game queue runner. No separate publisher or idle model calls.'
    if ($ProtectedCredential) {
        $user = $ProtectedCredential.UserName
        if ($user -ne $identity) { throw 'Use the current operator account for its existing Git/Codex authorizations. No credentials were retained.' }
        $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($ProtectedCredential.Password)
        try {
            $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
            Register-ScheduledTask -TaskName $TaskName -Action $taskAction -Trigger $trigger -Settings $settings -Description $description -User $user -Password $password -RunLevel Highest -Force | Out-Null
        } finally {
            $password = $null
            [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
        }
        $value = Get-Content -Raw -LiteralPath $configuration | ConvertFrom-Json
        $value.startupAuthentication = 'windows_task_password_protected'
        $value | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $configuration -Encoding utf8
    } else {
        $principal = New-ScheduledTaskPrincipal -UserId $identity -LogonType S4U -RunLevel Highest
        Register-ScheduledTask -TaskName $TaskName -Action $taskAction -Trigger $trigger -Settings $settings -Description $description -Principal $principal -Force | Out-Null
    }
}

function Deploy-Worker {
    $deployment = Join-Path $StateDirectory 'deployment.json'
    if (Test-Path -LiteralPath $deployedWorker) {
        if (-not (Test-Path -LiteralPath $deployment)) { throw 'Existing unowned deployed worker preserved.' }
        $saved = Get-Content -Raw -LiteralPath $deployment | ConvertFrom-Json
        if ((Get-FileHash -LiteralPath $deployedWorker -Algorithm SHA256).Hash -ne $saved.sha256) { throw 'Modified deployed worker preserved; review its exact changes before replacing it.' }
    }
    $folder = Split-Path $deployedWorker
    for ($directory=[IO.DirectoryInfo]::new($folder); $directory; $directory=$directory.Parent) {
        if ($directory.Exists -and ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Linked deployment directory preserved.' }
    }
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
    Copy-Item -LiteralPath $worker -Destination $deployedWorker
    $sourceHash = (Get-FileHash -LiteralPath $worker -Algorithm SHA256).Hash
    if ((Get-FileHash -LiteralPath $deployedWorker -Algorithm SHA256).Hash -ne $sourceHash) { throw 'Deployed worker verification failed.' }
    @{formatVersion=1; source=$worker; sha256=$sourceHash; deployedUtc=[DateTime]::UtcNow.ToString('o'); automaticUpdates=$false} | ConvertTo-Json | Set-Content -LiteralPath $deployment -Encoding utf8
}

try { switch ($Action) {
    'Install' {
        if (-not $ProjectRoot) { throw 'Select the existing game project root; no queue target is guessed.' }
        if (Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue) { throw 'Task already exists. Use Enable, Disable or ConfigureCredentials; do not overwrite an unknown task.' }
        Invoke-Worker -WorkerArguments @('configure','--repo',$ProjectRoot)
        Deploy-Worker
        Register-BootTask $Credential
        Start-ScheduledTask -TaskName $TaskName
    }
    'Update' {
        $task = Get-ScheduledTask -TaskName $TaskName
        if ($task.Description -notlike 'User-authorized optional Archangels supervisor.*') { throw 'Existing task ownership is unknown; preserved.' }
        Invoke-Worker -WorkerArguments @('disable')
        $deadline=[DateTime]::UtcNow.AddSeconds(45)
        while ((Get-ScheduledTask -TaskName $TaskName).State -eq 'Running') {
            if ([DateTime]::UtcNow -gt $deadline) { throw 'Existing supervisor has not exited; no forced stop was applied.' }
            Start-Sleep -Milliseconds 500
        }
        Invoke-Worker -WorkerArguments @('configure','--repo',$ProjectRoot)
        Deploy-Worker
        $arguments = '-X utf8 "' + $deployedWorker + '" --config "' + $configuration + '" serve'
        Set-ScheduledTask -TaskName $TaskName -Action (New-ScheduledTaskAction -Execute $Python -Argument $arguments -WorkingDirectory (Split-Path $deployedWorker)) | Out-Null
        Enable-ScheduledTask -TaskName $TaskName | Out-Null
        Start-ScheduledTask -TaskName $TaskName
    }
    'Enable' { Invoke-Worker -WorkerArguments @('enable'); Enable-ScheduledTask -TaskName $TaskName | Out-Null; Start-ScheduledTask -TaskName $TaskName }
    'Disable' { Invoke-Worker -WorkerArguments @('disable'); Disable-ScheduledTask -TaskName $TaskName | Out-Null }
    'ConfigureCredentials' {
        $task = Get-ScheduledTask -TaskName $TaskName
        if ($task.Description -notlike 'User-authorized optional Archangels supervisor.*') { throw 'Existing task ownership is unknown; preserved.' }
        if (-not $Credential) { $Credential = Get-Credential -UserName $identity -Message 'Windows stores this protected task credential to run before sign-in with your existing Git/Codex account. Never send it in chat.' }
        if (-not $Credential) { throw 'Credential setup canceled; existing task was preserved.' }
        Register-BootTask $Credential
        Start-ScheduledTask -TaskName $TaskName
    }
    'Status' { Invoke-Worker -WorkerArguments @('status'); Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue | Select-Object TaskName,State,@{Name='LogonType';Expression={$_.Principal.LogonType}} }
} }
catch {
    if ($Action -ne 'Status' -and (Test-Path -LiteralPath $StateDirectory -PathType Container)) {
        @{status='failed'; action=$Action; detail=$_.Exception.Message; observedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $StateDirectory 'setup-result.json') -Encoding utf8
    }
    throw
}
if ($Action -ne 'Status') {
    @{status='completed'; action=$Action; observedUtc=[DateTime]::UtcNow.ToString('o'); note='Completion refers to the setup action; inspect actual task/worker/processor status separately.'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $StateDirectory 'setup-result.json') -Encoding utf8
}
