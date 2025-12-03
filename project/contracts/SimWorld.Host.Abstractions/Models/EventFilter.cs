using System.Collections.Generic;

namespace SimWorld.Host.Abstractions.Models;

public record EventFilter(
    IReadOnlyList<string>? DomainLayers = null,
    IReadOnlyList<string>? EventTypes = null,
    string? EntityId = null,
    string? CausalChainId = null
);
