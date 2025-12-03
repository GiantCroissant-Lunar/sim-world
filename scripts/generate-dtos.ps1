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

function Fix-QuickTypeCSharpHelpers {
    param(
        [string]$TopLevel,
        [string]$FilePath
    )

    if (-not (Test-Path $FilePath)) {
        return
    }

    $content = Get-Content -LiteralPath $FilePath -Raw

    $converterName = "${TopLevel}Converter"
    $content = $content -replace 'internal static class Converter', "internal static class $converterName"
    $content = $content -replace 'SimWorld\.Abstractions\.Generated\.Converter\.Settings', "SimWorld.Abstractions.Generated.$converterName.Settings"

    foreach ($name in @('PurpleMinMaxLengthCheckConverter', 'FluffyMinMaxLengthCheckConverter', 'MinMaxValueCheckConverter')) {
        $prefixedName = "$TopLevel$name"
        $content = $content -replace $name, $prefixedName
    }

    $serializeClassName = "${TopLevel}Serialize"
    $content = $content -replace 'public\s+static\s+class\s+Serialize', "public static class $serializeClassName"

    Set-Content -LiteralPath $FilePath -Value $content -Encoding UTF8
}

function Invoke-QuickTypeFromSchema {
    param(
        [string]$SchemaFile,
        [string]$TopLevel,
        [string]$Subdirectory = ""
    )

    $schemaPath = Join-Path $schemasPath $SchemaFile
    if (-not (Test-Path $schemaPath)) {
        Write-Error "Schema file not found: $schemaPath"
    }

    $targetOutputPath = $outputPath
    if ($Subdirectory -ne "") {
        $targetOutputPath = Join-Path $outputPath $Subdirectory
        if (-not (Test-Path $targetOutputPath)) {
            New-Item -ItemType Directory -Path $targetOutputPath | Out-Null
        }
    }

    $outputFile = Join-Path $targetOutputPath ("{0}.cs" -f $TopLevel)
    Write-Host "Generating $TopLevel from $SchemaFile -> $outputFile"

    & npx quicktype `
        --lang csharp `
        --namespace $Namespace `
        -s schema $schemaPath `
        -o $outputFile

    if ($LASTEXITCODE -ne 0) {
        Write-Error "QuickType generation failed for $SchemaFile"
    }

    Fix-QuickTypeCSharpHelpers -TopLevel $TopLevel -FilePath $outputFile
}

Invoke-QuickTypeFromSchema -SchemaFile "world-event.schema.json" -TopLevel "WorldEvent"
Invoke-QuickTypeFromSchema -SchemaFile "world-parameters.schema.json" -TopLevel "WorldParameters"
Invoke-QuickTypeFromSchema -SchemaFile "language/language.schema.json" -TopLevel "LanguageDto" -Subdirectory "Language"
Invoke-QuickTypeFromSchema -SchemaFile "language/lexeme.schema.json" -TopLevel "LexemeDto" -Subdirectory "Language"
Invoke-QuickTypeFromSchema -SchemaFile "language/orthform.dto.schema.json" -TopLevel "OrthFormDto" -Subdirectory "Language"
Invoke-QuickTypeFromSchema -SchemaFile "language/glyph.schema.json" -TopLevel "GlyphDto" -Subdirectory "Language"
Invoke-QuickTypeFromSchema -SchemaFile "language/sound-change-rule.schema.json" -TopLevel "SoundChangeRuleDto" -Subdirectory "Language"

Write-Host "DTO generation complete." -ForegroundColor Green
