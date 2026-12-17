param([string]$Destination = $PSScriptRoot)
$ErrorActionPreference='Stop'
$root=Join-Path $Destination 'OCR Engine'
if (-not (Test-Path -LiteralPath (Join-Path $root 'python.exe'))) {
    throw 'Run setup-ocr.ps1 before adding the equation reader.'
}
$models=Join-Path $root 'math'
[IO.Directory]::CreateDirectory($models) | Out-Null
$version='1cef9f0bdcd6a4c63df7de1311fb0894593340cc'
$files=@{
    'encoder_model.onnx'='080A3F660F08BC9EBCACDD96E34BE6B6400F8C7E62D7CD0DD8251BADC37F610B'
    'decoder_model.onnx'='917DEB98E91A0453C5F234F58A0F32F9FB037DE8527C7EB4ED394DAF9E692F2A'
    'tokenizer.json'='4FFBEB2143E6A38324BB6111B7A8109530D38A076A8439AA5777535F0A32758A'
    'pix2text-mfd-1.5.onnx'='40D4FC852D99BCBF25A9478897D2F49FBBB8F7FDD6569C088CD1C31386293BD7'
}
foreach ($file in $files.Keys) {
    $path=Join-Path $models $file
    if ((Test-Path -LiteralPath $path) -and ((Get-FileHash -LiteralPath $path).Hash -eq $files[$file])) {continue}
    $url="https://huggingface.co/breezedeus/pix2text-mfr-1.5/resolve/$version/$file"
    if ($file -eq 'pix2text-mfd-1.5.onnx') {$url="https://huggingface.co/breezedeus/pix2text-mfd-1.5/resolve/main/$file"}
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile "$path.part"
    if ((Get-FileHash -LiteralPath "$path.part").Hash -ne $files[$file]) {throw "Model verification failed for $file"}
    Move-Item -LiteralPath "$path.part" -Destination $path -Force
}
Copy-Item -LiteralPath "$PSScriptRoot\formula.py" -Destination $root
Copy-Item -LiteralPath "$PSScriptRoot\detect_math.py" -Destination $root
& "$root\python.exe" -I -B -c "import detect_math"
if ($LASTEXITCODE -ne 0) {throw 'Could not load equation models.'}
Write-Output 'Offline equation reader ready.'
