# Deliberately limited to disposable GitHub-hosted test environments.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Installer)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or !$env:RUNNER_TEMP) { throw 'Run installer smoke tests on a disposable GitHub Actions runner, not your workstation.' }
if (Get-Process -Name KernHop, RustDeskHop -ErrorAction SilentlyContinue) { throw 'An instance is already running; refusing to interfere.' }
$testRoot = Join-Path $env:RUNNER_TEMP ("kernhop-install-test-" + [guid]::NewGuid().ToString('N'))
$installPath = Join-Path $testRoot 'app'
New-Item -ItemType Directory -Path $testRoot | Out-Null
$startLink = Join-Path ([Environment]::GetFolderPath('Programs')) 'KernHop.lnk'
$startupLink = Join-Path ([Environment]::GetFolderPath('Startup')) 'KernHop.lnk'
if ((Test-Path -LiteralPath $startLink) -or (Test-Path -LiteralPath $startupLink)) { throw 'Existing companion shortcuts must not be changed by smoke tests.' }
$settingsPath = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'SimultriaRustDeskCompanion\settings.json'
if (Test-Path -LiteralPath $settingsPath) { throw 'Existing settings must not be changed by smoke tests.' }
function Run-Setup([string]$Path, [string]$Arguments) {
    $process = Start-Process -FilePath $Path -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(60000)) { throw 'Installer/uninstaller did not finish within 60 seconds.' }
    if ($process.ExitCode -ne 0) { throw "Installer/uninstaller failed: $($process.ExitCode)" }
}
$installerPath = (Resolve-Path -LiteralPath $Installer).Path
Run-Setup $installerPath "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$installPath`" /TASKS=`"`" /LOG=`"$testRoot\install.log`""
if (!(Test-Path -LiteralPath $startLink)) { throw 'Start Menu shortcut missing' }
if (Test-Path -LiteralPath $startupLink) { throw 'Startup must default to off' }
$shell = New-Object -ComObject WScript.Shell
if ($shell.CreateShortcut($startLink).TargetPath -ne (Join-Path $installPath 'KernHop.exe')) { throw 'Start Menu target is wrong' }
$app = Start-Process -FilePath (Join-Path $installPath 'KernHop.exe') -ArgumentList '--verify-install' -PassThru -WindowStyle Hidden
try {
    if (!$app.WaitForExit(20000)) { throw 'Published application self-check timed out' }
    if ($app.ExitCode -ne 0) { throw "Published application self-check failed: $($app.ExitCode)" }
    if (Test-Path -LiteralPath $settingsPath) { throw 'Opening the app must not persist default settings' }
} finally {
    # Only the exact process started by this test; never RustDesk or any service.
    if (!$app.HasExited) { $app.Kill(); $app.WaitForExit() }
}
$sentinel = Join-Path $installPath 'user-owned-file.txt'
'preserve me' | Set-Content -LiteralPath $sentinel
New-Item -ItemType Directory -Path (Split-Path -Parent $settingsPath) -Force | Out-Null
'{"Profiles":[],"Targets":[]}' | Set-Content -LiteralPath $settingsPath
$originalHash = (Get-FileHash -LiteralPath $settingsPath).Hash
# Upgrade in place and opt into startup; neither operation should touch settings.
Run-Setup $installerPath "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$installPath`" /TASKS=`"startup`" /LOG=`"$testRoot\upgrade.log`""
if (!(Test-Path -LiteralPath $startupLink)) { throw 'Opt-in startup shortcut missing' }
Run-Setup (Join-Path $installPath 'unins000.exe') "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=`"$testRoot\uninstall.log`""
foreach ($removed in @((Join-Path $installPath 'KernHop.exe'), $startLink, $startupLink)) {
    if (Test-Path -LiteralPath $removed) { throw "Uninstall left an owned file: $removed" }
}
if (!(Test-Path -LiteralPath $sentinel)) { throw 'Uninstall removed user-owned data' }
if ((Get-FileHash -LiteralPath $settingsPath).Hash -ne $originalHash) { throw 'Install/upgrade/uninstall changed user settings' }
Write-Output 'PASS: install, Start Menu, startup opt-in, published EXE/form self-check, upgrade, uninstall and retained user data.'

# The app was called RustDeskHop up to 0.1.1-beta.11. Updating that real release must leave one app,
# with the same settings, startup choice and taskbar pin.
$formerUrl = 'https://github.com/Kernwerken/RustDeskHop/releases/download/v0.1.1-beta.11/RustDeskHop-v0.1.1-beta.11-win-x64-setup.exe'
$formerSha256 = 'EB27557A66E0B0E2D26EC4E4898D2C2B57B8EF7748CDDCE0E9F2A1B296B89080'
$formerSetup = Join-Path $testRoot 'former-setup.exe'
Invoke-WebRequest -Uri $formerUrl -OutFile $formerSetup
if ((Get-FileHash -LiteralPath $formerSetup).Hash -ne $formerSha256) { throw 'The former installer is not the published file.' }

$renamePath = Join-Path $testRoot 'renamed'
$formerExe = Join-Path $renamePath 'RustDeskHop.exe'
$newExe = Join-Path $renamePath 'KernHop.exe'
$programs = [Environment]::GetFolderPath('Programs')
$startup = [Environment]::GetFolderPath('Startup')
$desktop = [Environment]::GetFolderPath('Desktop')
$pins = Join-Path $env:APPDATA 'Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar'
$startupChoices = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'

Run-Setup $formerSetup "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$renamePath`" /TASKS=`"desktopicon`" /LOG=`"$testRoot\former.log`""
# A startup shortcut made by hand, not by the installer, and switched off in Windows' own settings.
# A shortcut to another copy belongs to the user and must stay.
$otherCopy = Join-Path $testRoot 'portable\RustDeskHop.exe'
New-Item -ItemType Directory -Path $pins, (Split-Path -Parent $otherCopy) -Force | Out-Null
Copy-Item -LiteralPath $formerExe -Destination $otherCopy
$links = [ordered]@{
    (Join-Path $startup 'RustDeskHop.lnk') = $formerExe
    (Join-Path $pins 'RustDeskHop.lnk') = $formerExe
    (Join-Path $desktop 'RustDeskHop portable.lnk') = $otherCopy
}
foreach ($link in $links.GetEnumerator()) {
    $shortcut = $shell.CreateShortcut($link.Key)
    $shortcut.TargetPath = $link.Value
    $shortcut.Save()
}
if (!(Test-Path -LiteralPath $startupChoices)) { New-Item -Path $startupChoices -Force | Out-Null }
$switchedOff = [byte[]](3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8)
New-ItemProperty -Path $startupChoices -Name 'RustDeskHop.lnk' -PropertyType Binary -Value $switchedOff -Force | Out-Null

$settingsDirectory = Split-Path -Parent $settingsPath
@{
    Profiles = @(@{ Id = 'office'; Name = 'Office'; ServerAddress = 'office.example:21116'; PublicKey = 'example'; ProbeHost = ''; ProbePort = 21116 })
    Targets = @(@{ Name = 'Reception'; RustDeskId = '123456789'; ProfileId = 'office' })
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $settingsPath
'{"ClientWidth":1000,"ClientHeight":500,"Maximized":false,"Left":40,"Top":40}' | Set-Content -LiteralPath (Join-Path $settingsDirectory 'window.json')
'{"Enabled":false}' | Set-Content -LiteralPath (Join-Path $settingsDirectory 'updates.json')
function Get-SettingsState { @(Get-ChildItem -LiteralPath $settingsDirectory -File -Recurse | Sort-Object FullName | ForEach-Object { "$($_.Name) $((Get-FileHash -LiteralPath $_.FullName).Hash)" }) -join "`n" }
$settingsBefore = Get-SettingsState
$upgradeArguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART"

# While the former app runs, setup must stop and leave everything as it was.
$standPath = Join-Path $testRoot 'stand'
New-Item -ItemType Directory -Path $standPath | Out-Null
$running = Start-Process -FilePath $formerExe -ArgumentList '--test-stand', "`"$standPath`"" -PassThru
try {
    Start-Sleep -Seconds 5
    if ($running.HasExited) { throw 'The former app did not keep running, so this check proves nothing.' }
    $refused = $false
    try { Run-Setup $installerPath "$upgradeArguments /LOG=`"$testRoot\refused.log`"" } catch { $refused = $_.Exception.Message -like 'Installer/uninstaller failed*' }
    if (!$refused) { throw 'Setup must stop while the former app is running' }
    if (Test-Path -LiteralPath $newExe) { throw 'A refused setup left a second app' }
} finally {
    if (!$running.HasExited) { $running.Kill(); $running.WaitForExit() }
}

# No folder and no tasks given: the same installation is found and its choices are kept.
Run-Setup $installerPath "$upgradeArguments /LOG=`"$testRoot\rename.log`""
foreach ($gone in @($formerExe, (Join-Path $programs 'RustDeskHop.lnk'), (Join-Path $startup 'RustDeskHop.lnk'), (Join-Path $desktop 'RustDeskHop.lnk'))) {
    if (Test-Path -LiteralPath $gone) { throw "The former app left something behind: $gone" }
}
if (Get-ChildItem -LiteralPath (Join-Path $renamePath 'Assets') -Filter 'RustDeskHop*') { throw 'Former artwork was left behind' }
foreach ($link in @((Join-Path $programs 'KernHop.lnk'), (Join-Path $startup 'KernHop.lnk'), (Join-Path $desktop 'KernHop.lnk'), (Join-Path $pins 'RustDeskHop.lnk'))) {
    if (!(Test-Path -LiteralPath $link)) { throw "Missing shortcut: $link" }
    if ($shell.CreateShortcut($link).TargetPath -ne $newExe) { throw "Shortcut opens something else: $link" }
}
if ($shell.CreateShortcut((Join-Path $desktop 'RustDeskHop portable.lnk')).TargetPath -ne $otherCopy) { throw 'A shortcut to another copy was changed' }
$choices = Get-ItemProperty -Path $startupChoices
if ($choices.PSObject.Properties.Name -contains 'RustDeskHop.lnk') { throw 'The former startup choice was left behind' }
if (($choices.'KernHop.lnk' -join ' ') -ne ($switchedOff -join ' ')) { throw 'Startup that was switched off in Windows did not stay off' }
$registered = @(Get-ItemProperty -Path $uninstallKey | Where-Object { $_.PSObject.Properties.Name -contains 'DisplayName' -and $_.DisplayName -match 'KernHop|RustDeskHop' })
if ($registered.Count -ne 1 -or $registered[0].DisplayName -notlike 'KernHop*') { throw "Windows must list one app, found: $($registered.DisplayName -join ', ')" }
$check = Start-Process -FilePath $newExe -ArgumentList '--verify-install' -PassThru -WindowStyle Hidden
if (!$check.WaitForExit(20000) -or $check.ExitCode -ne 0) { throw 'The updated app does not open' }
if ((Get-SettingsState) -ne $settingsBefore) { throw 'The rename changed saved settings' }

Run-Setup (Join-Path $renamePath 'unins000.exe') "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=`"$testRoot\rename-uninstall.log`""
foreach ($removed in @($newExe, (Join-Path $programs 'KernHop.lnk'), (Join-Path $startup 'KernHop.lnk'), (Join-Path $desktop 'KernHop.lnk'))) {
    if (Test-Path -LiteralPath $removed) { throw "Uninstall left an owned file: $removed" }
}
if ((Get-SettingsState) -ne $settingsBefore) { throw 'Uninstall after the rename changed saved settings' }
Write-Output 'PASS: RustDeskHop 0.1.1-beta.11 became one KernHop, with settings, startup choice, shortcuts and taskbar pin kept.'
