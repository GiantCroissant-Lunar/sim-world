using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions.Causality;

namespace SimWorld.Core.Causality;

/// <summary>
/// Controls propagation of causal chains to prevent infinite cascades.
/// Implements RFC-010 §7 propagation control.
/// </summary>
public sealed class PropagationController : IPropagationController
{
    private readonly ConcurrentDictionary<string, ChainState> _activeChains = new();
    private readonly ILogger<PropagationController>? _logger;

    /// <inheritdoc />
    public int GlobalMaxDepth { get; init; } = 10;

    /// <inheritdoc />
    public int MaxEventsPerChain { get; init; } = 1000;

    /// <inheritdoc />
    public TimeSpan MaxChainDuration { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Creates a new PropagationController with default limits.
    /// </summary>
    public PropagationController(ILogger<PropagationController>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Creates a new PropagationController with custom limits.
    /// </summary>
    public PropagationController(
        int globalMaxDepth,
        int maxEventsPerChain,
        TimeSpan maxChainDuration,
        ILogger<PropagationController>? logger = null)
    {
        GlobalMaxDepth = globalMaxDepth;
        MaxEventsPerChain = maxEventsPerChain;
        MaxChainDuration = maxChainDuration;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool ShouldContinue(string chainId, int currentDepth)
    {
        if (currentDepth >= GlobalMaxDepth)
        {
            _logger?.LogWarning("Causal chain {ChainId} hit global depth limit of {MaxDepth}", chainId, GlobalMaxDepth);
            StopChain(chainId, $"Exceeded global max depth of {GlobalMaxDepth}");
            return false;
        }

        if (!_activeChains.TryGetValue(chainId, out var state))
        {
            // New chain, create state
            state = new ChainState
            {
                ChainId = chainId,
                StartTime = DateTimeOffset.UtcNow,
                EventCount = 0,
                MaxDepth = 0,
                IsActive = true
            };
            _activeChains[chainId] = state;
            return true;
        }

        if (!state.IsActive)
        {
            return false;
        }

        if (state.EventCount >= MaxEventsPerChain)
        {
            _logger?.LogWarning("Causal chain {ChainId} hit event count limit of {MaxEvents}", chainId, MaxEventsPerChain);
            StopChain(chainId, $"Exceeded max events of {MaxEventsPerChain}");
            return false;
        }

        var elapsed = DateTimeOffset.UtcNow - state.StartTime;
        if (elapsed > MaxChainDuration)
        {
            _logger?.LogWarning("Causal chain {ChainId} hit duration limit of {MaxDuration}", chainId, MaxChainDuration);
            StopChain(chainId, $"Exceeded max duration of {MaxChainDuration}");
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public void RecordEvent(string chainId)
    {
        _activeChains.AddOrUpdate(
            chainId,
            _ => new ChainState
            {
                ChainId = chainId,
                StartTime = DateTimeOffset.UtcNow,
                EventCount = 1,
                MaxDepth = 1,
                IsActive = true
            },
            (_, state) =>
            {
                state.EventCount++;
                return state;
            });
    }

    /// <inheritdoc />
    public void CompleteChain(string chainId)
    {
        if (_activeChains.TryGetValue(chainId, out var state))
        {
            state.IsActive = false;
            state.CompletedTime = DateTimeOffset.UtcNow;
        }
    }

    /// <inheritdoc />
    public ChainStatistics? GetChainStatistics(string chainId)
    {
        if (!_activeChains.TryGetValue(chainId, out var state))
        {
            return null;
        }

        return new ChainStatistics
        {
            ChainId = chainId,
            EventCount = state.EventCount,
            CurrentDepth = state.MaxDepth,
            StartTime = state.StartTime,
            IsActive = state.IsActive,
            StopReason = state.StopReason
        };
    }

    private void StopChain(string chainId, string reason)
    {
        if (_activeChains.TryGetValue(chainId, out var state))
        {
            state.IsActive = false;
            state.StopReason = reason;
            state.CompletedTime = DateTimeOffset.UtcNow;
        }
    }

    private sealed class ChainState
    {
        public required string ChainId { get; init; }
        public required DateTimeOffset StartTime { get; init; }
        public int EventCount { get; set; }
        public int MaxDepth { get; set; }
        public bool IsActive { get; set; }
        public string? StopReason { get; set; }
        public DateTimeOffset? CompletedTime { get; set; }
    }
}
