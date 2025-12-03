using System.Collections.Generic;

namespace SimWorld.Ecs.Components;

public struct SoundChangeStateComponent
{
    public List<string> AppliedRuleIds { get; set; }
    public List<string> PendingRuleIds { get; set; }
}
