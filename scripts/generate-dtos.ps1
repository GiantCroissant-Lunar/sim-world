param(
    [string]$SchemasDir = "project/schemas",
    [string]$OutputDir = "project/contracts/SimWorld.Abstractions/Generated",
    [string]$Namespace = "SimWorld.Abstractions.Generated"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$schemasPath = Join-Path $root $SchemasDir
$outputPath = Join-Path $root $OutputDir

if (-not (Test-Path $schemasPath)) {
    Write-Error "Schemas directory not found: $schemasPath"
}

if (-not (Test-Path $outputPath)) {
    New-Item -ItemType Directory -Path $outputPath | Out-Null
}

if (-not (Get-Command npx -ErrorAction SilentlyContinue)) {
    Write-Error "'npx' was not found. Please install Node.js and npm to use QuickType."
}

function Invoke-QuickTypeFromSchema {
    param(
        [string]$SchemaFile,
        [string]$TopLevel
    )

    $schemaPath = Join-Path $schemasPath $SchemaFile
    if (-not (Test-Path $schemaPath)) {
        Write-Error "Schema file not found: $schemaPath"
    }

    $outputFile = Join-Path $outputPath ("{0}.cs" -f $TopLevel)
    Write-Host "Generating $TopLevel from $SchemaFile -> $outputFile"

    & npx quicktype `
        --lang csharp `
        --namespace $Namespace `
        --framework net9.0 `
        -s schema $schemaPath `
        -o $outputFile

    if ($LASTEXITCODE -ne 0) {
        Write-Error "QuickType generation failed for $SchemaFile"
    }
}

Invoke-QuickTypeFromSchema -SchemaFile "world-event.schema.json" -TopLevel "WorldEvent"
Invoke-QuickTypeFromSchema -SchemaFile "world-parameters.schema.json" -TopLevel "WorldParameters"

Write-Host "DTO generation complete." -ForegroundColor Green
