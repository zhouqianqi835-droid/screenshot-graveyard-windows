param([Parameter(Mandatory)][string]$Stage,[switch]$ReuseEngineArchive)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$stage=[IO.Directory]::CreateDirectory($Stage).FullName
$engine=Join-Path $stage 'OCR Engine'
if(Test-Path -LiteralPath "$stage\Graveyard data"){throw 'Use a clean staging directory.'}
if(!$ReuseEngineArchive){
    & "$project\setup-ocr.ps1" -Destination $stage
    & "$project\setup-math.ps1" -Destination $stage
    Invoke-WebRequest -UseBasicParsing 'https://raw.githubusercontent.com/breezedeus/Pix2Text/main/LICENSE' -OutFile "$stage\Pix2Text-LICENSE.txt"
    & "$engine\python.exe" -I -B "$PSScriptRoot\pack.py" $stage
    if($LASTEXITCODE){throw 'OCR packaging failed'}
}
& "$project\build.ps1" -BundleDirectory $stage
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$payload=Join-Path $stage 'payload.zip'
Copy-Item -LiteralPath "$stage\engine.zip" -Destination $payload -Force
$zip=[IO.Compression.ZipFile]::Open($payload,[IO.Compression.ZipArchiveMode]::Update)
try{
    foreach($file in @("$stage\Screenshot Graveyard.exe","$project\WpfMath.dll","$project\XamlMath.Shared.dll","$project\Math-Licenses.md","$PSScriptRoot\NOTICE.txt")){
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file,[IO.Path]::GetFileName($file)) | Out-Null
    }
}finally{$zip.Dispose()}
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$output=Join-Path $stage 'Screenshot-Graveyard-Windows-x64.exe'
& "$net\csc.exe" /nologo /optimize+ /codepage:65001 /target:winexe /platform:x64 "/out:$output" "/win32manifest:$project\app.manifest" "/win32icon:$project\ghost.ico" /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/resource:$payload,payload.zip" "$PSScriptRoot\Launcher.cs"
if($LASTEXITCODE){throw 'Launcher build failed'}
Get-FileHash -LiteralPath $output -Algorithm SHA256
