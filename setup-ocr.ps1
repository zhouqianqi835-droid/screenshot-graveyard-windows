param([string]$Destination = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$engine = Join-Path $Destination 'OCR Engine'
$archive = Join-Path $Destination 'python-3.12.10-embed-amd64.zip'
if (Test-Path -LiteralPath $engine) { throw 'OCR Engine already exists. Choose an empty destination for a new installation.' }
Get-Command uv -ErrorAction Stop | Out-Null
if (-not (Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -Uri 'https://www.python.org/ftp/python/3.12.10/python-3.12.10-embed-amd64.zip' -OutFile $archive -UseBasicParsing
}
if ((Get-FileHash -LiteralPath $archive).Hash -ne '4ACBED6DD1C744B0376E3B1CF57CE906F9DC9E95E68824584C8099A63025A3C3') {
    throw 'The embedded Python archive failed verification.'
}
Expand-Archive -LiteralPath $archive -DestinationPath $engine
uv pip install --python "$engine\python.exe" --python-version 3.12 --target "$engine\packages" --only-binary :all: --link-mode copy -r "$PSScriptRoot\ocr-requirements.txt"
if ($LASTEXITCODE -ne 0) { throw 'OCR installation failed.' }
Add-Content -LiteralPath "$engine\python312._pth" -Value 'packages' -Encoding Ascii
Copy-Item -LiteralPath "$PSScriptRoot\reader.py" -Destination $engine
& "$engine\python.exe" -I -B -c "import reader"
if ($LASTEXITCODE -ne 0) { throw 'Could not load the verified OCR models.' }
Write-Output 'PP-OCRv6 is ready for offline use.'
