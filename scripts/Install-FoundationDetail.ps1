<#
.SYNOPSIS
    Compila FoundationDetail en Release e instala el add-in para una versión de Revit.

.DESCRIPTION
    Copia la DLL, el núcleo y FoundationDetail.settings.json a %APPDATA%\Autodesk\Revit\Addins\<año>\FoundationDetail\
    y escribe el manifiesto FoundationDetail.addin en %APPDATA%\Autodesk\Revit\Addins\<año>\.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\Install-FoundationDetail.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\Install-FoundationDetail.ps1 -RevitYear 2027
#>
[CmdletBinding()]
param(
    [string]$RevitYear = "2026",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\FoundationDetail.Revit\FoundationDetail.Revit.csproj"
$buildOutput = Join-Path $root "src\FoundationDetail.Revit\bin\Release\net10.0-windows"

if (-not $SkipBuild) {
    dotnet build $project -c Release -p:RevitYear=$RevitYear -nologo
    if ($LASTEXITCODE -ne 0) { throw "La compilación falló. Revisa los errores de arriba." }
}

if (-not (Test-Path (Join-Path $buildOutput "FoundationDetail.Revit.dll"))) {
    throw "No se encuentra la DLL compilada en $buildOutput."
}

$addinsRoot = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$RevitYear"
$installDir = Join-Path $addinsRoot "FoundationDetail"
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Copy-Item -Path (Join-Path $buildOutput "*") -Destination $installDir -Recurse -Force

$dll = Join-Path $installDir "FoundationDetail.Revit.dll"
$manifestPath = Join-Path $addinsRoot "FoundationDetail.addin"

$manifest = @"
<?xml version="1.0" encoding="utf-8"?>
<RevitAddIns>
  <AddIn Type="Command">
    <Name>Importar JSON de cimentaciones</Name>
    <Assembly>$dll</Assembly>
    <AddInId>B3E1C6A4-2F7D-4C8E-9A15-6D0F4E2B7C91</AddInId>
    <FullClassName>FoundationDetail.Revit.Commands.ImportFoundationsCommand</FullClassName>
    <Text>Importar JSON de cimentaciones</Text>
    <Description>Genera familias, tipos e instancias de cimentación con datos geotécnicos desde un JSON de CimentApp.</Description>
    <VendorId>FDTL</VendorId>
    <VendorDescription>FoundationDetail - cimentaciones con metadatos geotecnicos</VendorDescription>
  </AddIn>
</RevitAddIns>
"@

Set-Content -Path $manifestPath -Value $manifest -Encoding UTF8

Write-Output "Add-in instalado en: $installDir"
Write-Output "Manifiesto: $manifestPath"
Write-Output "Abre Revit ${RevitYear}: el comando está en la pestaña Complementos, en el grupo de herramientas externas."
