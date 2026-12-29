Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$iniPath = Join-Path $base 'Art-of-Balance.ini'
$legacyIniPath = Join-Path $base 'Aob-Audio-Update.ini'
$exePath = Join-Path $base 'Art-of-Balance.exe'
$codePath = Join-Path $base 'Art-of-Balance_code.dll'
$dataPath = Join-Path $base 'Art-of-Balance_data'
if (-not (Test-Path -LiteralPath $iniPath) -and (Test-Path -LiteralPath $legacyIniPath)) {
  Copy-Item -LiteralPath $legacyIniPath -Destination $iniPath
}
$script:iniText = [System.IO.File]::ReadAllText($iniPath)
$nl = [Environment]::NewLine

function Get-IniValue([string]$key, [string]$fallback) {
  $pattern = '(?m)^[ \t]*' + [regex]::Escape($key) + '[ \t]*=[ \t]*([^\r\n]*)'
  $match = [regex]::Match($script:iniText, $pattern)
  if ($match.Success) { return $match.Groups[1].Value.Trim() }
  return $fallback
}

function Set-IniValue([string]$key, [string]$value) {
  $pattern = '(?m)^[ \t]*' + [regex]::Escape($key) + '[ \t]*=[^\r\n]*'
  $rx = [regex]::new($pattern)
  if ($rx.IsMatch($script:iniText)) {
    $replacement = $key + '=' + $value
    $replaceBlock = { param($m) $replacement }.GetNewClosure()
    $evaluator = [System.Text.RegularExpressions.MatchEvaluator]$replaceBlock
    $script:iniText = $rx.Replace($script:iniText, $evaluator, 1)
  }
}

function New-Label([string]$text, [int]$x, [int]$y, [int]$width = 210) {
  $label = New-Object System.Windows.Forms.Label
  $label.Text = $text; $label.Location = New-Object System.Drawing.Point($x, $y)
  $label.Size = New-Object System.Drawing.Size($width, 25)
  $label.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
  return $label
}

function New-Combo([string[]]$items, [int]$x, [int]$y, [int]$width = 280) {
  $combo = New-Object System.Windows.Forms.ComboBox
  $combo.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
  $combo.Location = New-Object System.Drawing.Point($x, $y)
  $combo.Size = New-Object System.Drawing.Size($width, 27)
  [void]$combo.Items.AddRange($items)
  return $combo
}

function Select-ComboValue($combo, [string]$value) {
  for ($i = 0; $i -lt $combo.Items.Count; $i++) {
    if ([string]$combo.Items[$i] -eq $value) { $combo.SelectedIndex = $i; return }
  }
  if ($combo.Items.Count -gt 0) { $combo.SelectedIndex = 0 }
}

$form = New-Object System.Windows.Forms.Form
$form.Text = 'Art of Balance Switch PC-Port by edremix'
try { $form.Icon = New-Object System.Drawing.Icon((Join-Path $base 'ArtOfBalance.ico')) } catch { }
$form.StartPosition = 'CenterScreen'
$form.ClientSize = New-Object System.Drawing.Size(650, 842)
$form.MinimumSize = New-Object System.Drawing.Size(666, 881)
$form.Font = New-Object System.Drawing.Font('Segoe UI', 9)

$display = New-Object System.Windows.Forms.GroupBox
$display.Text = 'Display and Graphics'
$display.Location = New-Object System.Drawing.Point(12, 12)
$display.Size = New-Object System.Drawing.Size(626, 360)
$form.Controls.Add($display)

$docked = New-Object System.Windows.Forms.CheckBox
$docked.Text = 'Docked mode (higher game resolution)'
$docked.Location = New-Object System.Drawing.Point(18, 27)
$docked.Size = New-Object System.Drawing.Size(270, 25)
$docked.Checked = (Get-IniValue 'docked' '0') -eq '1'
$display.Controls.Add($docked)

$fullscreen = New-Object System.Windows.Forms.CheckBox
$fullscreen.Text = 'Start in fullscreen'
$fullscreen.Location = New-Object System.Drawing.Point(330, 27)
$fullscreen.Size = New-Object System.Drawing.Size(230, 25)
$fullscreen.Checked = (Get-IniValue 'fullscreen' '0') -eq '1'
$display.Controls.Add($fullscreen)

$display.Controls.Add((New-Label 'Window resolution' 18 62))
$windowRes = New-Combo @('1280x720', '1920x1080', '2560x1440', '3440x1440', '5120x1440') 245 62 340
Select-ComboValue $windowRes (Get-IniValue 'window_resolution' '1920x1080')
$display.Controls.Add($windowRes)

$display.Controls.Add((New-Label 'Aspect ratio' 18 98))
$aspect = New-Combo @('fit', 'stretch', 'crop') 245 98 340
Select-ComboValue $aspect (Get-IniValue 'aspect_mode' 'fit')
$display.Controls.Add($aspect)
$aspectHelp = New-Label 'Fit: preserve aspect · Stretch: fill (distorts) · Crop: fill (trims edges)' 245 124 360
$aspectHelp.Font = New-Object System.Drawing.Font('Segoe UI', 8)
$display.Controls.Add($aspectHelp)

$display.Controls.Add((New-Label 'Internal resolution' 18 157))
$scale = New-Combo @('0.75', '1.0', '1.25', '1.5', '2.0') 245 157 340
Select-ComboValue $scale (Get-IniValue 'resolution' '1.0')
$display.Controls.Add($scale)

$dynamic = New-Object System.Windows.Forms.CheckBox
$dynamic.Text = 'Automatically lower resolution if the GPU slows down'
$dynamic.Location = New-Object System.Drawing.Point(18, 195)
$dynamic.Size = New-Object System.Drawing.Size(355, 25)
$dynamic.Checked = (Get-IniValue 'dynamic_resolution' '0') -eq '1'
$display.Controls.Add($dynamic)
$display.Controls.Add((New-Label 'Minimum resolution' 18 230))
$minScale = New-Combo @('0.5', '0.6', '0.75', '0.85', '1.0') 245 230 340
Select-ComboValue $minScale (Get-IniValue 'dynamic_resolution_min' '0.6')
$display.Controls.Add($minScale)

$display.Controls.Add((New-Label 'Graphics renderer' 18 266))
$renderer = New-Combo @('opengl', 'vulkan_native') 245 266 340
Select-ComboValue $renderer (Get-IniValue 'renderer' 'opengl')
$display.Controls.Add($renderer)

$display.Controls.Add((New-Label 'Anisotropic filtering' 18 300))
$aniso = New-Combo @('Auto', '2x', '4x', '8x', '16x') 245 300 340
$anisoMap = @{ '0'='Auto'; '2'='2x'; '4'='4x'; '8'='8x'; '16'='16x' }
Select-ComboValue $aniso ($anisoMap[(Get-IniValue 'anisotropy' '0')])
$display.Controls.Add($aniso)

$display.Controls.Add((New-Label 'Sharpening' 18 333))
$sharpen = New-Combo @('Off', '10%', '20%', '30%', '40%', '50%', '75%', '100%') 245 333 340
$sharpLabels = @{ '0'='Aus'; '10'='10%'; '20'='20%'; '30'='30%'; '40'='40%'; '50'='50%'; '75'='75%'; '100'='100%' }
Select-ComboValue $sharpen ($sharpLabels[(Get-IniValue 'sharpen' '0')])
$display.Controls.Add($sharpen)

$framegen = New-Object System.Windows.Forms.GroupBox
$framegen.Text = 'Frame Generation (Lossless Scaling)'
$framegen.Location = New-Object System.Drawing.Point(12, 376)
$framegen.Size = New-Object System.Drawing.Size(626, 210)
$form.Controls.Add($framegen)

$lsfg = New-Object System.Windows.Forms.CheckBox
$lsfg.Text = 'Enable frame generation'
$lsfg.Location = New-Object System.Drawing.Point(18, 24)
$lsfg.Size = New-Object System.Drawing.Size(300, 25)
$lsfg.Checked = (Get-IniValue 'lsfg' '0') -eq '1'
$framegen.Controls.Add($lsfg)

$framegen.Controls.Add((New-Label 'Target FPS' 18 58 125))
$lsfgTarget = New-Combo @('60', '90', '120', '144', '165', '240') 150 58 130
Select-ComboValue $lsfgTarget (Get-IniValue 'lsfg_target' '60')
$framegen.Controls.Add($lsfgTarget)
$framegen.Controls.Add((New-Label 'Multiplier' 300 58 125))
$lsfgMultiplier = New-Combo @('2', '3', '4') 430 58 155
Select-ComboValue $lsfgMultiplier (Get-IniValue 'lsfg_multiplier' '2')
$framegen.Controls.Add($lsfgMultiplier)

$framegen.Controls.Add((New-Label 'Flow scale' 18 92 125))
$lsfgFlow = New-Combo @('1.0', '0.75', '0.5') 150 92 130
Select-ComboValue $lsfgFlow (Get-IniValue 'lsfg_flow' '0.5')
$framegen.Controls.Add($lsfgFlow)
$framegen.Controls.Add((New-Label 'Output height' 300 92 125))
$lsfgHeight = New-Combo @('720', '900', '1080', '1440', '2160') 430 92 155
Select-ComboValue $lsfgHeight (Get-IniValue 'lsfg_resolution' '720')
$framegen.Controls.Add($lsfgHeight)

$framegen.Controls.Add((New-Label 'Lossless.dll' 18 126 125))
$lsfgDll = New-Object System.Windows.Forms.TextBox
$lsfgDll.Location = New-Object System.Drawing.Point(150, 126); $lsfgDll.Size = New-Object System.Drawing.Size(395, 25)
$lsfgDll.Text = Get-IniValue 'lsfg_dll' ''
$framegen.Controls.Add($lsfgDll)
$browseDll = New-Object System.Windows.Forms.Button
$browseDll.Text = '...'; $browseDll.Location = New-Object System.Drawing.Point(550, 125); $browseDll.Size = New-Object System.Drawing.Size(42, 27)
$framegen.Controls.Add($browseDll)
$dllDialog = New-Object System.Windows.Forms.OpenFileDialog
$dllDialog.Title = 'Select Lossless.dll'; $dllDialog.Filter = 'Lossless.dll|Lossless.dll|DLL files|*.dll|All files|*.*'
$browseDll.Add_Click({ if($dllDialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { $lsfgDll.Text = $dllDialog.FileName } })

$launchLs = New-Object System.Windows.Forms.CheckBox
$launchLs.Text = 'Launch Lossless Scaling with the game'
$launchLs.Location = New-Object System.Drawing.Point(18, 163); $launchLs.Size = New-Object System.Drawing.Size(230, 25)
$launchLs.Checked = (Get-IniValue 'lossless_scaling' '0') -eq '1'
$framegen.Controls.Add($launchLs)
$losslessPath = New-Object System.Windows.Forms.TextBox
$losslessPath.Location = New-Object System.Drawing.Point(255, 163); $losslessPath.Size = New-Object System.Drawing.Size(290, 25)
$losslessPath.Text = Get-IniValue 'lossless_path' ''
$framegen.Controls.Add($losslessPath)
$browseLs = New-Object System.Windows.Forms.Button
$browseLs.Text = '...'; $browseLs.Location = New-Object System.Drawing.Point(550, 162); $browseLs.Size = New-Object System.Drawing.Size(42, 27)
$framegen.Controls.Add($browseLs)
$lsDialog = New-Object System.Windows.Forms.OpenFileDialog
$lsDialog.Title = 'Select LosslessScaling.exe'; $lsDialog.Filter = 'LosslessScaling.exe|LosslessScaling.exe|Applications|*.exe|All files|*.*'
$browseLs.Add_Click({ if($lsDialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { $losslessPath.Text = $lsDialog.FileName } })

$audio = New-Object System.Windows.Forms.GroupBox
$audio.Text = 'Audio and Game'
$audio.Location = New-Object System.Drawing.Point(12, 596)
$audio.Size = New-Object System.Drawing.Size(626, 174)
$form.Controls.Add($audio)

$audioSlow = New-Object System.Windows.Forms.CheckBox
$audioSlow.Text = 'Keep audio in sync if the game slows down'
$audioSlow.Location = New-Object System.Drawing.Point(18, 27)
$audioSlow.Size = New-Object System.Drawing.Size(350, 25)
$audioSlow.Checked = (Get-IniValue 'audio_slowdown' '1') -eq '1'
$audio.Controls.Add($audioSlow)

$audio.Controls.Add((New-Label 'Background music' 18 63))
$music = New-Object System.Windows.Forms.TrackBar
$music.Minimum = 0; $music.Maximum = 100; $music.TickFrequency = 10
$music.Location = New-Object System.Drawing.Point(240, 56); $music.Size = New-Object System.Drawing.Size(285, 45)
$musicValue = 45
try { $musicValue = [int][Math]::Round([double]::Parse((Get-IniValue 'aob_music_volume' '0.45'), [Globalization.CultureInfo]::InvariantCulture) * 100) } catch {}
$music.Value = [Math]::Max(0, [Math]::Min(100, $musicValue))
$musicText = New-Label ($music.Value.ToString() + '%') 536 62 55
$music.Add_ValueChanged({ $musicText.Text = $music.Value.ToString() + '%' })
$audio.Controls.Add($music); $audio.Controls.Add($musicText)

$audio.Controls.Add((New-Label 'Frame rate limit' 18 111))
$fps = New-Combo @('60', '30', '0') 245 111 150
Select-ComboValue $fps (Get-IniValue 'fps_limit' '1')
if ((Get-IniValue 'fps_limit' '1') -eq '1') { Select-ComboValue $fps '60' }
$audio.Controls.Add($fps)
$fpsHelp = New-Label '0 = unlimited' 407 111 150
$audio.Controls.Add($fpsHelp)

$languageLabel = New-Label 'Game language' 18 140
$audio.Controls.Add($languageLabel)
$language = New-Combo @('English (US) (1)', 'Deutsch (3)', 'Français (2)', 'Italiano (4)', 'Español (5)') 245 140 340
$lang = Get-IniValue 'language' '1'
$langLabels = @{ '1'='English (US) (1)'; '3'='Deutsch (3)'; '2'='Français (2)'; '4'='Italiano (4)'; '5'='Español (5)' }
Select-ComboValue $language $langLabels[$lang]
$audio.Controls.Add($language)

$save = New-Object System.Windows.Forms.Button
$save.Text = 'Save Settings'
$save.Location = New-Object System.Drawing.Point(12, 784)
$save.Size = New-Object System.Drawing.Size(200, 38)
$form.Controls.Add($save)

$start = New-Object System.Windows.Forms.Button
$start.Text = 'Save and Launch'
$start.Location = New-Object System.Drawing.Point(226, 784)
$start.Size = New-Object System.Drawing.Size(200, 38)
$start.BackColor = [System.Drawing.Color]::FromArgb(0, 120, 215)
$start.ForeColor = [System.Drawing.Color]::White
$form.Controls.Add($start)

$close = New-Object System.Windows.Forms.Button
$close.Text = 'Close'
$close.Location = New-Object System.Drawing.Point(438, 784)
$close.Size = New-Object System.Drawing.Size(200, 38)
$close.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
$form.Controls.Add($close)
$form.CancelButton = $close

$saveSettings = {
  Set-IniValue 'docked' ([int]$docked.Checked)
  Set-IniValue 'fullscreen' ([int]$fullscreen.Checked)
  Set-IniValue 'window_resolution' ([string]$windowRes.SelectedItem)
  Set-IniValue 'aspect_mode' ([string]$aspect.SelectedItem)
  Set-IniValue 'resolution' ([string]$scale.SelectedItem)
  Set-IniValue 'dynamic_resolution' ([int]$dynamic.Checked)
  Set-IniValue 'dynamic_resolution_min' ([string]$minScale.SelectedItem)
  Set-IniValue 'renderer' ([string]$renderer.SelectedItem)
  $anisoValue = @{ 'Auto'='0'; '2x'='2'; '4x'='4'; '8x'='8'; '16x'='16' }[[string]$aniso.SelectedItem]
  Set-IniValue 'anisotropy' $anisoValue
  $sharpenValue = [string]([regex]::Match([string]$sharpen.SelectedItem, '\d+').Value)
  if ([string]::IsNullOrEmpty($sharpenValue)) { $sharpenValue = '0' }
  Set-IniValue 'sharpen' $sharpenValue
  Set-IniValue 'lsfg' ([int]$lsfg.Checked)
  Set-IniValue 'lsfg_target' ([string]$lsfgTarget.SelectedItem)
  Set-IniValue 'lsfg_multiplier' ([string]$lsfgMultiplier.SelectedItem)
  Set-IniValue 'lsfg_flow' ([string]$lsfgFlow.SelectedItem)
  Set-IniValue 'lsfg_resolution' ([string]$lsfgHeight.SelectedItem)
  Set-IniValue 'lsfg_dll' $lsfgDll.Text
  Set-IniValue 'lossless_scaling' ([int]$launchLs.Checked)
  Set-IniValue 'lossless_path' $losslessPath.Text
  Set-IniValue 'audio_slowdown' ([int]$audioSlow.Checked)
  Set-IniValue 'aob_music_volume' ([string]::Format([Globalization.CultureInfo]::InvariantCulture, '{0:0.00}', $music.Value / 100.0))
  $fpsValue = [string]$fps.SelectedItem
  if ($fpsValue -eq '60') { $fpsValue = '1' }
  Set-IniValue 'fps_limit' $fpsValue
  $languageValue = ([regex]::Match([string]$language.SelectedItem, '\((\d+)\)$')).Groups[1].Value
  Set-IniValue 'language' $languageValue
  [System.IO.File]::WriteAllText($iniPath, $script:iniText, [System.Text.UTF8Encoding]::new($false))
}

$save.Add_Click({
  try { & $saveSettings; [System.Windows.Forms.MessageBox]::Show('Settings saved.', 'Art of Balance', 'OK', 'Information') | Out-Null }
  catch { [System.Windows.Forms.MessageBox]::Show($_.Exception.Message, 'Save Failed', 'OK', 'Error') | Out-Null }
})

$start.Add_Click({
  try {
    & $saveSettings
    if (-not (Test-Path -LiteralPath $exePath)) { throw "Game executable not found: $exePath" }
    if (-not (Test-Path -LiteralPath $codePath)) { throw "Game code not found: $codePath" }
    if (-not (Test-Path -LiteralPath (Join-Path $dataPath 'romfs'))) { throw "Game data not found: $dataPath" }
    # The runtime derives its sidecar paths from its own executable basename.
    # Keep the matched Art-of-Balance_* names and do not pass ignored CLI paths.
    Start-Process -FilePath $exePath -WorkingDirectory $base
    $form.Close()
  }
  catch { [System.Windows.Forms.MessageBox]::Show($_.Exception.Message, 'Launch Failed', 'OK', 'Error') | Out-Null }
})

[void]$form.ShowDialog()
