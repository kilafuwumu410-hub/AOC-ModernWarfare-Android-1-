# AOC Modern Warfare — Runtime Integration Roadmap

## Non-negotiable order

The project advances through gated milestones. A later milestone must not be enabled by default before the previous one passes on the target phone.

## Gate 1 — managed startup stability (0.3.19)

**Scope:** one managed BepInEx plugin DLL, Unity Update callback and diagnostic overlay.

**Acceptance:**
- Plugin loads and creates the Unity component.
- Unity Update and overlay remain active for at least 10 minutes.
- Main menu -> active game -> main menu works.
- Two complete relaunches succeed with the plugin enabled.
- No background worker, native sidecar, IL2CPP bridge, or gameplay write is involved.

Failure here blocks all native-loader work. Keep 0.3.18 SAFE MODE as a fallback.

## Gate 2 — isolated native loader diagnostic (separate candidate)

**Scope:** restore native loading outside the managed baseline, behind an explicit manual trigger and a delayed in-game gate.

**Rules:**
- Native diagnostic is OFF by default.
- Never load a sidecar from the plugin's initial Load() call.
- Do not run native initialization automatically on the first Unity Update.
- Report each stage separately: sidecar file/ABI validation, load attempt, symbol resolution, target libil2cpp handle acquisition, bridge ABI check, runtime initialization and main-thread verification.
- Stop at the first failed stage and do not schedule blind retries.
- A failed diagnostic must not be re-enabled automatically on the next launch.
- Keep the managed-only build available as the recovery baseline.

A managed exception can be reported by the plugin; a native segmentation fault may terminate the game process, so the manual trigger is an opt-in diagnostic, not a guarantee that every native failure can be caught safely.

## Gate 3 — live read-only game data

Read only after Gate 2 passes on-device.

1. Locate and validate the live GameData root.
2. Validate Nation and War runtime types and participant fields.
3. Capture TroopManager counters and collection types.
4. Inspect Nation tile/occupied-tile/neighbour fields and the map's tile ownership and adjacency representation.
5. Export a stable snapshot with IDs, type names, field types, counts and errors.
6. Repeat snapshots while time advances and while wars/fronts change.

**Important:** TroopManager visual unit/march counts are render/transport object counts, not automatically a soldier headcount. Nation/War participant lists identify countries involved in a war, but do not by themselves provide manpower per country.

## Gate 4 — actual dynamic manpower display

Build a stable mapping from live game data to mod-side country and front IDs.

- Identify a verified source for each country's actual troop/manpower value.
- Aggregate all participating friendly countries and all participating enemy countries on each front.
- Keep active troops, reserves, reinforcements, and visual troop objects as distinct values.
- Update values from live game changes, not from a fabricated or fixed test dataset.
- First release the HUD as read-only display. Confirm its values track live changes before altering gameplay.

**Acceptance:** at least two multi-country wars show correct, changing side totals; totals reconcile with verified source fields and do not double-count a country.

## Gate 5 — real encirclement detection and pocket state

Create the territory graph from the game's actual map objects.

- Resolve each tile/territory ID.
- Resolve its owner nation.
- Resolve adjacent tiles from the verified neighbour representation.
- Determine the supply-connected component(s) from a verified supply/capital/core rule.
- Classify a pocket as sealed only if all its exposed boundaries are hostile and no unknown/unowned edge remains.
- Track pocket membership across consecutive snapshots to avoid one-frame false positives.

**Acceptance:** a test save with a manually created encirclement is detected; an open corridor is not classified as sealed; changes to borders update membership correctly.

## Gate 6 — in-game manpower attrition and pocket elimination

The current Core layer contains pure simulations for daily deployment/recovery, combat losses and sealed-pocket attrition. It does not currently write those results into the game.

The native bridge is read-only. Therefore actual game effects require a separately reviewed, version-specific integration path:
- identify a safe game API or method hook for troop/manpower changes;
- validate method signatures, field ownership, object lifetime and main-thread requirements;
- begin with a single reversible operation under an explicit opt-in switch;
- preserve save integrity and add a kill switch;
- verify game-side counters and UI reflect the change after save/reload.

Do not directly write raw IL2CPP object memory based only on field names or offsets. Do not call unverified gameplay methods.

**Acceptance:** in a backed-up test save, manpower decreases on an active front according to the mod's loss model; a sealed pocket loses manpower faster as supply collapses; unsealed pockets do not receive pocket attrition; encircled forces disappear only after the verified game-side unit/army removal path completes.

## Current implementation status

| Component | Current state |
|---|---|
| Multi-country manpower aggregation | Core simulation logic exists; no live game adapter |
| Reserve/deployment/loss model | Core simulation logic exists; not applied to game state |
| Encirclement graph detector | Core algorithm exists; game map graph not yet connected |
| Pocket attrition | Core simulation logic exists; no game-side troop loss |
| GameData Nation/War reader | Source exists; native runtime and on-device schema validation are still gated |
| TroopManager reader | Reads visual counters/collection descriptors; not per-country soldier headcount |
| Native bridge | Read-only API; no write API |
| HUD/gameplay hooks | Not implemented |

## Definition of done

The feature is not called “actually integrated” until a real game save demonstrates the live HUD values and game-side state changes, and the result survives save/reload. CI builds and synthetic Core tests validate code, not device integration.
