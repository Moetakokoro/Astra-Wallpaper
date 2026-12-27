$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try{
 $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
 $box=New-Item -ItemType Directory ("..\work\托盘 test "+[guid]::NewGuid().ToString("N"))
 'mock' | Set-Content "$box\mock-only"
 foreach($p in 'assets','runtime'){Copy-Item -LiteralPath $p -Destination $box.FullName -Recurse}
 New-Item -ItemType Directory "$box\wallpapers\Astra Select" | Out-Null
 Copy-Item -LiteralPath 'wallpapers\Astra Select\Echoes of Starlight.png' -Destination "$box\wallpapers\Astra Select"
 New-Item -ItemType Directory "$box\first" | Out-Null
 Copy-Item -LiteralPath assets -Destination "$box\first" -Recurse
 New-Item -ItemType Directory "$box\core" | Out-Null
 @"
import fs from 'node:fs';
console.log('test core');
process.stdin.on('data',d=>{if(d.toString().trim()==='q'){fs.writeFileSync('quit','');process.exit(0)}});
setInterval(()=>{if(fs.existsSync('end')){fs.writeFileSync('auto','');process.exit(0)}},100);
setTimeout(()=>process.exit(2),10000);
"@ | Set-Content "$box\core\launcher.mjs" -Encoding utf8
 & "$fx\csc.exe" /nologo /target:exe /platform:x64 "/lib:$fx\WPF" /r:System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll /win32icon:assets\icons\Astra-Trio.ico /resource:assets\icons\Astra-Trio.ico,Astra-Trio.ico /resource:assets\icons\Twinkle-Knot.ico,Twinkle-Knot.ico /resource:ui\twinkle.xaml,twinkle.xaml "/out:$box\test.exe" /main:TestHost .\tests\HostTest.cs .\launcher\Tray.cs .\launcher\TrayMenu.cs .\launcher\Panel.cs .\launcher\PanelIdentity.cs
 if($LASTEXITCODE){throw 'Compile failed'}
 Write-Host $box.FullName
 [IO.File]::WriteAllText("$box\config.json",'{"enabled":true,"image":"Detective.png","opacity":0.9,"chatTransparency":0.9}')
 & "$box\test.exe"
 if($LASTEXITCODE){throw 'Test failed'}
 'Night' | Set-Content "$box\theme.txt" -Encoding ascii
 [IO.File]::WriteAllText("$box\config.json",'{"enabled":true,"image":"Detective.png","opacity":0.9,"chatTransparency":0.9}')
 & "$box\test.exe" auto
 if($LASTEXITCODE){throw 'Exit test failed'}
}finally{Pop-Location}
