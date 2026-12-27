param([string]$OutputFile="AstraWallpaper.exe")
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
 $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
 & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ "/lib:$fx\WPF" /r:System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll /win32icon:assets\icons\Astra-Trio.ico /resource:assets\icons\Astra-Trio.ico,Astra-Trio.ico /resource:assets\icons\Twinkle-Knot.ico,Twinkle-Knot.ico /resource:ui\twinkle.xaml,twinkle.xaml "/out:$OutputFile" .\launcher\Tray.cs .\launcher\TrayMenu.cs .\launcher\Panel.cs .\launcher\PanelIdentity.cs
 if($LASTEXITCODE){throw 'Compile failed'}
} finally {Pop-Location}
