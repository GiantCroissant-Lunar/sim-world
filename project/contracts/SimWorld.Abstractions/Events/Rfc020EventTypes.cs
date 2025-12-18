namespace SimWorld.Abstractions.Events;

/// <summary>
/// Standard event type constants for RFC-020 World Creation Pipeline events.
/// These define the core world creation and bootstrap operations.
/// </summary>
#pragma warning disable CA1034 // Nested types should not be visible
public static class Rfc020EventTypes
{
    /// <summary>
    /// World domain event types for world lifecycle and creation.
    /// </summary>
    public static class WorldEvents
    {
        /// <summary>
        /// The first event in any world's history - world genesis.
        /// Domain: World, Entity: World
        /// </summary>
        public const string Genesis = "Genesis";

        /// <summary>
        /// World is ready for simulation after successful creation pipeline.
        /// Domain: World, Entity: World
        /// </summary>
        public const string WorldReady = "WorldReady";
    }

    /// <summary>
    /// Geology domain event types for terrain and physical world initialization.
    /// </summary>
    public static class GeologyEvents
    {
        /// <summary>
        /// Terrain source has been set and initialized.
        /// Domain: Geology, Entity: World
        /// </summary>
        public const string TerrainSourceSet = "TerrainSourceSet";

        /// <summary>
        /// Terrain keyframe has been registered for temporal terrain.
        /// Domain: Geology, Entity: TerrainKeyframe
        /// </summary>
        public const string TerrainKeyframeRegistered = "TerrainKeyframeRegistered";
    }

    /// <summary>
    /// Language domain event types for primordial vocabulary.
    /// </summary>
    public static class LanguageEvents
    {
        /// <summary>
        /// Primordial vocabulary has been created for the world.
        /// Domain: Language, Entity: PrimordialLexeme
        /// </summary>
        public const string PrimordialVocabularyCreated = "PrimordialVocabularyCreated";
    }
}
