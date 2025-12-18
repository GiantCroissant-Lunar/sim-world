using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Political.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<State?> GetAsync(string stateId, CancellationToken ct = default) =>
        Inner.GetAsync(stateId, ct);

    public Task<State> FormStateAsync(
        string stateName,
        GovernmentType governmentType,
        SuccessionType successionType,
        MilitaryDoctrine militaryDoctrine,
        string dominantCultureId,
        string capitalId,
        IEnumerable<string> controlledRegionIds,
        string formationCause,
        string? founderRulerId = null,
        CancellationToken ct = default) =>
        Inner.FormStateAsync(
            stateName,
            governmentType,
            successionType,
            militaryDoctrine,
            dominantCultureId,
            capitalId,
            controlledRegionIds,
            formationCause,
            founderRulerId,
            ct);

    public Task<State> DissolveStateAsync(
        string stateId,
        string dissolutionCause,
        string? successorStateId = null,
        CancellationToken ct = default) =>
        Inner.DissolveStateAsync(stateId, dissolutionCause, successorStateId, ct);

    public Task<State> MergeStatesAsync(
        string mergedStateName,
        IEnumerable<string> constituentStateIds,
        GovernmentType governmentType,
        string dominantCultureId,
        string capitalId,
        string mergeType,
        CancellationToken ct = default) =>
        Inner.MergeStatesAsync(mergedStateName, constituentStateIds, governmentType, dominantCultureId, capitalId, mergeType, ct);

    public Task<double> CalculateStateFormationProbabilityAsync(
        string regionId,
        string dominantCultureId,
        CancellationToken ct = default) =>
        Inner.CalculateStateFormationProbabilityAsync(regionId, dominantCultureId, ct);

    public Task<State> TriggerSuccessionCrisisAsync(
        string stateId,
        string cause,
        string? previousRulerId = null,
        IEnumerable<string>? claimants = null,
        CancellationToken ct = default) =>
        Inner.TriggerSuccessionCrisisAsync(stateId, cause, previousRulerId, claimants, ct);

    public Task<State> ResolveSuccessionCrisisAsync(
        string stateId,
        string newRulerId,
        string resolutionType,
        double stabilityImpact = 0.1,
        double legitimacyImpact = 0.2,
        CancellationToken ct = default) =>
        Inner.ResolveSuccessionCrisisAsync(stateId, newRulerId, resolutionType, stabilityImpact, legitimacyImpact, ct);

    public Task<(State attacker, State defender)> DeclareWarAsync(
        string attackerStateId,
        string defenderStateId,
        string casusBelli,
        IEnumerable<string>? warGoals = null,
        CancellationToken ct = default) =>
        Inner.DeclareWarAsync(attackerStateId, defenderStateId, casusBelli, warGoals, ct);

    public Task<(State stateA, State stateB)> SignPeaceTreatyAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        IEnumerable<string> terms,
        string? victorStateId = null,
        CancellationToken ct = default) =>
        Inner.SignPeaceTreatyAsync(stateAId, stateBId, treatyType, terms, victorStateId, ct);

    public Task<(State stateA, State stateB)> FormAllianceAsync(
        string stateAId,
        string stateBId,
        string allianceType,
        CancellationToken ct = default) =>
        Inner.FormAllianceAsync(stateAId, stateBId, allianceType, ct);

    public Task<(State stateA, State stateB)> BreakAllianceAsync(
        string stateAId,
        string stateBId,
        string breakReason,
        CancellationToken ct = default) =>
        Inner.BreakAllianceAsync(stateAId, stateBId, breakReason, ct);

    public Task<double> CalculateWarProbabilityAsync(
        string stateAId,
        string stateBId,
        CancellationToken ct = default) =>
        Inner.CalculateWarProbabilityAsync(stateAId, stateBId, ct);

    public Task<IReadOnlyList<State>> SignTreatyAsync(
        string treatyName,
        IEnumerable<string> signatoryStateIds,
        string treatyType,
        IEnumerable<string> terms,
        long? durationTicks = null,
        CancellationToken ct = default) =>
        Inner.SignTreatyAsync(treatyName, signatoryStateIds, treatyType, terms, durationTicks, ct);

    public Task<(State stateA, State stateB)> SignTradeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> tradeGoods,
        Dictionary<string, double>? tariffRates = null,
        long? durationTicks = null,
        CancellationToken ct = default) =>
        Inner.SignTradeAgreementAsync(stateAId, stateBId, tradeGoods, tariffRates, durationTicks, ct);

    public Task<IReadOnlyList<State>> SignDefensePactAsync(
        IEnumerable<string> signatoryStateIds,
        bool mutualDefense = true,
        bool aggressionClause = false,
        long? durationTicks = null,
        CancellationToken ct = default) =>
        Inner.SignDefensePactAsync(signatoryStateIds, mutualDefense, aggressionClause, durationTicks, ct);

    public Task<IReadOnlyList<State>> SignNonAggressionPactAsync(
        IEnumerable<string> signatoryStateIds,
        long? durationTicks = null,
        CancellationToken ct = default) =>
        Inner.SignNonAggressionPactAsync(signatoryStateIds, durationTicks, ct);

    public Task<(State stateA, State stateB)> SignCulturalExchangeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> exchangeTypes,
        long? durationTicks = null,
        CancellationToken ct = default) =>
        Inner.SignCulturalExchangeAgreementAsync(stateAId, stateBId, exchangeTypes, durationTicks, ct);

    public Task<double> CalculateTreatyProbabilityAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        CancellationToken ct = default) =>
        Inner.CalculateTreatyProbabilityAsync(stateAId, stateBId, treatyType, ct);
}
