<#
Optional machine-local Archangels boot supervisor. Existing game runner owns all queue writes and checks.
No credentials are written to source, logs or config. Windows stores a supplied task password securely.
#>
[CmdletBinding()]
param(
    [ValidateSet('Install','Enable','Disable','Status','ConfigureCredentials')][string]$Action = 'Status',
    [string]$ProjectRoot,
    [string]$Python = 'C:\Python314\python.exe',
    [string]$StateDirectory = (Join-Path $env:ProgramData 'GeurtsGameForge\Archangels\Dreadvault'),
    [string]$TaskName = 'Geurts Archangels Queue - Dreadvault',
    [PSCredential]$Credential
)
$ErrorActionPreference = 'Stop'
$worker = Join-Path $PSScriptRoot 'queue_worker.py'
$configuration = Join-Path $StateDirectory 'config.json'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent().Name

function Invoke-Worker([string[]]$WorkerArguments) {
    & $Python -X utf8 $worker --config $configuration @WorkerArguments
    if ($LASTEXITCODE -ne 0) { throw 'Archangels worker operation failed; original queue/candidate preserved.' }
}

function Register-BootTask([PSCredential]$ProtectedCredential) {
    $arguments = '-X utf8 "' + $worker + '" --config "' + $configuration + '" serve'
    $taskAction = New-ScheduledTaskAction -Execute $Python -Argument $arguments -WorkingDirectory $PSScriptRoot
    $trigger = New-ScheduledTaskTrigger -AtStartup
    $settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    $description = 'User-authorized optional Archangels supervisor. Reuses the existing Dreadvault queue runner. No separate publisher or idle model calls.'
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

switch ($Action) {
    'Install' {
        if (-not $ProjectRoot) { throw 'Select the existing game project root; no queue target is guessed.' }
        if (Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue) { throw 'Task already exists. Use Enable, Disable or ConfigureCredentials; do not overwrite an unknown task.' }
        Invoke-Worker -WorkerArguments @('configure','--repo',$ProjectRoot)
        Register-BootTask $Credential
        Start-ScheduledTask -TaskName $TaskName
    }
    'Enable' { Invoke-Worker -WorkerArguments @('enable'); Enable-ScheduledTask -TaskName $TaskName | Out-Null; Start-ScheduledTask -TaskName $TaskName }
    'Disable' { Invoke-Worker -WorkerArguments @('disable'); Disable-ScheduledTask -TaskName $TaskName | Out-Null }
    'ConfigureCredentials' {
        if (-not $Credential) { $Credential = Get-Credential -UserName $identity -Message 'Windows stores this protected task credential to run before sign-in with your existing Git/Codex account. Never send it in chat.' }
        if (-not $Credential) { throw 'Credential setup canceled; existing task was preserved.' }
        Register-BootTask $Credential
        Start-ScheduledTask -TaskName $TaskName
    }
    'Status' { Invoke-Worker -WorkerArguments @('status'); Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue | Select-Object TaskName,State,@{Name='LogonType';Expression={$_.Principal.LogonType}} }
}
