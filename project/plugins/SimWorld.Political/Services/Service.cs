using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Political.Services;
using SimWorld.Political;
using SimWorld.Ecs.Systems.Political;

namespace SimWorld.Political.Services;

public sealed class Service : IService
{
    private readonly IStateRepository _stateRepository;
    private readonly StateFormationSystem _stateFormationSystem;
    private readonly SuccessionSystem _successionSystem;
    private readonly WarSystem _warSystem;
    private readonly TreatySystem _treatySystem;

    public Service(
        IStateRepository stateRepository,
        StateFormationSystem stateFormationSystem,
        SuccessionSystem successionSystem,
        WarSystem warSystem,
        TreatySystem treatySystem)
    {
        _stateRepository = stateRepository ?? throw new ArgumentNullException(nameof(stateRepository));
        _stateFormationSystem = stateFormationSystem ?? throw new ArgumentNullException(nameof(stateFormationSystem));
        _successionSystem = successionSystem ?? throw new ArgumentNullException(nameof(successionSystem));
        _warSystem = warSystem ?? throw new ArgumentNullException(nameof(warSystem));
        _treatySystem = treatySystem ?? throw new ArgumentNullException(nameof(treatySystem));
    }

    public Task<State?> GetAsync(string stateId, CancellationToken ct = default)
    {
        return _stateRepository.GetAsync(stateId, ct);
    }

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
        CancellationToken ct = default)
    {
        return _stateFormationSystem.FormStateAsync(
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
    }

    public Task<State> DissolveStateAsync(
        string stateId,
        string dissolutionCause,
        string? successorStateId = null,
        CancellationToken ct = default)
    {
        return _stateFormationSystem.DissolveStateAsync(stateId, dissolutionCause, successorStateId, ct);
    }

    public Task<State> MergeStatesAsync(
        string mergedStateName,
        IEnumerable<string> constituentStateIds,
        GovernmentType governmentType,
        string dominantCultureId,
        string capitalId,
        string mergeType,
        CancellationToken ct = default)
    {
        return _stateFormationSystem.MergeStatesAsync(
            mergedStateName,
            constituentStateIds,
            governmentType,
            dominantCultureId,
            capitalId,
            mergeType,
            ct);
    }

    public Task<double> CalculateStateFormationProbabilityAsync(
        string regionId,
        string dominantCultureId,
        CancellationToken ct = default)
    {
        return _stateFormationSystem.CalculateStateFormationProbabilityAsync(regionId, dominantCultureId, ct);
    }

    public Task<State> TriggerSuccessionCrisisAsync(
        string stateId,
        string cause,
        string? previousRulerId = null,
        IEnumerable<string>? claimants = null,
        CancellationToken ct = default)
    {
        return _successionSystem.TriggerSuccessionCrisisAsync(stateId, cause, previousRulerId, claimants, ct);
    }

    public Task<State> ResolveSuccessionCrisisAsync(
        string stateId,
        string newRulerId,
        string resolutionType,
        double stabilityImpact = 0.1,
        double legitimacyImpact = 0.2,
        CancellationToken ct = default)
    {
        return _successionSystem.ResolveSuccessionCrisisAsync(stateId, newRulerId, resolutionType, stabilityImpact, legitimacyImpact, ct);
    }

    public Task<(State attacker, State defender)> DeclareWarAsync(
        string attackerStateId,
        string defenderStateId,
        string casusBelli,
        IEnumerable<string>? warGoals = null,
        CancellationToken ct = default)
    {
        return _warSystem.DeclareWarAsync(attackerStateId, defenderStateId, casusBelli, warGoals, ct);
    }

    public Task<(State stateA, State stateB)> SignPeaceTreatyAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        IEnumerable<string> terms,
        string? victorStateId = null,
        CancellationToken ct = default)
    {
        return _warSystem.SignPeaceTreatyAsync(stateAId, stateBId, treatyType, terms, victorStateId, ct);
    }

    public Task<(State stateA, State stateB)> FormAllianceAsync(
        string stateAId,
        string stateBId,
        string allianceType,
        CancellationToken ct = default)
    {
        return _warSystem.FormAllianceAsync(stateAId, stateBId, allianceType, ct);
    }

    public Task<(State stateA, State stateB)> BreakAllianceAsync(
        string stateAId,
        string stateBId,
        string breakReason,
        CancellationToken ct = default)
    {
        return _warSystem.BreakAllianceAsync(stateAId, stateBId, breakReason, ct);
    }

    public Task<double> CalculateWarProbabilityAsync(
        string stateAId,
        string stateBId,
        CancellationToken ct = default)
    {
        return _warSystem.CalculateWarProbabilityAsync(stateAId, stateBId, ct);
    }

    public Task<IReadOnlyList<State>> SignTreatyAsync(
        string treatyName,
        IEnumerable<string> signatoryStateIds,
        string treatyType,
        IEnumerable<string> terms,
        long? durationTicks = null,
        CancellationToken ct = default)
    {
        return _treatySystem.SignTreatyAsync(treatyName, signatoryStateIds, treatyType, terms, durationTicks, ct);
    }

    public Task<(State stateA, State stateB)> SignTradeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> tradeGoods,
        Dictionary<string, double>? tariffRates = null,
        long? durationTicks = null,
        CancellationToken ct = default)
    {
        return _treatySystem.SignTradeAgreementAsync(stateAId, stateBId, tradeGoods, tariffRates, durationTicks, ct);
    }

    public Task<IReadOnlyList<State>> SignDefensePactAsync(
        IEnumerable<string> signatoryStateIds,
        bool mutualDefense = true,
        bool aggressionClause = false,
        long? durationTicks = null,
        CancellationToken ct = default)
    {
        return _treatySystem.SignDefensePactAsync(signatoryStateIds, mutualDefense, aggressionClause, durationTicks, ct);
    }

    public Task<IReadOnlyList<State>> SignNonAggressionPactAsync(
        IEnumerable<string> signatoryStateIds,
        long? durationTicks = null,
        CancellationToken ct = default)
    {
        return _treatySystem.SignNonAggressionPactAsync(signatoryStateIds, durationTicks, ct);
    }

    public Task<(State stateA, State stateB)> SignCulturalExchangeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> exchangeTypes,
        long? durationTicks = null,
        CancellationToken ct = default)
    {
        return _treatySystem.SignCulturalExchangeAgreementAsync(stateAId, stateBId, exchangeTypes, durationTicks, ct);
    }

    public Task<double> CalculateTreatyProbabilityAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        CancellationToken ct = default)
    {
        return _treatySystem.CalculateTreatyProbabilityAsync(stateAId, stateBId, treatyType, ct);
    }
}
