using System.Text;

namespace SimWorld.Storage.Generators.Backends;

/// <summary>
/// Emitter for ArangoDB repository implementations.
/// </summary>
internal sealed class ArangoDbEmitter : IBackendEmitter
{
    public string BackendName => "ArangoDB";

    public void EmitUsings(StringBuilder sb)
    {
        sb.AppendLine("using ArangoDB.Client;");
        sb.AppendLine("using SimWorld.Storage.ArangoDB;");
    }

    public void EmitFields(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    private readonly ArangoDbContext _context;");
        sb.AppendLine($"    private const string CollectionName = \"{model.CollectionName}\";");
    }

    public void EmitConstructor(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine($"    public {model.ImplementationName}(ArangoDbContext context)");
        sb.AppendLine("    {");
        sb.AppendLine("        _context = context ?? throw new ArgumentNullException(nameof(context));");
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
        sb.AppendLine("        using var db = _context.CreateDatabase();");
        sb.AppendLine($"        var doc = await db.Query<{model.DocumentType}>()");
        sb.AppendLine($"            .Where(d => d.{model.KeyProperty} == id)");
        sb.AppendLine("            .FirstOrDefaultAsync();");
        sb.AppendLine();
        sb.AppendLine($"        return doc == null ? null : {model.MapperType}.ToDomain(doc);");
        sb.AppendLine("    }");
    }

    public void EmitListMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine("    /// <inheritdoc />");
        sb.AppendLine($"    public async Task<List<{model.DomainType}>> ListAsync(CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        using var db = _context.CreateDatabase();");
        sb.AppendLine($"        var docs = await db.Query<{model.DocumentType}>()");
        sb.AppendLine("            .ToListAsync();");
        sb.AppendLine();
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
        sb.AppendLine("        using var db = _context.CreateDatabase();");
        sb.AppendLine($"        var docs = await db.Query<{model.DocumentType}>()");
        sb.AppendLine($"            .Where(d => d.{model.WorldIdProperty} == worldId)");
        sb.AppendLine("            .ToListAsync();");
        sb.AppendLine();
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
        sb.AppendLine("        using var db = _context.CreateDatabase();");
        sb.AppendLine($"        await db.InsertAsync<{model.DocumentType}>(doc);");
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
        sb.AppendLine("        using var db = _context.CreateDatabase();");
        sb.AppendLine($"        await db.UpdateByIdAsync<{model.DocumentType}>(CollectionName, doc);");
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
        sb.AppendLine("        using var db = _context.CreateDatabase();");
        sb.AppendLine($"        await db.RemoveByIdAsync<{model.DocumentType}>($\"{{CollectionName}}/{{id}}\");");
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
        sb.AppendLine("        using var db = _context.CreateDatabase();");

        // Build bind vars
        if (query.Parameters.Any())
        {
            sb.AppendLine("        var bindVars = new Dictionary<string, object>");
            sb.AppendLine("        {");
            foreach (var param in query.Parameters)
            {
                sb.AppendLine($"            {{ \"{param.Name}\", {param.Name}! }},");
            }
            sb.AppendLine("        };");
            sb.AppendLine();
        }

        // Determine return type handling
        var isListReturn = query.ReturnType.Contains("List<") || query.ReturnType.Contains("IEnumerable<");
        var isCountReturn = query.ReturnType.Contains("int") || query.ReturnType.Contains("long");

        if (isCountReturn)
        {
            sb.AppendLine($"        var result = await db.CreateStatement<long>(@\"{EscapeQuery(query.Query)}\")");
            if (query.Parameters.Any())
                sb.AppendLine("            .BindVars(bindVars)");
            sb.AppendLine("            .ToListAsync();");
            sb.AppendLine("        return result.FirstOrDefault();");
        }
        else if (isListReturn)
        {
            if (query.MapResults)
            {
                sb.AppendLine($"        var docs = await db.CreateStatement<{model.DocumentType}>(@\"{EscapeQuery(query.Query)}\")");
                if (query.Parameters.Any())
                    sb.AppendLine("            .BindVars(bindVars)");
                sb.AppendLine("            .ToListAsync();");
                sb.AppendLine($"        return docs.Select({model.MapperType}.ToDomain).ToList();");
            }
            else
            {
                sb.AppendLine($"        return await db.CreateStatement<{model.DocumentType}>(@\"{EscapeQuery(query.Query)}\")");
                if (query.Parameters.Any())
                    sb.AppendLine("            .BindVars(bindVars)");
                sb.AppendLine("            .ToListAsync();");
            }
        }
        else
        {
            // Single result
            if (query.MapResults)
            {
                sb.AppendLine($"        var doc = await db.CreateStatement<{model.DocumentType}>(@\"{EscapeQuery(query.Query)}\")");
                if (query.Parameters.Any())
                    sb.AppendLine("            .BindVars(bindVars)");
                sb.AppendLine("            .ToListAsync();");
                sb.AppendLine($"        var first = doc.FirstOrDefault();");
                sb.AppendLine($"        return first == null ? null : {model.MapperType}.ToDomain(first);");
            }
            else
            {
                sb.AppendLine($"        var result = await db.CreateStatement<{model.DocumentType}>(@\"{EscapeQuery(query.Query)}\")");
                if (query.Parameters.Any())
                    sb.AppendLine("            .BindVars(bindVars)");
                sb.AppendLine("            .ToListAsync();");
                sb.AppendLine("        return result.FirstOrDefault();");
            }
        }

        sb.AppendLine("    }");
    }

    private static string EscapeQuery(string query)
    {
        return query.Replace("\"", "\"\"").Replace("\r\n", "\n").Replace("\n", " ");
    }
}
