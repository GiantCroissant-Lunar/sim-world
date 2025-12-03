using System.Collections.Generic;

namespace SimWorld.Ecs.Components;

public struct LexiconComponent
{
    public List<string> LexemeIds { get; set; }
}
