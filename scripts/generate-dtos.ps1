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
        [string]$FilePath,
        [string]$Namespace
    )

    if (-not (Test-Path $FilePath)) {
        return
    }

    $content = Get-Content -LiteralPath $FilePath -Raw

    $converterName = "${TopLevel}Converter"
    $content = $content -replace 'internal static class Converter', "internal static class $converterName"

    # Use the actual namespace for replacement
    $escapedNamespace = [regex]::Escape($Namespace)
    $content = $content -replace "${escapedNamespace}\.Converter\.Settings", "${Namespace}.$converterName.Settings"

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
        [string]$Subdirectory = "",
        [string]$NamespaceOverride = ""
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

    $targetNamespace = if ($NamespaceOverride -ne "") { $NamespaceOverride } else { $Namespace }

    & npx quicktype `
        --lang csharp `
        --namespace $targetNamespace `
        -s schema $schemaPath `
        -o $outputFile

    if ($LASTEXITCODE -ne 0) {
        Write-Error "QuickType generation failed for $SchemaFile"
    }

    Fix-QuickTypeCSharpHelpers -TopLevel $TopLevel -FilePath $outputFile -Namespace $targetNamespace
}

Invoke-QuickTypeFromSchema -SchemaFile "world-event.schema.json" -TopLevel "WorldEvent"
Invoke-QuickTypeFromSchema -SchemaFile "world-summary.schema.json" -TopLevel "WorldSummaryDto" -Subdirectory "World"
Invoke-QuickTypeFromSchema -SchemaFile "world-events-view.schema.json" -TopLevel "WorldEventsViewDto" -Subdirectory "World"
Invoke-QuickTypeFromSchema -SchemaFile "world-list-view.schema.json" -TopLevel "WorldListViewDto" -Subdirectory "World"
Invoke-QuickTypeFromSchema -SchemaFile "world-diagnostics.schema.json" -TopLevel "WorldDiagnosticsDto" -Subdirectory "World"
Invoke-QuickTypeFromSchema -SchemaFile "service-health.schema.json" -TopLevel "ServiceHealthDto" -Subdirectory "Diagnostics"
Invoke-QuickTypeFromSchema -SchemaFile "language/language.schema.json" -TopLevel "LanguageDto" -Subdirectory "Language"
Invoke-QuickTypeFromSchema -SchemaFile "language/orthform.dto.schema.json" -TopLevel "OrthFormDto" -Subdirectory "Language"
Invoke-QuickTypeFromSchema -SchemaFile "language/glyph.schema.json" -TopLevel "GlyphDto" -Subdirectory "Language"
Invoke-QuickTypeFromSchema -SchemaFile "language/sound-change-rule.schema.json" -TopLevel "SoundChangeRuleDto" -Subdirectory "Language"

# Geology
$GeologyNamespace = "SimWorld.Abstractions.Generated.Geology"
$GeologyConfigNamespace = "SimWorld.Abstractions.Generated.Geology.Configuration"
$GeologyEventsRegisteredNamespace = "SimWorld.Abstractions.Generated.Geology.Events.Registered"
$GeologyEventsAppliedNamespace = "SimWorld.Abstractions.Generated.Geology.Events.Applied"

Invoke-QuickTypeFromSchema -SchemaFile "geology/terrain-config.schema.json" -TopLevel "TerrainConfigDto" -Subdirectory "Geology" -NamespaceOverride $GeologyConfigNamespace
Invoke-QuickTypeFromSchema -SchemaFile "geology/terrain-keyframe.v1.schema.json" -TopLevel "TerrainKeyframeDto" -Subdirectory "Geology" -NamespaceOverride $GeologyNamespace
Invoke-QuickTypeFromSchema -SchemaFile "geology/terrain-anchoring-config.v1.schema.json" -TopLevel "TerrainAnchoringConfigDto" -Subdirectory "Geology" -NamespaceOverride $GeologyNamespace
Invoke-QuickTypeFromSchema -SchemaFile "events/geology/terrain-keyframe-registered.v1.schema.json" -TopLevel "TerrainKeyframeRegisteredEventPayload" -Subdirectory "Geology" -NamespaceOverride $GeologyEventsRegisteredNamespace
Invoke-QuickTypeFromSchema -SchemaFile "events/geology/terrain-keyframe-applied.v1.schema.json" -TopLevel "TerrainKeyframeAppliedEventPayload" -Subdirectory "Geology" -NamespaceOverride $GeologyEventsAppliedNamespace

Write-Host "DTO generation complete." -ForegroundColor Green
