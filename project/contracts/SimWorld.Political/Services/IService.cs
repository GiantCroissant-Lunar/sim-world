namespace SimWorld.Political.Services;

[global::Plate.SCG.Resilience.Decorator.Attributes.Resilient("simworld.political.service")]
public interface IService
{
    Task<State?> GetAsync(string stateId, CancellationToken ct = default);

    Task<State> FormStateAsync(
        string stateName,
        GovernmentType governmentType,
        SuccessionType successionType,
        MilitaryDoctrine militaryDoctrine,
        string dominantCultureId,
        string capitalId,
        IEnumerable<string> controlledRegionIds,
        string formationCause,
        string? founderRulerId = null,
        CancellationToken ct = default);

    Task<State> DissolveStateAsync(
        string stateId,
        string dissolutionCause,
        string? successorStateId = null,
        CancellationToken ct = default);

    Task<State> MergeStatesAsync(
        string mergedStateName,
        IEnumerable<string> constituentStateIds,
        GovernmentType governmentType,
        string dominantCultureId,
        string capitalId,
        string mergeType,
        CancellationToken ct = default);

    Task<double> CalculateStateFormationProbabilityAsync(
        string regionId,
        string dominantCultureId,
        CancellationToken ct = default);

    Task<State> TriggerSuccessionCrisisAsync(
        string stateId,
        string cause,
        string? previousRulerId = null,
        IEnumerable<string>? claimants = null,
        CancellationToken ct = default);

    Task<State> ResolveSuccessionCrisisAsync(
        string stateId,
        string newRulerId,
        string resolutionType,
        double stabilityImpact = 0.1,
        double legitimacyImpact = 0.2,
        CancellationToken ct = default);

    Task<(State attacker, State defender)> DeclareWarAsync(
        string attackerStateId,
        string defenderStateId,
        string casusBelli,
        IEnumerable<string>? warGoals = null,
        CancellationToken ct = default);

    Task<(State stateA, State stateB)> SignPeaceTreatyAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        IEnumerable<string> terms,
        string? victorStateId = null,
        CancellationToken ct = default);

    Task<(State stateA, State stateB)> FormAllianceAsync(
        string stateAId,
        string stateBId,
        string allianceType,
        CancellationToken ct = default);

    Task<(State stateA, State stateB)> BreakAllianceAsync(
        string stateAId,
        string stateBId,
        string breakReason,
        CancellationToken ct = default);

    Task<double> CalculateWarProbabilityAsync(
        string stateAId,
        string stateBId,
        CancellationToken ct = default);

    Task<IReadOnlyList<State>> SignTreatyAsync(
        string treatyName,
        IEnumerable<string> signatoryStateIds,
        string treatyType,
        IEnumerable<string> terms,
        long? durationTicks = null,
        CancellationToken ct = default);

    Task<(State stateA, State stateB)> SignTradeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> tradeGoods,
        Dictionary<string, double>? tariffRates = null,
        long? durationTicks = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<State>> SignDefensePactAsync(
        IEnumerable<string> signatoryStateIds,
        bool mutualDefense = true,
        bool aggressionClause = false,
        long? durationTicks = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<State>> SignNonAggressionPactAsync(
        IEnumerable<string> signatoryStateIds,
        long? durationTicks = null,
        CancellationToken ct = default);

    Task<(State stateA, State stateB)> SignCulturalExchangeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> exchangeTypes,
        long? durationTicks = null,
        CancellationToken ct = default);

    Task<double> CalculateTreatyProbabilityAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        CancellationToken ct = default);
}
