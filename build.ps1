param([switch]$TestInk,[string]$BundleDirectory)
$ErrorActionPreference = "Stop"
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$meta="$env:windir\System32\WinMetadata"
$refs=@("System.Runtime","System.Runtime.InteropServices.WindowsRuntime","System.Drawing","System.Windows.Forms","WPF\PresentationCore","WPF\WindowsBase","WPF\PresentationFramework","System.Xaml") | ForEach-Object {"/r:$net\$_.dll"}
$refs+=@("Foundation","Graphics","Media","Globalization","Storage") | ForEach-Object {"/r:$meta\Windows.$_.winmd"}
$src=(Get-ChildItem $PSScriptRoot -Filter *.cs).FullName
$argsList=@('/target:winexe',"/out:$PSScriptRoot\Screenshot Graveyard.exe","/win32manifest:$PSScriptRoot\app.manifest","/win32icon:$PSScriptRoot\ghost.ico")
if($TestInk){
    $argsList=@('/target:exe',"/out:$PSScriptRoot\InkChecks.exe",'/define:INK_TESTS','/main:InkChecks')
}
if($BundleDirectory){
    $src+=@("$PSScriptRoot\release\Bundled.cs")
    $argsList=@('/target:winexe','/platform:x64','/main:BundledApp',"/out:$BundleDirectory\Screenshot Graveyard.exe","/win32manifest:$PSScriptRoot\app.manifest","/win32icon:$PSScriptRoot\ghost.ico")
}
& "$PSScriptRoot\preview-libs.ps1" -Destination $PSScriptRoot
$refs+=@("/r:$PSScriptRoot\WpfMath.dll","/r:$PSScriptRoot\XamlMath.Shared.dll")
& "$net\csc.exe" /nologo /optimize+ /codepage:65001 @refs @argsList @src
if ($LASTEXITCODE) {throw 'Build failed'}
if($TestInk){
    & "$PSScriptRoot\InkChecks.exe"
    if($LASTEXITCODE){throw 'Handwriting checks failed'}
}
