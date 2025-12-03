namespace SimWorld.Ecs.Components;

public struct LanguageComponent
{
    public string LanguageId { get; set; }
    public string CurrentEra { get; set; }
    public long LastEvolutionTick { get; set; }
}
