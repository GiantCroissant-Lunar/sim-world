using System.Text.Json;
using Microsoft.Extensions.Logging;
using RulesEngine.Models;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Readers;

namespace SimWorld.Core.Causality;

/// <summary>
/// Evaluates causality rule conditions using Microsoft.RulesEngine.
/// Implements RFC-010 §8 Rule Engine Integration.
/// </summary>
public sealed class RulesEngineConditionEvaluator : IConditionEvaluator
{
    private readonly ILogger<RulesEngineConditionEvaluator>? _logger;
    private RulesEngine.RulesEngine? _rulesEngine;
    private readonly Dictionary<string, Workflow> _workflows = new();

    public RulesEngineConditionEvaluator(ILogger<RulesEngineConditionEvaluator>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Registers a causality rule with the rules engine.
    /// </summary>
    public void RegisterRule(CausalityRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        if (string.IsNullOrEmpty(rule.TriggerCondition))
        {
            return; // No condition to register
        }

        var workflowName = $"workflow_{rule.Id}";
        var workflow = new Workflow
        {
            WorkflowName = workflowName,
            Rules = new List<Rule>
            {
                new()
                {
                    RuleName = rule.Id,
                    SuccessEvent = rule.EffectEventType,
                    RuleExpressionType = RuleExpressionType.LambdaExpression,
                    Expression = rule.TriggerCondition
                }
            }
        };

        _workflows[rule.Id] = workflow;

        // Rebuild the rules engine with all workflows
        RebuildEngine();

        _logger?.LogDebug("Registered condition for rule {RuleId}: {Condition}",
            rule.Id, rule.TriggerCondition);
    }

    /// <summary>
    /// Unregisters a causality rule from the rules engine.
    /// </summary>
    public void UnregisterRule(string ruleId)
    {
        if (_workflows.Remove(ruleId))
        {
            RebuildEngine();
            _logger?.LogDebug("Unregistered condition for rule {RuleId}", ruleId);
        }
    }

    /// <inheritdoc />
    public async Task<bool> EvaluateAsync(
        CausalityRule rule,
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(trigger);

        // If no condition, always true
        if (string.IsNullOrEmpty(rule.TriggerCondition))
        {
            return true;
        }

        // If rule not registered, register it now
        if (!_workflows.ContainsKey(rule.Id))
        {
            RegisterRule(rule);
        }

        // If still no engine (shouldn't happen), return true
        if (_rulesEngine == null)
        {
            _logger?.LogWarning("RulesEngine not initialized for rule {RuleId}", rule.Id);
            return true;
        }

        try
        {
            // Build the evaluation context
            var context = await BuildContextAsync(trigger, worldState, ct).ConfigureAwait(false);

            // Execute the rule
            var workflowName = $"workflow_{rule.Id}";
            var results = await _rulesEngine.ExecuteAllRulesAsync(workflowName, context).ConfigureAwait(false);

            var result = results.FirstOrDefault();
            if (result == null)
            {
                _logger?.LogDebug("No result from rules engine for rule {RuleId}", rule.Id);
                return false;
            }

            _logger?.LogDebug("Rule {RuleId} condition evaluated to {Result}",
                rule.Id, result.IsSuccess);

            return result.IsSuccess;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error evaluating condition for rule {RuleId}: {Condition}",
                rule.Id, rule.TriggerCondition);
            return false; // Fail closed on errors
        }
    }

    private void RebuildEngine()
    {
        if (_workflows.Count == 0)
        {
            _rulesEngine = null;
            return;
        }

        var workflows = _workflows.Values.ToArray();
        var settings = new ReSettings
        {
            CustomTypes = new[] { typeof(PayloadHelpers), typeof(JsonElement) },
            EnableExceptionAsErrorMessage = true
        };

        _rulesEngine = new RulesEngine.RulesEngine(workflows, settings);
    }

    private static async Task<RuleParameter[]> BuildContextAsync(
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct)
    {
        // Build context object that the rule expressions can reference
        var payload = trigger.Payload.RootElement;

        // Get affected region if entity type is region-based
        object? affectedRegion = null;
        if (trigger.EntityType == "Region")
        {
            var region = await worldState.Regions.GetByIdAsync(trigger.EntityId, ct).ConfigureAwait(false);
            if (region != null)
            {
                affectedRegion = new
                {
                    id = region.Id.Value,
                    type = region.Type.ToString(),
                    biome = region.Biome ?? string.Empty,
                    parentId = region.ParentId?.Value,
                    level = region.Level,
                    status = region.Status.ToString()
                };
            }
        }

        // Create context with typed accessors
        var context = new CausalityContext
        {
            Payload = payload,
            EntityId = trigger.EntityId,
            EntityType = trigger.EntityType,
            DomainLayer = trigger.DomainLayer,
            Tick = trigger.Tick,
            AffectedRegion = affectedRegion
        };

        return new[] { new RuleParameter("input", context) };
    }
}

/// <summary>
/// Context object passed to rule expressions for evaluation.
/// </summary>
public sealed class CausalityContext
{
    /// <summary>
    /// The event payload as a JsonElement.
    /// </summary>
    public JsonElement Payload { get; init; }

    /// <summary>
    /// The ID of the entity affected by the trigger event.
    /// </summary>
    public string EntityId { get; init; } = string.Empty;

    /// <summary>
    /// The type of entity affected.
    /// </summary>
    public string EntityType { get; init; } = string.Empty;

    /// <summary>
    /// The domain layer of the trigger event.
    /// </summary>
    public string DomainLayer { get; init; } = string.Empty;

    /// <summary>
    /// The simulation tick when the event occurred.
    /// </summary>
    public long Tick { get; init; }

    /// <summary>
    /// Optional region data if the event affects a region.
    /// </summary>
    public object? AffectedRegion { get; init; }
}

/// <summary>
/// Helper methods for accessing JSON payload data in rule expressions.
/// </summary>
public static class PayloadHelpers
{
    /// <summary>
    /// Gets an integer value from a JSON element by property name.
    /// </summary>
    public static int GetInt(JsonElement element, string propertyName, int defaultValue = 0)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetInt32();
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a long value from a JSON element by property name.
    /// </summary>
    public static long GetLong(JsonElement element, string propertyName, long defaultValue = 0)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetInt64();
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a double value from a JSON element by property name.
    /// </summary>
    public static double GetDouble(JsonElement element, string propertyName, double defaultValue = 0.0)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetDouble();
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a string value from a JSON element by property name.
    /// </summary>
    public static string GetString(JsonElement element, string propertyName, string defaultValue = "")
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
        {
            return prop.GetString() ?? defaultValue;
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a boolean value from a JSON element by property name.
    /// </summary>
    public static bool GetBool(JsonElement element, string propertyName, bool defaultValue = false)
    {
        if (element.TryGetProperty(propertyName, out var prop))
        {
            return prop.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => defaultValue
            };
        }
        return defaultValue;
    }

    /// <summary>
    /// Checks if a property exists in a JSON element.
    /// </summary>
    public static bool HasProperty(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out _);
    }

    /// <summary>
    /// Gets the count of elements in a JSON array property.
    /// </summary>
    public static int GetArrayLength(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Array)
        {
            return prop.GetArrayLength();
        }
        return 0;
    }
}
