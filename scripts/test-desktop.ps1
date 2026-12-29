$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
if (!('DesktopTestKeys' -as [type])) {
    Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class DesktopTestKeys {
    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    public static extern bool PostMessage(IntPtr window, uint message, IntPtr key, IntPtr flags);
}
'@
}

function Wait-DesktopControl($Window, [string]$Id, [string]$NamePattern = '.') {
    $condition = [Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::AutomationIdProperty, $Id)
    for ($attempt = 0; $attempt -lt 50; $attempt++) {
        $control = $Window.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
        if ($control -and $control.Current.IsEnabled -and $control.Current.Name -match $NamePattern) { return $control }
        Start-Sleep -Milliseconds 100
    }
    throw "Missing control or wrong label: $Id ($NamePattern)"
}

function Invoke-DesktopButton($Window, [string]$Id) {
    $button = Wait-DesktopControl $Window $Id
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Test-ManualGame($Window, [string]$Directory) {
    $path = Join-Path $Directory 'Game Vault Sample.exe'
    Set-Content -LiteralPath $path -Value 'synthetic fixture'
    Invoke-DesktopButton $Window BeginAdd
    Invoke-DesktopButton $Window SaveGame
    Wait-DesktopControl $Window AddError 'game' | Out-Null
    foreach ($attempt in 1,2) {
        if ($attempt -eq 2) { Invoke-DesktopButton $Window BeginAdd }
        $nameBox = Wait-DesktopControl $Window GameName
        $pathBox = Wait-DesktopControl $Window GamePath
        $nameBox.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('Orchid Valley')
        $pathBox.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($path)
        Invoke-DesktopButton $Window SaveGame
        if ($attempt -eq 1) {
            Wait-DesktopControl $Window GameTitle '^Orchid Valley$' | Out-Null
        } else {
            Wait-DesktopControl $Window AddError 'th.*vi.n' | Out-Null
            Invoke-DesktopButton $Window CancelEdit
        }
        Wait-DesktopControl $Window LibraryCount '^1 game$' | Out-Null
    }
    Wait-DesktopControl $Window ToggleFavorite '^Th.m Orchid Valley ' | Out-Null
    Invoke-DesktopButton $Window ToggleFavorite
    Wait-DesktopControl $Window ToggleFavorite '^B. Orchid Valley ' | Out-Null
    foreach ($action in 'CancelEdit','SaveGame') {
        Invoke-DesktopButton $Window EditGame
        $nameField = (Wait-DesktopControl $Window GameName).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
        $pathField = (Wait-DesktopControl $Window GamePath).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
        if ($nameField.Current.Value -ne 'Orchid Valley' -or $pathField.Current.Value -ne $path) {
            throw 'Edit form did not preserve the original entry'
        }
        $nameField.SetValue('Orchid Valley II')
        if ($action -eq 'SaveGame') {
            (Wait-DesktopControl $Window ArtworkEditor).GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
            $image = Join-Path $Directory 'test cover.png'
            Set-Content -LiteralPath $image -Value 'invalid image'
            (Wait-DesktopControl $Window CoverPath '').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($image)
            Invoke-DesktopButton $Window SaveGame
            Wait-DesktopControl $Window AddError 'PNG' | Out-Null
            Add-Type -AssemblyName System.Drawing
            $bitmap = [Drawing.Bitmap]::new(20, 24)
            try { $bitmap.Save($image, [Drawing.Imaging.ImageFormat]::Png) } finally { $bitmap.Dispose() }
            foreach ($field in 'BannerPath','LogoPath') {
                (Wait-DesktopControl $Window $field '').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($image)
            }
        }
        Invoke-DesktopButton $Window $action
        $expected = if ($action -eq 'CancelEdit') { '^Orchid Valley$' } else { '^Orchid Valley II$' }
        Wait-DesktopControl $Window GameTitle $expected | Out-Null
        Wait-DesktopControl $Window LibraryCount '^1 game$' | Out-Null
    }
    Invoke-DesktopButton $Window RemoveGame
    Wait-DesktopControl $Window RemovePrompt 'Orchid Valley II' | Out-Null
    Invoke-DesktopButton $Window CancelRemove
    Wait-DesktopControl $Window GameTitle '^Orchid Valley II$' | Out-Null
    if ((Get-Content -LiteralPath $path) -ne 'synthetic fixture') { throw 'Fixture changed' }
}

function Select-DesktopOption($Window, [string]$Id, [string]$Pattern) {
    $combo = Wait-DesktopControl $Window $Id ''
    $popup = $combo.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
    $popup.Expand()
    try {
        $condition = [Windows.Automation.PropertyCondition]::new(
            [Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ListItem)
        foreach ($item in $combo.FindAll([Windows.Automation.TreeScope]::Descendants, $condition)) {
            if ($item.Current.Name -match $Pattern) {
                $item.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
                return
            }
        }
        throw "Missing option $Pattern in $Id"
    } finally {
        $popup.Collapse()
    }
}

function Test-LibrarySearch($Window, [string]$Directory) {
    $search = (Wait-DesktopControl $Window LibrarySearch 'T.m game theo t.n').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
    $search.SetValue('  riVER  ')
    Wait-DesktopControl $Window NoSearchResults 'Kh.ng t.m th.y game' | Out-Null
    Wait-DesktopControl $Window SearchResultCount '^0 k.t qu.$' | Out-Null
    $path = Join-Path $Directory 'River.exe'
    Set-Content -LiteralPath $path -Value 'second fixture'
    Invoke-DesktopButton $Window BeginAdd
    (Wait-DesktopControl $Window GameName).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('Silver River')
    (Wait-DesktopControl $Window Platform '').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('Steam')
    (Wait-DesktopControl $Window GenreText '').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('Adventure, RPG')
    (Wait-DesktopControl $Window CollectionText '').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('Weekend, Co-op')
    Select-DesktopOption $Window Status '^.ang ch.i$'
    (Wait-DesktopControl $Window GamePath).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($path)
    Invoke-DesktopButton $Window SaveGame
    Wait-DesktopControl $Window LibraryCount '^2 game$' | Out-Null
    Wait-DesktopControl $Window SearchResultCount '^1 k.t qu.$' | Out-Null
    Wait-DesktopControl $Window GameTitle '^Silver River$' | Out-Null
    $favorites = (Wait-DesktopControl $Window FavoritesOnly).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
    $favorites.Toggle()
    Wait-DesktopControl $Window NoSearchResults | Out-Null
    $favorites.Toggle()
    Wait-DesktopControl $Window GameTitle '^Silver River$' | Out-Null
    Select-DesktopOption $Window FilterPlatform '^Steam$'
    Select-DesktopOption $Window FilterGenre '^RPG$'
    Select-DesktopOption $Window FilterCollection '^Weekend$'
    Select-DesktopOption $Window FilterStatus '^Ch.a ch.i$'
    Wait-DesktopControl $Window NoSearchResults | Out-Null
    Select-DesktopOption $Window FilterStatus '^.ang ch.i$'
    Wait-DesktopControl $Window GameTitle '^Silver River$' | Out-Null
    Invoke-DesktopButton $Window LibrarySearchClear
    Wait-DesktopControl $Window SearchResultCount '^1 k.t qu.$' | Out-Null
    Wait-DesktopControl $Window GameTitle '^Silver River$' | Out-Null
    $search.SetValue('river')
    Invoke-DesktopButton $Window EditGame
    (Wait-DesktopControl $Window GameName).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('Silver Lake')
    Invoke-DesktopButton $Window SaveGame
    Wait-DesktopControl $Window NoSearchResults | Out-Null
    $search.SetValue('LAKE')
    Wait-DesktopControl $Window GameTitle '^Silver Lake$' | Out-Null
    Invoke-DesktopButton $Window RemoveGame
    Wait-DesktopControl $Window RemovePrompt 'Silver Lake' | Out-Null
    Invoke-DesktopButton $Window ConfirmRemove
    Wait-DesktopControl $Window LibraryCount '^1 game$' | Out-Null
    Wait-DesktopControl $Window NoSearchResults | Out-Null
    Invoke-DesktopButton $Window LibrarySearchClear
    Wait-DesktopControl $Window NoSearchResults | Out-Null
    Invoke-DesktopButton $Window ClearFilters
    Wait-DesktopControl $Window GameTitle '^Orchid Valley II$' | Out-Null
    if ($search.Current.Value -ne '' -or (Get-Content -LiteralPath $path) -ne 'second fixture') {
        throw 'Search was not cleared or the second fixture changed'
    }
}

function Test-SteamScan($Window, [string]$Directory) {
    $steam = Join-Path $Directory 'Steam Fixture'
    $apps = Join-Path $steam 'steamapps'
    $folder = New-Item -ItemType Directory -Path (Join-Path $apps 'common/Meadow/Game') -Force
    $exe = Join-Path $folder.FullName 'nightreign.exe'
    Set-Content -LiteralPath $exe -Value 'fixture'
    Set-Content -LiteralPath (Join-Path $folder.FullName 'launcher.exe') -Value 'launcher'
    Set-Content -LiteralPath (Join-Path $apps 'appmanifest_2622380.acf') -Encoding UTF8 -Value '"AppState" { "appid" "2622380" "name" "Meadow" "installdir" "Meadow" }'
    $panel = (Wait-DesktopControl $Window ScanPanel).GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
    $panel.Expand()
    (Wait-DesktopControl $Window SteamRoot '').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($steam)
    foreach ($added in 1,0) {
        Invoke-DesktopButton $Window ScanSteam
        Wait-DesktopControl $Window ScanMessage "th.m $added," | Out-Null
        Wait-DesktopControl $Window LibraryCount '^1 game$' | Out-Null
        Wait-DesktopControl $Window GameTitle '^Meadow$' | Out-Null
    }
    $panel.Collapse()
    Invoke-DesktopButton $Window RemoveGame
    Wait-DesktopControl $Window RemovePrompt 'Meadow' | Out-Null
    Invoke-DesktopButton $Window ConfirmRemove
    Wait-DesktopControl $Window EmptyLibrary | Out-Null
    if ((Get-Content -LiteralPath $exe) -ne 'fixture') { throw 'Scanned game was modified' }
}

function Test-DesktopStartup([string]$Directory, [int]$ExpectedExitCode, [string]$ExpectedError,
    [ValidateSet('Navigate','Locked','Reset','Reopen','Removed')][string]$Scenario = 'Reopen') {
    $start = [Diagnostics.ProcessStartInfo]::new((Join-Path $Directory 'GameVault.Desktop.exe'))
    $start.UseShellExecute = $false
    $start.EnvironmentVariables['GameVault__DataDirectory'] = Join-Path $Directory 'test data'
    $process = [Diagnostics.Process]::Start($start)
    try {
        $timer = [Diagnostics.Stopwatch]::StartNew()
        do {
            Start-Sleep -Milliseconds 100
            $process.Refresh()
            if ($process.HasExited) { throw "Early exit: $($process.ExitCode)" }
            if ($timer.Elapsed.TotalSeconds -gt 15) { throw 'Window did not open' }
        } until ($process.MainWindowHandle -ne 0)

        $window = [Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
        if ($window.Current.Name -ne 'GameVault') { throw 'Unexpected window title' }
        if ($ExpectedExitCode -eq 0) {
            if ($window.Current.ClassName -ne 'Window') { throw 'Expected the WPF main window' }
            if ($Scenario -eq 'Navigate') {
                $homeTitle = (Wait-DesktopControl $window PageTitle).Current.Name
                foreach ($id in 'Library','Mods','Profiles','Saves','Builds','Stats','Downloads','Activity','Settings') {
                    $item = Wait-DesktopControl $window $id
                    $item.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
                    Wait-DesktopControl $window PageTitle ([regex]::Escape($item.Current.Name)) | Out-Null
                    if ($id -eq 'Library') {
                        Wait-DesktopControl $window EmptyLibrary | Out-Null
                        Wait-DesktopControl $window LibraryCount '^0 game$' | Out-Null
                        Test-SteamScan $window $Directory
                        Test-ManualGame $window $Directory
                        Test-LibrarySearch $window $Directory
                    } else {
                        Wait-DesktopControl $window SectionDescription | Out-Null
                    }
                }
                if (![DesktopTestKeys]::PostMessage($process.MainWindowHandle, 0x100, [IntPtr]0x1B, [IntPtr]1)) {
                    throw 'Could not send Escape'
                }
                Wait-DesktopControl $window PageTitle ([regex]::Escape($homeTitle)) | Out-Null
                foreach ($id in 'Library','Saves','Settings') {
                    $shortcut = Wait-DesktopControl $window "Open$id"
                    $shortcut.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
                    Wait-DesktopControl $window PageTitle ([regex]::Escape($shortcut.Current.Name)) | Out-Null
                    $back = Wait-DesktopControl $window BackHome
                    $back.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
                    Wait-DesktopControl $window PageTitle ([regex]::Escape($homeTitle)) | Out-Null
                }
                $toggle = Wait-DesktopControl $window ThemeToggle 's.ng$'
                $toggle.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
                Wait-DesktopControl $window ThemeToggle 't.i$' | Out-Null
            } elseif ($Scenario -in 'Locked','Reset') {
                $settings = Wait-DesktopControl $window OpenSettings
                $settings.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
                $button = Wait-DesktopControl $window SettingsTheme 't.i$'
                if ($Scenario -eq 'Locked') {
                    $path = Join-Path $Directory 'test data/Database/gamevault.db'
                    $lock = [IO.File]::Open($path, 'Open', 'ReadWrite', 'None')
                    try {
                        $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
                        Wait-DesktopControl $window SettingsError 'th.*l.i' | Out-Null
                        Wait-DesktopControl $window ThemeToggle 't.i$' | Out-Null
                        $library = Wait-DesktopControl $window Library
                        $library.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
                        Invoke-DesktopButton $window ToggleFavorite
                        Wait-DesktopControl $window FavoriteError 'th.*l.i' | Out-Null
                        Wait-DesktopControl $window ToggleFavorite '^B. Orchid Valley II ' | Out-Null
                    } finally {
                        $lock.Dispose()
                    }
                } else {
                    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
                    Wait-DesktopControl $window ThemeToggle 's.ng$' | Out-Null
                }
            } else {
                Wait-DesktopControl $window ThemeToggle 's.ng$' | Out-Null
                Invoke-DesktopButton $window OpenLibrary
                if ($Scenario -eq 'Reopen') {
                    Wait-DesktopControl $window GameTitle '^Orchid Valley II$' | Out-Null
                    Wait-DesktopControl $window LibraryCount '^1 game$' | Out-Null
                    Wait-DesktopControl $window ToggleFavorite '^B. Orchid Valley II ' | Out-Null
                    (Wait-DesktopControl $window FavoritesOnly).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle()
                    Wait-DesktopControl $window SearchResultCount '^1 k.t qu.$' | Out-Null
                    Invoke-DesktopButton $window ToggleFavorite
                    Wait-DesktopControl $window NoSearchResults | Out-Null
                    Invoke-DesktopButton $window ClearFilters
                    Wait-DesktopControl $window ToggleFavorite '^Th.m Orchid Valley II ' | Out-Null
                    Invoke-DesktopButton $window RemoveGame
                    Wait-DesktopControl $window RemovePrompt 'Orchid Valley II' | Out-Null
                    Invoke-DesktopButton $window ConfirmRemove
                }
                Wait-DesktopControl $window EmptyLibrary | Out-Null
                Wait-DesktopControl $window LibraryCount '^0 game$' | Out-Null
                if ((Get-Content -LiteralPath (Join-Path $Directory 'Game Vault Sample.exe')) -ne 'synthetic fixture') {
                    throw 'Removal changed the fixture'
                }
            }
            if ($Scenario -eq 'Navigate') {
                # WM_SYSKEYDOWN, VK_F4 with the Alt context bit, targeted only at the test window.
                if (![DesktopTestKeys]::PostMessage($process.MainWindowHandle, 0x104, [IntPtr]0x73, [IntPtr]0x20000001)) {
                    throw 'Could not send Alt+F4'
                }
            } elseif (!$process.CloseMainWindow()) {
                throw "Window refused close in $Scenario"
            }
        } else {
            $labels = $window.FindAll([Windows.Automation.TreeScope]::Descendants,
                [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }
            if ($window.Current.ClassName -ne '#32770' -or !($labels -match "(?s)GameVault.*$ExpectedError")) {
                throw "Expected $ExpectedError dialog"
            }
            if (!$process.CloseMainWindow()) { throw 'Dialog refused close' }
        }
        if (!$process.WaitForExit(10000)) { throw "Desktop did not stop in $Scenario $ExpectedError" }
        if ($process.ExitCode -ne $ExpectedExitCode) { throw "Unexpected exit: $($process.ExitCode)" }
        Write-Output "Desktop check passed: $Scenario $ExpectedError (exit $ExpectedExitCode)"
    } finally {
        if (!$process.HasExited) {
            $process.Kill()
            $process.WaitForExit()
        }
        $process.Dispose()
    }
}

$output = (Resolve-Path (Join-Path $PSScriptRoot '../src/GameVault.Desktop/bin/Release/net10.0-windows')).Path
$copy = Join-Path ([IO.Path]::GetTempPath()) ("GameVault-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $copy | Out-Null
try {
    Copy-Item -Path "$output/*" -Destination $copy -Recurse
    Test-DesktopStartup $copy 0 -Scenario Navigate
    $database = Join-Path $copy 'test data/Database/gamevault.db'
    if ((Get-Item -LiteralPath $database).Length -eq 0) { throw 'Empty database' }
    Test-DesktopStartup $copy 0 -Scenario Locked
    Test-DesktopStartup $copy 0 -Scenario Reset
    Test-DesktopStartup $copy 0 -Scenario Reopen
    Test-DesktopStartup $copy 0 -Scenario Removed
    Set-Content -LiteralPath $database -Value 'invalid database' -Encoding UTF8
    Test-DesktopStartup $copy 1 'SqliteException'
    Set-Content -LiteralPath (Join-Path $copy 'appsettings.json') -Value '{' -Encoding UTF8
    Test-DesktopStartup $copy 1 'InvalidDataException'
    $log = (Get-Content -Path "$copy/test data/Logs/*.log") -join "`n"
    foreach ($entry in 'Ready','Shutdown','Settings SqliteException','SetFavorite SqliteException','Database SqliteException','Startup InvalidDataException') {
        if (!$log.Contains($entry)) { throw "Missing log entry: $entry" }
    }
    if ($log.Contains($copy) -or $log.Contains('invalid database') -or $log.Contains('Orchid Valley')) {
        throw 'Private diagnostic data'
    }
} finally {
    if ((Split-Path $copy -Parent) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and
        (Split-Path $copy -Leaf) -match '^GameVault-[a-f0-9-]{36}$') {
        Remove-Item -LiteralPath $copy -Recurse -Force
    }
}
