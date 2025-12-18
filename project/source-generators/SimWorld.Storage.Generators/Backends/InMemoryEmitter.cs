using System.Text;

namespace SimWorld.Storage.Generators.Backends;

/// <summary>
/// Emitter for InMemory repository implementations (for testing).
/// </summary>
internal sealed class InMemoryEmitter : IBackendEmitter
{
    public string BackendName => "InMemory";

    public void EmitUsings(StringBuilder sb)
    {
        sb.AppendLine("using System.Collections.Concurrent;");
        sb.AppendLine("using SimWorld.Abstractions.Storage;");
    }

    public void EmitFields(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    private readonly IDocumentStore _store;");
        sb.AppendLine($"    private const string CollectionName = \"{model.CollectionName}\";");
    }

    public void EmitConstructor(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine($"    public {model.ImplementationName}(IDocumentStore store)");
        sb.AppendLine("    {");
        sb.AppendLine("        _store = store ?? throw new ArgumentNullException(nameof(store));");
        sb.AppendLine("    }");
    }

    public void EmitGetByIdMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public async Task<{model.DomainType}?> GetByIdAsync(string id, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (string.IsNullOrEmpty(id))");
        sb.AppendLine("            throw new ArgumentException(\"Cannot be null or empty\", nameof(id));");
        sb.AppendLine();
        sb.AppendLine($"        var doc = await _store.GetAsync<{model.DocumentType}>(CollectionName, id, cancellationToken);");
        sb.AppendLine($"        return doc == null ? null : {model.MapperType}.ToDomain(doc);");
        sb.AppendLine("    }");
    }

    public void EmitListMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public async Task<List<{model.DomainType}>> ListAsync(CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine($"        var docs = await _store.QueryAsync<{model.DocumentType}>(CollectionName, _ => true, cancellationToken: cancellationToken);");
        sb.AppendLine($"        return docs.Select({model.MapperType}.ToDomain).ToList();");
        sb.AppendLine("    }");
    }

    public void EmitListByWorldMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public async Task<List<{model.DomainType}>> ListByWorldAsync(string worldId, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (string.IsNullOrEmpty(worldId))");
        sb.AppendLine("            throw new ArgumentException(\"Cannot be null or empty\", nameof(worldId));");
        sb.AppendLine();
        sb.AppendLine($"        var docs = await _store.QueryAsync<{model.DocumentType}>(CollectionName, d => d.{model.WorldIdProperty} == worldId, cancellationToken: cancellationToken);");
        sb.AppendLine($"        return docs.Select({model.MapperType}.ToDomain).ToList();");
        sb.AppendLine("    }");
    }

    public void EmitAddMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public async Task AddAsync({model.DomainType} entity, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (entity == null)");
        sb.AppendLine("            throw new ArgumentNullException(nameof(entity));");
        sb.AppendLine();
        sb.AppendLine($"        var doc = {model.MapperType}.ToDocument(entity);");
        sb.AppendLine($"        await _store.UpsertAsync(CollectionName, doc.{model.KeyProperty}, doc, cancellationToken);");
        sb.AppendLine("    }");
    }

    public void EmitUpdateMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public async Task UpdateAsync({model.DomainType} entity, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (entity == null)");
        sb.AppendLine("            throw new ArgumentNullException(nameof(entity));");
        sb.AppendLine();
        sb.AppendLine($"        var doc = {model.MapperType}.ToDocument(entity);");
        sb.AppendLine($"        await _store.UpsertAsync(CollectionName, doc.{model.KeyProperty}, doc, cancellationToken);");
        sb.AppendLine("    }");
    }

    public void EmitDeleteMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine("    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (string.IsNullOrEmpty(id))");
        sb.AppendLine("            throw new ArgumentException(\"Cannot be null or empty\", nameof(id));");
        sb.AppendLine();
        sb.AppendLine($"        await _store.DeleteAsync<{model.DocumentType}>(CollectionName, id, cancellationToken);");
        sb.AppendLine("    }");
    }

    public void EmitCustomQueryMethod(StringBuilder sb, RepositoryModel model, CustomQueryModel query)
    {
        var parameters = string.Join(", ", query.Parameters.Select(p =>
            p.HasDefaultValue ? $"{p.Type} {p.Name} = {p.DefaultValue}" : $"{p.Type} {p.Name}"));

        if (!string.IsNullOrEmpty(parameters))
            parameters += ", ";
        parameters += "CancellationToken cancellationToken = default";

        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public async {query.ReturnType} {query.MethodName}({parameters})");
        sb.AppendLine("    {");

        var isListReturn = query.ReturnType.Contains("List<") || query.ReturnType.Contains("IEnumerable<");
        var isCountReturn = query.ReturnType.Contains("int") || query.ReturnType.Contains("long");

        sb.AppendLine("        // InMemory: fetch all and filter in-memory");
        sb.AppendLine($"        var docs = await _store.QueryAsync<{model.DocumentType}>(CollectionName, _ => true, cancellationToken: cancellationToken);");

        if (isCountReturn)
        {
            sb.AppendLine("        return docs.Count();");
        }
        else if (isListReturn)
        {
            if (query.MapResults)
            {
                sb.AppendLine($"        return docs.Select({model.MapperType}.ToDomain).ToList();");
            }
            else
            {
                sb.AppendLine("        return docs.ToList();");
            }
        }
        else
        {
            if (query.MapResults)
            {
                sb.AppendLine($"        var first = docs.FirstOrDefault();");
                sb.AppendLine($"        return first == null ? null : {model.MapperType}.ToDomain(first);");
            }
            else
            {
                sb.AppendLine("        return docs.FirstOrDefault();");
            }
        }

        sb.AppendLine("    }");
    }
}
