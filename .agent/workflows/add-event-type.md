# Workflow: Add Event Type

## Overview

Add a new event type to the sim-world event sourcing system, including schema definition, DTO generation, event handler implementation, and graph integration.

## When to Use

- Adding new simulation behaviors (e.g., `Mutation`, `SemanticDrift`, `CultureSplit`)
- Implementing RFC features that require event tracking
- Extending domain layers with new event types

## Prerequisites

- [ ] Have a clear understanding of the event's purpose and payload
- [ ] Know which domain layer it belongs to (Species, Language, Culture, etc.)
- [ ] Reviewed [Event Sourcing Rules](../rules/event-sourcing.md)
- [ ] Reviewed [Schema Management Rules](../rules/schema-management.md)
- [ ] Reviewed [Graph Modeling Rules](../rules/graph-modeling.md)

---

## Steps

### 1. Design the Event

**Define the event's structure:**

- What data does it carry (payload)?
- Which entity does it affect?
- What triggers this event?
- What are the downstream effects?

**Questions to answer:**

- [ ] What is the event type name? (e.g., `SoundShift`, `Speciation`)
- [ ] Which domain layer? (Species, Language, Culture, Geology, etc.)
- [ ] What entity type does it target? (Language, Species, Region, etc.)
- [ ] What data goes in the payload?
- [ ] What graph changes result from this event?
- [ ] What is the significance score (1-10)?

**Example planning:**

```
Event: SoundShift
Domain: Language
Entity: Language
Payload:
  - languageId: string
  - ruleNotation: string (e.g., "p > b / V_V")
  - affectedLexemes: string[]
  - exampleChanges: { before: string, after: string }[]
Graph Effects:
  - No new documents
  - Update language document with new phonology
Significance: 4-5 (locally significant)
```

---

### 2. Create Payload Schema

**Create schema file:**

```bash
code project/schemas/<event-type>-payload.schema.json
```

**Schema template:**

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://sim-world.local/schemas/sound-shift-payload/v1.schema.json",
  "title": "SoundShiftPayload",
  "description": "Payload for SoundShift events in Language domain",
  "version": "1.0.0",
  "type": "object",
  "required": ["languageId", "ruleNotation", "affectedLexemes"],
  "properties": {
    "languageId": {
      "type": "string",
      "description": "ID of language undergoing sound shift"
    },
    "ruleNotation": {
      "type": "string",
      "description": "Sound change rule in standard notation"
    },
    "affectedLexemes": {
      "type": "array",
      "items": { "type": "string" },
      "description": "IDs of lexemes affected by this sound shift"
    },
    "exampleChanges": {
      "type": "array",
      "items": {
        "type": "object",
        "required": ["before", "after"],
        "properties": {
          "before": { "type": "string" },
          "after": { "type": "string" }
        }
      },
      "description": "Example word changes (for display/debugging)"
    }
  },
  "additionalProperties": false
}
```

**Validation:**

- [ ] Schema is valid JSON
- [ ] All required fields are defined
- [ ] Descriptions are clear
- [ ] `additionalProperties` is set to `false`

```bash
task validate-schemas
```

---

### 3. Generate DTOs

**Run QuickType:**

```bash
task generate-dtos
```

**Verify generated files:**

```bash
# Check output
ls project/contracts/SimWorld.Abstractions/Generated/*PayloadDto.g.cs
```

**Generated DTO example:**

```csharp
namespace SimWorld.Events.Dto;

public partial class SoundShiftPayloadDto
{
    public string LanguageId { get; set; }
    public string RuleNotation { get; set; }
    public List<string> AffectedLexemes { get; set; }
    public List<ExampleChange> ExampleChanges { get; set; }
}

public partial class ExampleChange
{
    public string Before { get; set; }
    public string After { get; set; }
}
```

---

### 4. Create Domain Event Model

**Create domain event record:**

```csharp
// project/contracts/SimWorld.Events/SoundShiftEvent.cs
namespace SimWorld.Events;

public sealed record SoundShiftEvent
{
    public required string LanguageId { get; init; }
    public required string RuleNotation { get; init; }
    public required IReadOnlyList<string> AffectedLexemes { get; init; }
    public required IReadOnlyList<ExampleChange> ExampleChanges { get; init; }
    
    public async Task<ValidationResult> ValidateAsync(IGraphDatabase db)
    {
        var errors = new List<string>();
        
        // Validate language exists
        var language = await db.GetDocument<Language>("languages", LanguageId);
        if (language == null)
            errors.Add($"Language {LanguageId} not found");
        
        // Validate affected lexemes exist
        foreach (var lexemeId in AffectedLexemes)
        {
            var lexeme = await db.GetDocument<Lexeme>("lexemes", lexemeId);
            if (lexeme == null)
                errors.Add($"Lexeme {lexemeId} not found");
        }
        
        return new ValidationResult(errors);
    }
}

public sealed record ExampleChange(string Before, string After);
```

---

### 5. Create Mapper

**Create mapper between DTO and domain:**

```csharp
// project/contracts/SimWorld.Events/Mapping/SoundShiftEventMapper.cs
namespace SimWorld.Events.Mapping;

public static class SoundShiftEventMapper
{
    public static SoundShiftEvent ToDomain(this SoundShiftPayloadDto dto)
    {
        return new SoundShiftEvent
        {
            LanguageId = dto.LanguageId,
            RuleNotation = dto.RuleNotation,
            AffectedLexemes = dto.AffectedLexemes.AsReadOnly(),
            ExampleChanges = dto.ExampleChanges
                .Select(e => new ExampleChange(e.Before, e.After))
                .ToList()
        };
    }
    
    public static SoundShiftPayloadDto ToDto(this SoundShiftEvent domain)
    {
        return new SoundShiftPayloadDto
        {
            LanguageId = domain.LanguageId,
            RuleNotation = domain.RuleNotation,
            AffectedLexemes = domain.AffectedLexemes.ToList(),
            ExampleChanges = domain.ExampleChanges
                .Select(e => new ExampleChangeDto { Before = e.Before, After = e.After })
                .ToList()
        };
    }
}
```

---

### 6. Implement Event Handler

**Create event handler:**

```csharp
// project/plugins/SimWorld.Plugins.Language/Events/SoundShiftEventHandler.cs
namespace SimWorld.Plugins.Language.Events;

public class SoundShiftEventHandler : IEventHandler<SoundShiftEvent>
{
    private readonly IGraphDatabase _graphDb;
    private readonly IEventRepository _events;
    private readonly ILogger<SoundShiftEventHandler> _logger;
    
    public async Task<ValidationResult> Validate(SoundShiftEvent evt)
    {
        return await evt.ValidateAsync(_graphDb);
    }
    
    public async Task Handle(WorldEvent rawEvent)
    {
        // Deserialize payload
        var payload = JsonSerializer.Deserialize<SoundShiftPayloadDto>(
            rawEvent.Payload.RootElement.GetRawText());
        
        var evt = payload.ToDomain();
        
        // Update language document in graph
        const string query = @"
            UPDATE @languageKey WITH {
                lastSoundShift: @eventId,
                lastSoundShiftTick: @tick,
                phonologyVersion: OLD.phonologyVersion + 1
            } IN languages
        ";
        
        await _graphDb.ExecuteAsync(query, new
        {
            languageKey = evt.LanguageId,
            eventId = rawEvent.Id,
            tick = rawEvent.Tick
        });
        
        // Log affected lexemes for debugging
        _logger.LogInformation(
            "Sound shift {Rule} affected {Count} lexemes in language {Language}",
            evt.RuleNotation, evt.AffectedLexemes.Count, evt.LanguageId);
    }
}
```

---

### 7. Register Event Handler

**Register in DI container:**

```csharp
// project/plugins/SimWorld.Plugins.Language/ServiceCollectionExtensions.cs
public static IServiceCollection AddLanguagePlugin(this IServiceCollection services)
{
    services.AddTransient<IEventHandler<SoundShiftEvent>, SoundShiftEventHandler>();
    
    // Register in event handler registry
    services.AddSingleton<EventHandlerRegistry>(sp =>
    {
        var registry = new EventHandlerRegistry();
        registry.Register("SoundShift", sp.GetRequiredService<IEventHandler<SoundShiftEvent>>());
        return registry;
    });
    
    return services;
}
```

---

### 8. Add Event Type to Registry

**Update event type enum/registry:**

```csharp
// project/contracts/SimWorld.Abstractions/Events/EventTypes.cs
public static class EventTypes
{
    // Domain: Language
    public const string SoundShift = "SoundShift";
    public const string SemanticDrift = "SemanticDrift";
    public const string ScriptReform = "ScriptReform";
    public const string LanguageSplit = "LanguageSplit";
    
    // Domain: Species
    public const string Speciation = "Speciation";
    public const string Mutation = "Mutation";
    public const string Extinction = "Extinction";
}
```

**Update schema registry:**

```csharp
// project/contracts/SimWorld.Abstractions/Events/EventSchemaRegistry.cs
public static class EventSchemaRegistry
{
    private static readonly Dictionary<string, string> EventTypeToSchema = new()
    {
        [EventTypes.SoundShift] = "sound-shift-payload.schema.json",
        [EventTypes.Speciation] = "speciation-payload.schema.json",
        // ... other events
    };
}
```

---

### 9. Write Tests

**Create unit tests:**

```csharp
// project/tests/SimWorld.Events.Tests/SoundShiftEventHandlerTests.cs
public class SoundShiftEventHandlerTests
{
    [Fact]
    public async Task Handle_ValidSoundShift_UpdatesLanguage()
    {
        // Arrange
        var mockDb = new Mock<IGraphDatabase>();
        var handler = new SoundShiftEventHandler(mockDb.Object, ...);
        
        var evt = new SoundShiftEvent
        {
            LanguageId = "lang_001",
            RuleNotation = "p > b / V_V",
            AffectedLexemes = new[] { "lex_001", "lex_002" },
            ExampleChanges = new[] 
            {
                new ExampleChange("papa", "baba")
            }
        };
        
        var worldEvent = CreateWorldEvent(EventTypes.SoundShift, evt.ToDto());
        
        // Act
        await handler.Handle(worldEvent);
        
        // Assert
        mockDb.Verify(db => db.ExecuteAsync(
            It.IsAny<string>(),
            It.Is<object>(p => /* verify parameters */)),
            Times.Once);
    }
}
```

---

### 10. Document and Test

**Add to RFC or documentation:**

```markdown
### SoundShift Event

**Domain**: Language  
**Significance**: 4-5 (locally significant)

**Payload**:
- `languageId`: ID of affected language
- `ruleNotation`: Sound change rule (e.g., "p > b / V_V")
- `affectedLexemes`: List of affected lexeme IDs
- `exampleChanges`: Example word changes

**Graph Effects**:
- Updates language document with new phonology version

**Triggering Conditions**:
- Language phonology drift over time
- Contact with neighboring languages
- Internal phonetic processes
```

**Test with sample world:**

```bash
# Generate sample world
task generate-sample-world --seed=42

# Verify event appears
task analyze-events --world-id=<worldId>
```

---

## Validation

- [ ] Schema validates with `task validate-schemas`
- [ ] DTOs generated successfully
- [ ] Domain model compiles
- [ ] Mapper tests pass
- [ ] Event handler tests pass
- [ ] Event appears in sample world simulation
- [ ] Graph updates are visible in ArangoDB
- [ ] Hash chain remains valid

---

## Common Issues

### Issue: Schema validation fails

**Solution**: Check for:
- Missing required fields
- Incorrect `$ref` references
- Invalid JSON syntax
- Missing `additionalProperties: false`

### Issue: QuickType generation fails

**Solution**:
- Verify schema is valid JSON
- Check schema `$id` is correctly formatted
- Ensure no circular references
- Try running `task validate-schemas` first

### Issue: Event handler not invoked

**Solution**:
- Verify handler is registered in DI
- Check event type string matches exactly
- Ensure handler implements `IEventHandler<T>`
- Check logs for registration errors

---

## Resources

- **[Event Sourcing Rules](../rules/event-sourcing.md)** - Event patterns
- **[Schema Management Rules](../rules/schema-management.md)** - Schema design
- **[RFC-002](../../docs/rfcs/002-event-sourcing-hash-chain.md)** - Event specification
- **[Commands](../commands/)** - Available automation commands
