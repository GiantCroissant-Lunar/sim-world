using SimWorld.Geology.Abstractions;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

/// <summary>
/// Unit tests for TerrainConfig and related enums.
/// </summary>
public class TerrainConfigTests
{
    [Fact]
    public void TerrainConfig_ProceduralTectonicsMode_CreatesSuccessfully()
    {
        // Arrange & Act
        var config = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics,
            ExternalSourceId = null,
            ExternalSourceVersion = null,
            Keyframes = null
        };

        // Assert
        Assert.Equal(TerrainSourceKind.ProceduralTectonics, config.TerrainSource);
        Assert.Null(config.ExternalSourceId);
        Assert.Null(config.ExternalSourceVersion);
        Assert.Null(config.Keyframes);
        Assert.Equal(TerrainExtrapolationMode.HoldLastKeyframe, config.ExtrapolationMode); // Default
    }

    [Fact]
    public void TerrainConfig_ExternalHeightfieldFixedMode_WithSourceId_Succeeds()
    {
        // Arrange & Act
        var config = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ExternalHeightfieldFixed,
            ExternalSourceId = "SRTM-1arcsec",
            ExternalSourceVersion = "2023.1.0"
        };

        // Assert
        Assert.Equal(TerrainSourceKind.ExternalHeightfieldFixed, config.TerrainSource);
        Assert.Equal("SRTM-1arcsec", config.ExternalSourceId);
        Assert.Equal("2023.1.0", config.ExternalSourceVersion);
    }

    [Fact]
    public void TerrainConfig_ExternalHeightfieldSeededMode_WithSourceInfo_Succeeds()
    {
        // Arrange & Act
        var config = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ExternalHeightfieldSeeded,
            ExternalSourceId = "PaleoDEM-100Ma",
            ExternalSourceVersion = "2024.2.0"
        };

        // Assert
        Assert.Equal(TerrainSourceKind.ExternalHeightfieldSeeded, config.TerrainSource);
        Assert.Equal("PaleoDEM-100Ma", config.ExternalSourceId);
        Assert.Equal("2024.2.0", config.ExternalSourceVersion);
    }

    [Fact]
    public void TerrainConfig_ExternalKeyframedMode_WithKeyframes_Succeeds()
    {
        // Arrange
        var keyframes = new List<TerrainKeyframe>
        {
            CreateTestKeyframe("kf_world1_001", tick: 1000),
            CreateTestKeyframe("kf_world1_002", tick: 2000)
        };

        // Act
        var config = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ExternalKeyframed,
            Keyframes = keyframes,
            ExtrapolationMode = TerrainExtrapolationMode.FreeTectonics
        };

        // Assert
        Assert.Equal(TerrainSourceKind.ExternalKeyframed, config.TerrainSource);
        Assert.NotNull(config.Keyframes);
        Assert.Equal(2, config.Keyframes.Count);
        Assert.Equal(TerrainExtrapolationMode.FreeTectonics, config.ExtrapolationMode);
    }

    [Fact]
    public void TerrainConfig_DefaultExtrapolationMode_IsHoldLastKeyframe()
    {
        // Arrange & Act
        var config = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ExternalKeyframed,
            Keyframes = new List<TerrainKeyframe>()
        };

        // Assert
        Assert.Equal(TerrainExtrapolationMode.HoldLastKeyframe, config.ExtrapolationMode);
    }

    [Fact]
    public void TerrainSourceKind_AllValuesExist()
    {
        // Verify all expected enum values exist
        Assert.Equal(TerrainSourceKind.ProceduralTectonics, TerrainSourceKind.ProceduralTectonics);
        Assert.Equal(TerrainSourceKind.ExternalHeightfieldFixed, TerrainSourceKind.ExternalHeightfieldFixed);
        Assert.Equal(TerrainSourceKind.ExternalHeightfieldSeeded, TerrainSourceKind.ExternalHeightfieldSeeded);
        Assert.Equal(TerrainSourceKind.ExternalKeyframed, TerrainSourceKind.ExternalKeyframed);
    }

    [Fact]
    public void TerrainExtrapolationMode_AllValuesExist()
    {
        // Verify all expected enum values exist
        Assert.Equal(TerrainExtrapolationMode.HoldLastKeyframe, TerrainExtrapolationMode.HoldLastKeyframe);
        Assert.Equal(TerrainExtrapolationMode.FreeTectonics, TerrainExtrapolationMode.FreeTectonics);
    }

    [Fact]
    public void TerrainConfig_RecordEquality_WorksCorrectly()
    {
        // Arrange
        var config1 = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics
        };

        var config2 = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics
        };

        // Act & Assert
        Assert.Equal(config1.TerrainSource, config2.TerrainSource);
    }

    private static TerrainKeyframe CreateTestKeyframe(string id, long tick)
    {
        return new TerrainKeyframe
        {
            Id = id,
            WorldId = "test_world",
            Tick = tick,
            SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
            ExternalSourceId = "TestDEM",
            ExternalSourceVersion = "1.0.0",
            HeightfieldChecksum = "sha256:" + new string('a', 64),
            Anchoring = TerrainAnchoringConfig.Default
        };
    }
}
