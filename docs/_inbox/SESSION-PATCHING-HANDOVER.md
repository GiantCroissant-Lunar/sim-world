# Session Patching (Mung-Bean → Sim-World) Handover

**Last updated:** 2025-12-15

## Goal

Enable Sim-World to **apply** micro-session changes exported by Mung-Bean as an **append-only** patch (`simworld_patch.json`).

The patch is intended to be **machine-applicable** and **tamper-evident**:

- Apply is allowed **only** when the target store’s domain heads at the anchor tick match the patch’s anchor heads.
- Each appended event is validated by deterministic **canonical JSON SHA256** hashing.
- After applying, the target store’s heads are checked against the patch’s expected end heads.

## What is implemented in Sim-World (current state)

### Patch DTOs

**File:** `project/plugins/SimWorld.EventSourcing/SessionPatching/SimWorldSessionPatch.cs`

Key types:

- `SimWorldSessionPatch`
  - `SchemaVersion`
  - `PatchId`
  - `SessionId?`
  - `WorldId`
  - `Anchor` (contains `CanonicalTick` + `DomainHeads`)
  - `EndDomainHeads` (expected heads after apply)
  - `DomainPatches` (per-domain append-only events)
  - `ExportedAt?`
- `SimWorldAnchor`
  - `WorldId`
  - `CanonicalTick`
  - `DomainHeads: IReadOnlyList<DomainHead>`
- `SimWorldDomainPatch`
  - `DomainLayer`
  - `Events: IReadOnlyList<SimWorldPatchEvent>`
- `SimWorldPatchEvent`
  - `SchemaVersion`, `Tick`, `EventType`, `DomainLayer`, `EntityType`, `EntityId`
  - `Payload: JsonElement`
  - `PreviousHash` + `Hash`
  - optional causal/description/scoring fields

### Patch applier service

**File:** `project/plugins/SimWorld.EventSourcing/SessionPatching/SimWorldSessionPatchApplier.cs`

`SimWorldSessionPatchApplier` currently:

- Requires `SimWorld.Storage.IEventStore`.
- Validates:
  - `patch.WorldId` matches `patch.Anchor.WorldId`.
  - Anchor tick is non-negative.
  - Anchor has domain heads.
- Fetches actual heads at anchor tick:
  - `_store.GetDomainHeadsAsync(patch.WorldId, patch.Anchor.CanonicalTick, ct)`
- For each expected anchor head:
  - Fails if missing domain.
  - Fails if `(HeadTick, HeadHash)` mismatch.
- Applies domain patches in deterministic order:
  - Domains sorted by `DomainLayer`.
  - Events must be ordered by tick (ascending) per domain.
  - For each event:
    - `PreviousHash` must equal the expected previous hash (starts from anchor head).
    - Recomputes hash using canonical JSON:
      - `Plate.TimeDete.Traceability.HashChain.CanonicalJsonHashComputer.ComputeHash(...)`
    - Appends via `_store.AppendAsync(...)`.
    - Verifies the store’s returned hash matches the patch’s hash.
- After all applies:
  - Fetches current heads:
    - `_store.GetChainHeadsAsync(patch.WorldId, ct)`
  - Verifies head hashes match `patch.EndDomainHeads`.

Outputs:

- `SimWorldSessionPatchApplyResult` with `IsApplied`, `Message`, and `AppliedDomainPatches`.

### Unit tests

**File:** `project/tests/SimWorld.Tests.Unit/EventSourcing/SimWorldSessionPatchApplierTests.cs`

Covers:

- Successful apply that advances a domain chain and verifies heads + chain integrity.
- Failure when anchor head is tampered.

### Hashing alignment work

- `project/plugins/SimWorld.EventSourcing/HashComputer.cs` now delegates to `CanonicalJsonHashComputer.ComputeHash(...)`.
- `project/plugins/SimWorld.EventSourcing/HashChainVerifier.cs` now delegates to `Plate.TimeDete.Traceability.HashChain.HashChainVerifier` and requires a `domainLayer` parameter to build a chain key.

### Event store surface

`project/contracts/SimWorld.Abstractions/Storage/IEventStore.cs` was extended to support:

- extra append metadata (`causalChainId`, `description`, `significanceScore`)
- `GetDomainHeadsAsync(string worldId, long canonicalTick, ...)`

This is necessary for anchor validation.

## How Mung-Bean provides the patch (contract expectation)

Mung-Bean exports a sidecar file:

- `simworld_patch.json`

Sim-World should treat it as authoritative input for apply. The applier assumes:

- Anchor heads represent the state vector at session start canonical tick.
- `DomainPatches` contains only events _after_ the anchor heads.
- Per-domain streams are contiguous via `PreviousHash`.

## Next session: Sim-World adjustments (recommended plan)

### 1) Wire the applier into DI

You need a place where `SimWorldSessionPatchApplier` can be resolved with an `IEventStore`.

Existing DI references:

- In-memory store is registered in:
  - `project/hosts/SimWorld.Window.Avalonia/Services/HostServiceCollectionExtensions.cs` (`AddInMemoryRepositories`)
- Arango store registration exists in:
  - `project/plugins/SimWorld.Storage.Events.ArangoDB/EventStoreServiceCollectionExtensions.cs` (`AddArangoDbEventStore`)

Next step:

- Add registration for `SimWorldSessionPatchApplier` (e.g. singleton) in the host(s) that will expose patch apply.

### 2) Add an apply endpoint in SimWorld.Api

**File:** `project/hosts/SimWorld.Api/Program.cs`

Notes:

- The API host is currently a WatsonWebserver with **static handlers** and mostly placeholder responses.
- To apply patches, you’ll need a way to access an `IEventStore` + `SimWorldSessionPatchApplier` inside route handlers.

Suggested endpoint shape:

- `POST /worlds/{worldId}/patches/apply`
  - Request body: JSON `SimWorldSessionPatch`
  - Server checks `worldId` path matches `patch.WorldId`.
  - Calls `ApplyAsync`.
  - Returns `200` with apply result if successful, else `409` or `400` with message.

Implementation approach options:

- **Option A (quick):** Build the store + applier in `RunServerAsync` and capture in closures for route handlers.
- **Option B (better):** Refactor `SimWorld.Api` to use the `Host` service provider (`builder.Services`) and pass resolved services into handlers.

### 3) Add integration tests focused on “API + apply”

Recommended tests to add in Sim-World:

- API test:
  - Start the WatsonWebserver in-process (or call the handler method directly if feasible).
  - Send a patch to the apply endpoint and validate:
    - status code
    - returned result
    - store heads
- Storage compatibility test:
  - Run applier against Arango-backed store (if you have an integration test environment).

### 4) Hardening / invariants to consider

- Decide whether the applier should require that the target store contains _exactly_ the same set of domains in the anchor (currently: it requires patch anchor domains to exist in store; extra store domains are tolerated).
- Decide whether `EndDomainHeads` should require exact match of all domains or only those present.
- Consider large patch payloads:
  - streaming JSON parsing
  - size limits
- Consider concurrency:
  - applying a patch should ideally be serialized per `(worldId)` or `(worldId, domainLayer)`.

## Quick pointers

- DTOs:
  - `project/plugins/SimWorld.EventSourcing/SessionPatching/SimWorldSessionPatch.cs`
- Applier:
  - `project/plugins/SimWorld.EventSourcing/SessionPatching/SimWorldSessionPatchApplier.cs`
- Unit tests:
  - `project/tests/SimWorld.Tests.Unit/EventSourcing/SimWorldSessionPatchApplierTests.cs`
- API host:
  - `project/hosts/SimWorld.Api/Program.cs`
- Arango store DI:
  - `project/plugins/SimWorld.Storage.Events.ArangoDB/EventStoreServiceCollectionExtensions.cs`
- In-memory store DI:
  - `project/hosts/SimWorld.Window.Avalonia/Services/HostServiceCollectionExtensions.cs`
