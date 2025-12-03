using System.Collections.Generic;
using System.Text.Json;

namespace SimWorld.Host.Abstractions.Models;

public record RelatedEntity(
    string EntityId,
    string Name,
    string Type,
    string RelationType
);

public record EntityDetails(
    string EntityId,
    string EntityType,
    JsonDocument Properties,
    IReadOnlyList<RelatedEntity> Related,
    IReadOnlyList<WorldEventView> RecentEvents
);
