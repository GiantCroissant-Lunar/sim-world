using System.Collections.Generic;

namespace SimWorld.Host.Abstractions.Models;

public record CausalChainView(
    string ChainId,
    WorldEventView RootEvent,
    IReadOnlyList<CausalChainNode> Nodes
);

public record CausalChainNode(
    WorldEventView Event,
    IReadOnlyList<CausalChainNode> Children
);
