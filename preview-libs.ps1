param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$libraries=@{
    'WpfMath'=@('37622FA45D0DD18A312744EED4DA8BF55A7B297606BE87169C2BEDB443EB7BAD','28669F07EA457A0AB2DE5EEF360C840DB8A339A142EEDE97132FFFCF92E44B35')
    'XamlMath.Shared'=@('E64A64E7A1827B8186C79A78CAC50CF118A02009341E109A89C02808F5D5BC8F','D8742F4515EA0D87758205CFAEB5B922B0A486D36F6593D15B5B03200302C6E9')
}
foreach($lib in $libraries.Keys){
    $file=Join-Path $Destination "$lib.dll"
    if ((Test-Path -LiteralPath $file) -and (Get-FileHash -LiteralPath $file).Hash -eq $libraries[$lib][1]) {continue}
    $id=$lib.ToLowerInvariant()
    $package=[IO.Path]::GetTempFileName()
    try {
        Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/$id/2.1.0/$id.2.1.0.nupkg" -OutFile $package
        if ((Get-FileHash -LiteralPath $package).Hash -ne $libraries[$lib][0]) {throw "Unexpected NuGet archive for $lib"}
        $zip=[IO.Compression.ZipFile]::OpenRead($package)
        try {
            $entry=$zip.GetEntry("lib/net462/$lib.dll")
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$file,$true)
        } finally {$zip.Dispose()}
        if ((Get-FileHash -LiteralPath $file).Hash -ne $libraries[$lib][1]) {throw "Unexpected assembly for $lib"}
    } finally {[IO.File]::Delete($package)}
}
