using System.Text;

namespace SimWorld.Storage.Generators;

/// <summary>
/// Interface for backend-specific code emitters.
/// Each backend (ArangoDB, LiteDB, RocksDB, InMemory) implements this to generate
/// repository code for that specific storage provider.
/// </summary>
internal interface IBackendEmitter
{
    /// <summary>
    /// Gets the backend identifier (e.g., "ArangoDB", "LiteDB", "RocksDB", "InMemory").
    /// </summary>
    string BackendName { get; }

    /// <summary>
    /// Generates the using statements required for this backend.
    /// </summary>
    void EmitUsings(StringBuilder sb);

    /// <summary>
    /// Generates the class fields required for this backend.
    /// </summary>
    void EmitFields(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates the constructor for this backend.
    /// </summary>
    void EmitConstructor(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates the GetByIdAsync method for this backend.
    /// </summary>
    void EmitGetByIdMethod(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates the ListAsync method for this backend.
    /// </summary>
    void EmitListMethod(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates the ListByWorldAsync method for this backend.
    /// </summary>
    void EmitListByWorldMethod(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates the AddAsync method for this backend.
    /// </summary>
    void EmitAddMethod(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates the UpdateAsync method for this backend.
    /// </summary>
    void EmitUpdateMethod(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates the DeleteAsync method for this backend.
    /// </summary>
    void EmitDeleteMethod(StringBuilder sb, RepositoryModel model);

    /// <summary>
    /// Generates a custom query method for this backend.
    /// </summary>
    void EmitCustomQueryMethod(StringBuilder sb, RepositoryModel model, CustomQueryModel query);
}
