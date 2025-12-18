using System.Text;

namespace SimWorld.Storage.Generators.Backends;

/// <summary>
/// Emitter for RocksDB repository implementations.
/// Uses IKeyValueStore for document storage with MessagePack serialization.
/// </summary>
internal sealed class RocksDbEmitter : IBackendEmitter
{
    public string BackendName => "RocksDB";

    public void EmitUsings(StringBuilder sb)
    {
        sb.AppendLine("using MessagePack;");
        sb.AppendLine("using SimWorld.Abstractions.Storage;");
    }

    public void EmitFields(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    private readonly IKeyValueStore _store;");
        sb.AppendLine($"    private const string CollectionPrefix = \"{model.CollectionName}:\";");
    }

    public void EmitConstructor(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine($"    public {model.ImplementationName}(IKeyValueStore store)");
        sb.AppendLine("    {");
        sb.AppendLine("        _store = store ?? throw new ArgumentNullException(nameof(store));");
        sb.AppendLine("    }");
    }

    public void EmitGetByIdMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public Task<{model.DomainType}?> GetByIdAsync(string id, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (string.IsNullOrEmpty(id))");
        sb.AppendLine("            throw new ArgumentException(\"Cannot be null or empty\", nameof(id));");
        sb.AppendLine();
        sb.AppendLine("        var key = System.Text.Encoding.UTF8.GetBytes(CollectionPrefix + id);");
        sb.AppendLine("        if (_store.TryGet(key, out var value))");
        sb.AppendLine("        {");
        sb.AppendLine($"            var doc = MessagePackSerializer.Deserialize<{model.DocumentType}>(value);");
        sb.AppendLine($"            return Task.FromResult<{model.DomainType}?>({model.MapperType}.ToDomain(doc));");
        sb.AppendLine("        }");
        sb.AppendLine($"        return Task.FromResult<{model.DomainType}?>(null);");
        sb.AppendLine("    }");
    }

    public void EmitListMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public Task<List<{model.DomainType}>> ListAsync(CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine($"        var results = new List<{model.DomainType}>();");
        sb.AppendLine("        var prefixBytes = System.Text.Encoding.UTF8.GetBytes(CollectionPrefix);");
        sb.AppendLine("        using var iterator = _store.CreateIterator();");
        sb.AppendLine("        iterator.Seek(prefixBytes);");
        sb.AppendLine();
        sb.AppendLine("        while (iterator.Valid())");
        sb.AppendLine("        {");
        sb.AppendLine("            var key = iterator.Key();");
        sb.AppendLine("            if (!key.AsSpan().StartsWith(prefixBytes))");
        sb.AppendLine("                break;");
        sb.AppendLine();
        sb.AppendLine($"            var doc = MessagePackSerializer.Deserialize<{model.DocumentType}>(iterator.Value());");
        sb.AppendLine($"            results.Add({model.MapperType}.ToDomain(doc));");
        sb.AppendLine("            iterator.Next();");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        return Task.FromResult(results);");
        sb.AppendLine("    }");
    }

    public void EmitListByWorldMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public Task<List<{model.DomainType}>> ListByWorldAsync(string worldId, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (string.IsNullOrEmpty(worldId))");
        sb.AppendLine("            throw new ArgumentException(\"Cannot be null or empty\", nameof(worldId));");
        sb.AppendLine();
        sb.AppendLine($"        var results = new List<{model.DomainType}>();");
        sb.AppendLine("        var prefixBytes = System.Text.Encoding.UTF8.GetBytes(CollectionPrefix);");
        sb.AppendLine("        using var iterator = _store.CreateIterator();");
        sb.AppendLine("        iterator.Seek(prefixBytes);");
        sb.AppendLine();
        sb.AppendLine("        while (iterator.Valid())");
        sb.AppendLine("        {");
        sb.AppendLine("            var key = iterator.Key();");
        sb.AppendLine("            if (!key.AsSpan().StartsWith(prefixBytes))");
        sb.AppendLine("                break;");
        sb.AppendLine();
        sb.AppendLine($"            var doc = MessagePackSerializer.Deserialize<{model.DocumentType}>(iterator.Value());");
        sb.AppendLine($"            if (doc.{model.WorldIdProperty} == worldId)");
        sb.AppendLine("            {");
        sb.AppendLine($"                results.Add({model.MapperType}.ToDomain(doc));");
        sb.AppendLine("            }");
        sb.AppendLine("            iterator.Next();");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        return Task.FromResult(results);");
        sb.AppendLine("    }");
    }

    public void EmitAddMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public Task AddAsync({model.DomainType} entity, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (entity == null)");
        sb.AppendLine("            throw new ArgumentNullException(nameof(entity));");
        sb.AppendLine();
        sb.AppendLine($"        var doc = {model.MapperType}.ToDocument(entity);");
        sb.AppendLine($"        var key = System.Text.Encoding.UTF8.GetBytes(CollectionPrefix + doc.{model.KeyProperty});");
        sb.AppendLine("        var value = MessagePackSerializer.Serialize(doc);");
        sb.AppendLine("        _store.Put(key, value);");
        sb.AppendLine("        return Task.CompletedTask;");
        sb.AppendLine("    }");
    }

    public void EmitUpdateMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public Task UpdateAsync({model.DomainType} entity, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (entity == null)");
        sb.AppendLine("            throw new ArgumentNullException(nameof(entity));");
        sb.AppendLine();
        sb.AppendLine($"        var doc = {model.MapperType}.ToDocument(entity);");
        sb.AppendLine($"        var key = System.Text.Encoding.UTF8.GetBytes(CollectionPrefix + doc.{model.KeyProperty});");
        sb.AppendLine("        var value = MessagePackSerializer.Serialize(doc);");
        sb.AppendLine("        _store.Put(key, value);");
        sb.AppendLine("        return Task.CompletedTask;");
        sb.AppendLine("    }");
    }

    public void EmitDeleteMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine("    public Task DeleteAsync(string id, CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (string.IsNullOrEmpty(id))");
        sb.AppendLine("            throw new ArgumentException(\"Cannot be null or empty\", nameof(id));");
        sb.AppendLine();
        sb.AppendLine("        var key = System.Text.Encoding.UTF8.GetBytes(CollectionPrefix + id);");
        sb.AppendLine("        _store.Delete(key);");
        sb.AppendLine("        return Task.CompletedTask;");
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
        sb.AppendLine($"    public {query.ReturnType} {query.MethodName}({parameters})");
        sb.AppendLine("    {");

        var isListReturn = query.ReturnType.Contains("List<") || query.ReturnType.Contains("IEnumerable<");
        var isCountReturn = query.ReturnType.Contains("int") || query.ReturnType.Contains("long");

        sb.AppendLine("        // RocksDB: prefix scan and filter in-memory");
        sb.AppendLine($"        var results = new List<{model.DocumentType}>();");
        sb.AppendLine("        var prefixBytes = System.Text.Encoding.UTF8.GetBytes(CollectionPrefix);");
        sb.AppendLine("        using var iterator = _store.CreateIterator();");
        sb.AppendLine("        iterator.Seek(prefixBytes);");
        sb.AppendLine();
        sb.AppendLine("        while (iterator.Valid())");
        sb.AppendLine("        {");
        sb.AppendLine("            var key = iterator.Key();");
        sb.AppendLine("            if (!key.AsSpan().StartsWith(prefixBytes))");
        sb.AppendLine("                break;");
        sb.AppendLine();
        sb.AppendLine($"            var doc = MessagePackSerializer.Deserialize<{model.DocumentType}>(iterator.Value());");
        sb.AppendLine("            results.Add(doc);");
        sb.AppendLine("            iterator.Next();");
        sb.AppendLine("        }");
        sb.AppendLine();

        if (isCountReturn)
        {
            sb.AppendLine("        return Task.FromResult((long)results.Count);");
        }
        else if (isListReturn)
        {
            if (query.MapResults)
            {
                sb.AppendLine($"        return Task.FromResult(results.Select({model.MapperType}.ToDomain).ToList());");
            }
            else
            {
                sb.AppendLine("        return Task.FromResult(results);");
            }
        }
        else
        {
            if (query.MapResults)
            {
                sb.AppendLine($"        var first = results.FirstOrDefault();");
                sb.AppendLine($"        return Task.FromResult(first == null ? null : {model.MapperType}.ToDomain(first));");
            }
            else
            {
                sb.AppendLine("        return Task.FromResult(results.FirstOrDefault());");
            }
        }

        sb.AppendLine("    }");
    }
}
