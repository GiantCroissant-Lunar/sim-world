# Progress Log

This document is a living log for tracking ongoing work in this repository.

## How to use

- Add a new entry under **Log** when you make meaningful progress (feature complete, refactor milestone, build/test green, notable failure + fix).
- Keep **Current Focus** and **Open Questions / Risks** up to date.
- Prefer linking to RFCs, issues, and relevant files.

---

## Current Focus

- Event Store Unification Refactor
  - Unify all event-related operations around `SimWorld.Storage.IEventStore`.
  - Ensure RFC-002 per-domain hash chain behavior is used everywhere.
  - Remove/migrate remaining legacy call sites (`AppendEvent`, `QueryEvents`, `VerifyIntegrity`, `GetLastEvent`).

## Key Links

- RFC-002: `docs/rfcs/002-event-sourcing-hash-chain.md`
- Event store interface: `project/contracts/SimWorld.Abstractions/Storage/IEventStore.cs`
- Arango implementation(s):
  - `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEventStore.cs`
  - `project/plugins/SimWorld.Storage.Events.ArangoDB/Repositories/ArangoEventStore.cs`

---

## Milestones

- [x] Extend canonical `AppendAsync()` to support event metadata
- [x] Update ArangoDB event store implementations for new metadata
- [x] Migrate core services/systems and tests off legacy event store API
- [x] Fix Avalonia host DI wiring to resolve canonical `IEventStore`
- [x] Build + tests green

---

## Log

### 2025-12-12 — Event Store Unification: build/test green

#### Summary

Migrated remaining legacy event-store call sites to the canonical `SimWorld.Storage.IEventStore` API and verified the repository builds and tests pass.

#### Changes

- Canonical API:
  - Extended `SimWorld.Storage.IEventStore.AppendAsync()` with optional `causalChainId`, `description`, `significanceScore` so metadata can flow through the canonical pipeline.
- Storage:
  - Updated ArangoDB event store implementations to accept and persist the new metadata fields.
- Core + World creation:
  - Migrated world creation/services to use `AppendAsync` / `GetEventsAsync` / `GetLatestEventAsync` / `VerifyChainAsync`.
- Avalonia host:
  - Updated DI wiring to resolve canonical `IEventStore`.
  - Ensured in-memory mode has a canonical event store implementation.
- Tests:
  - Updated unit/integration tests and fakes/mocks to target canonical `SimWorld.Storage.IEventStore`.

#### Verification

- `dotnet build SimWorld.sln` (from `project/`) — OK
- `dotnet test SimWorld.sln` (from `project/`) — OK

#### Notes

- There is still a warning about a missing referenced project (`PluginArchi.Contracts.csproj`) in one of the test runs, but it did not fail build or tests.

---

## Open Questions / Risks

- Do we want to fully delete or deprecate legacy `SimWorld.Abstractions.IEventStore` (if it still exists) after all call sites are migrated?
- Ensure there is exactly one “canonical” ArangoDB event store plugin going forward (currently there are two ArangoEventStore implementations under different plugins).
- Address the referenced-project warning for `PluginArchi.Contracts.csproj` (optional cleanup).

---

## Template (copy/paste for new entries)

### YYYY-MM-DD — <short title>

#### Summary

<1-3 sentences>

#### Changes

- <bullet>
- <bullet>

#### Verification

- `dotnet build SimWorld.sln` — <OK/FAIL + notes>
- `dotnet test SimWorld.sln` — <OK/FAIL + notes>

#### Follow-ups

- <bullet>
