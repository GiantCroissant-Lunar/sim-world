using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Primordial;

/// <summary>
/// Repository interface for managing Primordial lexemes.
/// </summary>
public interface IPrimordialLexemeRepository
{
    /// <summary>
    /// Gets a primordial lexeme by ID.
    /// </summary>
    /// <param name="id">The lexeme ID.</param>
    /// <returns>The primordial lexeme, or null if not found.</returns>
    Task<PrimordialLexeme?> GetAsync(string id);

    /// <summary>
    /// Gets all primordial lexemes.
    /// </summary>
    /// <returns>All primordial lexemes.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetAllAsync();

    /// <summary>
    /// Gets primordial lexemes by semantic field.
    /// </summary>
    /// <param name="field">The semantic field.</param>
    /// <returns>Lexemes in the specified field.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetBySemanticFieldAsync(SemanticField field);

    /// <summary>
    /// Gets primordial lexemes created at a specific tick.
    /// </summary>
    /// <param name="createdTick">The creation tick.</param>
    /// <returns>Lexemes created at the specified tick.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickAsync(CanonicalTick createdTick);

    /// <summary>
    /// Gets primordial lexemes created within a tick range.
    /// </summary>
    /// <param name="startTick">The start tick.</param>
    /// <param name="endTick">The end tick.</param>
    /// <returns>Lexemes created within the specified range.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick);

    /// <summary>
    /// Gets compound lexemes.
    /// </summary>
    /// <returns>All compound lexemes.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetCompoundsAsync();

    /// <summary>
    /// Gets root lexemes (non-compounds).
    /// </summary>
    /// <returns>All root lexemes.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetRootsAsync();

    /// <summary>
    /// Gets lexemes that contain a specific component.
    /// </summary>
    /// <param name="componentId">The component lexeme ID.</param>
    /// <returns>Lexemes containing the specified component.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetByCompoundComponentAsync(string componentId);

    /// <summary>
    /// Searches lexemes by term.
    /// </summary>
    /// <param name="searchTerm">The search term.</param>
    /// <returns>Lexemes matching the search term.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> SearchAsync(string searchTerm);

    /// <summary>
    /// Gets lexemes matching a phonological pattern.
    /// </summary>
    /// <param name="pattern">The phonological pattern.</param>
    /// <returns>Lexemes matching the pattern.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> GetByPhonologicalPatternAsync(string pattern);

    /// <summary>
    /// Checks if a lexeme exists.
    /// </summary>
    /// <param name="id">The lexeme ID.</param>
    /// <returns>True if the lexeme exists, false otherwise.</returns>
    Task<bool> ExistsAsync(string id);

    /// <summary>
    /// Gets the total count of lexemes.
    /// </summary>
    /// <returns>Total number of lexemes.</returns>
    Task<int> CountAsync();

    /// <summary>
    /// Gets the count of lexemes by semantic field.
    /// </summary>
    /// <param name="field">The semantic field.</param>
    /// <returns>Number of lexemes in the field.</returns>
    Task<int> CountBySemanticFieldAsync(SemanticField field);

    /// <summary>
    /// Gets the distribution of lexemes across semantic fields.
    /// </summary>
    /// <returns>Dictionary mapping fields to counts.</returns>
    Task<IDictionary<SemanticField, int>> GetFieldDistributionAsync();

    /// <summary>
    /// Creates a new primordial lexeme.
    /// </summary>
    /// <param name="lexeme">The lexeme to create.</param>
    /// <returns>The created lexeme.</returns>
    Task<PrimordialLexeme> CreateAsync(PrimordialLexeme lexeme);

    /// <summary>
    /// Creates multiple primordial lexemes.
    /// </summary>
    /// <param name="lexemes">The lexemes to create.</param>
    /// <returns>The created lexemes.</returns>
    Task<IReadOnlyList<PrimordialLexeme>> CreateManyAsync(IReadOnlyList<PrimordialLexeme> lexemes);

    /// <summary>
    /// Updates a primordial lexeme.
    /// </summary>
    /// <param name="lexeme">The lexeme to update.</param>
    /// <returns>The updated lexeme.</returns>
    Task<PrimordialLexeme> UpdateAsync(PrimordialLexeme lexeme);

    /// <summary>
    /// Deletes a primordial lexeme.
    /// </summary>
    /// <param name="id">The lexeme ID.</param>
    /// <returns>True if deleted successfully.</returns>
    Task<bool> DeleteAsync(string id);

    /// <summary>
    /// Deletes lexemes created at a specific tick.
    /// </summary>
    /// <param name="createdTick">The creation tick.</param>
    /// <returns>Number of deleted lexemes.</returns>
    Task<int> DeleteByCreatedTickAsync(CanonicalTick createdTick);

    /// <summary>
    /// Deletes lexemes created within a tick range.
    /// </summary>
    /// <param name="startTick">The start tick.</param>
    /// <param name="endTick">The end tick.</param>
    /// <returns>Number of deleted lexemes.</returns>
    Task<int> DeleteByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick);

    /// <summary>
    /// Validates the integrity of primordial lexeme relationships.
    /// </summary>
    /// <returns>True if integrity is valid.</returns>
    Task<bool> ValidateIntegrityAsync();

    /// <summary>
    /// Gets orphaned compounds (compounds with missing components).
    /// </summary>
    /// <returns>List of orphaned compound IDs.</returns>
    Task<IReadOnlyList<string>> GetOrphanedCompoundsAsync();
}
