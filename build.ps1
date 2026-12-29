param([switch]$Test, [switch]$Preview)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Runtime.Serialization.dll','System.Xml.dll','System.Xaml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll')
$flags=@('/nologo','/optimize+','/platform:anycpu','/codepage:65001','/win32icon:assets\app.ico')
foreach ($ref in $refs) { $flags+="/reference:$framework\$ref" }
foreach ($asset in 'app.ico','cork.jpg','grain.png','bin.wav','peel.wav','tack.wav') { $flags+="/resource:assets\$asset,$asset" }
if($Test) {
    New-Item -ItemType Directory -Path .work -Force | Out-Null
    $flags+=@('/target:exe','/main:Zhijian.Tests','/out:.work\Tests.exe','tests\*.cs')
} elseif($Preview) {
    New-Item -ItemType Directory -Path .work -Force | Out-Null
    $flags+=@('/target:winexe','/define:PREVIEW','/out:.work\Preview.exe')
} else {
    $flags+=@('/target:winexe','/out:Zhijian.exe')
}
& "$framework\csc.exe" @flags 'src\*.cs'
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
if($Test) {
    & .\.work\Tests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
}
