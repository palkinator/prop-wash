# 3DxWare: in Prop Wash the buttons Menu and 1 to 4 of the 3D mouse do only what the game does with them.   Undo: 3dx-buttons-in-game.ps1 -Undo
# Otherwise the driver opens its own window (Menu), numpad (1), file manager (2), browser (3), copies (4), and shows its button panel after a long press.
# A user profile for PropWash.exe that inherits the default one and changes only these buttons. The driver reloads by itself. Other programs are not affected.
param([switch]$Undo)
$ErrorActionPreference = 'Stop'; $mark = 'prop-wash-buttons'; $to = "$env:APPDATA\3Dconnexion\3DxWare\Cfg\PropWash-KMJ.xml"
$ours = (Test-Path $to) -and (Select-String -Path $to -SimpleMatch $mark -Quiet)
if ($Undo) { if ($ours) { Remove-Item $to; "removed  $to" }; return }
if ((Test-Path $to) -and -not $ours) { "SKIPPED  $to (the game already has an own profile)"; return }
function Get-Device($id, $name, $buttons) {
  $b = ($buttons | ForEach-Object { "<Button><Input><ActionID>$_</ActionID></Input><Output><ActionID>Driver_DevNull</ActionID></Output></Button>" }) -join ''
  "<Device><ID>$id</ID><Name>$name</Name><ButtonBank Default=`"true`"><ID>Default</ID><Name>STR_DEFAULT_BUTTONBANK</Name>$b</ButtonBank></Device>"
}
$text = '<?xml version="1.0" encoding="UTF-8"?><!-- ' + $mark + ' --><AppCfg Default="false" xmlns="" CfgFormatVersion="1.3" ThisFileVersion=""><CfgProperties><ID>ID_PropWash</ID><Name>PropWash</Name><InheritsFromID>ID_Default_KMJ_Cfg</InheritsFromID></CfgProperties>' +
  '<AppInfo><Signature><Name>PropWash</Name><ExecutableName>PropWash.exe</ExecutableName><Transport>KMJ</Transport></Signature></AppInfo><Devices>' +
  (Get-Device 'ID_Standard_3D_Mouse' 'Standard 3D Mouse' @('V3DK_MENU', 'V3DK_1', 'V3DK_2', 'V3DK_3', 'V3DK_4', 'V3DK_VIRTUALLCD')) +
  (Get-Device 'ID_ProductID_C62B' 'SpaceMouse Pro' @('LongPressButton_13', 'LongPressButton_14', 'LongPressButton_15', 'LongPressButton_16')) + '</Devices></AppCfg>'
(New-Object System.Xml.XmlDocument).LoadXml($text)
[IO.File]::WriteAllText($to, $text, (New-Object Text.UTF8Encoding $false)); "written  $to"
