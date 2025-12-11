using System.Threading.Tasks;

namespace SimWorld.Language.Abstractions;

/// <summary>
/// Defines the interface for the Language ECS system responsible for simulating
/// language evolution, sound changes, and linguistic events.
/// </summary>
/// <remarks>
/// The language system is responsible for:
/// <list type="bullet">
/// <item>Simulating sound changes and phonological evolution</item>
/// <item>Processing lexical borrowing between cultures</item>
/// <item>Detecting language splits (dialect divergence)</item>
/// <item>Emitting language events (LanguageSplit, SoundChange, Borrowing, ScriptReform)</item>
/// <item>Responding to political and cultural changes via causality engine</item>
/// </list>
/// </remarks>
public interface ILanguageSystem
{
    /// <summary>
    /// Updates the language state of the world for one simulation time step.
    /// </summary>
    /// <param name="world">The world context containing metadata and current state.</param>
    /// <param name="deltaTime">The time step duration in canonical units.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UpdateAsync(SimWorld.Abstractions.World world, float deltaTime);
}
