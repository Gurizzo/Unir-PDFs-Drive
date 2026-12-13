# Arma el .zip del Release desde UnirPdfsDrive\bin\Release (compilar antes en Release).
# La versión sale del .exe compilado, que la toma de Properties\AssemblyInfo.cs (único lugar donde se escribe).
# Uso:  .\publicacion\publicar.ps1     ->  artifacts\UnirPdfsDrive-vX.Y.Z.zip
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$compilado = Join-Path $raiz 'UnirPdfsDrive\bin\Release'
$exe = Join-Path $compilado 'UnirPdfsDrive.exe'
if (-not (Test-Path $exe)) { throw "No está $exe. Compilar antes en Release." }

$infoEnsamblado = Get-Content (Join-Path $raiz 'UnirPdfsDrive\Properties\AssemblyInfo.cs') -Raw
if ($infoEnsamblado -notmatch 'AssemblyVersion\("([0-9]+\.[0-9]+\.[0-9]+)"\)') { throw 'No se encontró AssemblyVersion("X.Y.Z") en AssemblyInfo.cs.' }
$version = $Matches[1]
$versionDelExe = (Get-Item $exe).VersionInfo.FileVersion
if ($versionDelExe -ne "$version.0") { throw "El .exe dice $versionDelExe y AssemblyInfo.cs dice ${version}: volver a compilar en Release." }

$nombre = "UnirPdfsDrive-v$version"
$salida = Join-Path $raiz 'artifacts'
New-Item -ItemType Directory -Force $salida | Out-Null
$zip = Join-Path $salida "$nombre.zip"
if (Test-Path $zip) { Remove-Item $zip }

$archivos = [ordered]@{
    'UnirPdfsDrive.exe'             = $exe
    'UnirPdfsDrive.exe.config'      = Join-Path $compilado 'UnirPdfsDrive.exe.config'
    'itextsharp.dll'                = Join-Path $compilado 'itextsharp.dll'
    'BouncyCastle.Cryptography.dll' = Join-Path $compilado 'BouncyCastle.Cryptography.dll'
    'LICENSE'                       = Join-Path $raiz 'LICENSE'
    'THIRD-PARTY-NOTICES.txt'       = Join-Path $raiz 'THIRD-PARTY-NOTICES.txt'
}

# ZipArchive en vez de Compress-Archive: Windows PowerShell 5.1 guarda las rutas con "\" y otros programas las leen mal.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archivoZip = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    foreach ($entrada in $archivos.GetEnumerator()) {
        if (-not (Test-Path $entrada.Value)) { throw "Falta $($entrada.Value)" }
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archivoZip, $entrada.Value, "$nombre/$($entrada.Key)") | Out-Null
    }
    $leeme = (Get-Content (Join-Path $PSScriptRoot 'LEEME.txt') -Raw -Encoding UTF8).Replace('{VERSION}', $version) -replace "`r?`n", "`r`n"
    $escritor = New-Object System.IO.StreamWriter(($archivoZip.CreateEntry("$nombre/LEEME.txt")).Open(), (New-Object System.Text.UTF8Encoding($true)))
    try { $escritor.Write($leeme) } finally { $escritor.Dispose() }
}
finally { $archivoZip.Dispose() }

Write-Host "Listo: $zip"
