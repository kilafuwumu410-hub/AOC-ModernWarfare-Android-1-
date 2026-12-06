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

Failure here blocks all native-loader work. Keep 0.3.18 SAFE MODE as a fallback. CI build success is not device acceptance.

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

A managed exception can be reported by the plugin; a native segmentation fault may terminate the game process, so manual trigger is an opt-in diagnostic, not a guarantee that every native failure can be caught safely.

## Gate 3 — live read-only game data and territory topology

The user APK metadata audit has identified exact 4.5.2 names for NationBase, Nation, War, GameData, LandTile, TroopManager and WarBorder. See [AOC 4.5.2 metadata audit](AOC_4.5.2_METADATA_AUDIT_CN.md).

The 0.3.20 branch adds a read-only LandTile graph reader:
- verify runtime Nation.tiles and Nation.occupiedTiles element type before assuming List<LandTile>;
- read tile ID from x/y, current owner ID from _owner and four neighbor references;
- represent missing/null/unreadable edges as unknown;
- reject pocket classification when list schemas fail or ownership conflicts;
- retain country owned/occupied tile-list counts as geography metrics only.

**Static metadata does not prove the runtime generic element types or successful object reads.** This stage still requires the separate native diagnostic and on-device validation.

## Gate 4 — actual dynamic manpower display

Build a stable mapping from live game data to mod-side country and front IDs.

- Identify a verified source for each country's actual troop/manpower value.
- The 4.5.2 metadata exposes `NationBase.combatEfficiency`, `Nation.GetDisplayCE` and `TroopManager.CEToStep`; these form a combat-efficiency / troop-visual pipeline, not yet a confirmed soldier headcount.
- 0.3.20 adds raw CombatEfficiency Score sums for all participants on each war side. Label this as a score, never as people or soldiers.
- Aggregate all participating friendly countries and all participating enemy countries on each front.
- Keep actual manpower, combat efficiency, owned tile counts, reinforcements and visual troop objects as distinct values.
- TroopManager.unitsCount / marchersCount are global object counters, not per-country soldier counts.
- Inspect WarBorder.unitsByTile runtime value type before using it for any per-front visual count.
- First release the HUD as read-only display. Confirm values track live changes before altering gameplay.

**Acceptance:** at least two multi-country wars show correct, changing side totals; totals reconcile with verified source fields and do not double-count a country.

No per-country actual soldier count is currently verified.

## Gate 5 — real encirclement detection and pocket state

Use the actual LandTile owner and pright/pleft/pup/pdown references to construct the territory graph.

- A tile list must validate as List<LandTile> at runtime before capture.
- Resolve every tile coordinate and current owner.
- Resolve all four neighbor references.
- Treat null, unowned, water/non-ownable, missing or unreadable edges as unknown, never as hostile.
- Only a boundary whose owner belongs to the opposing participant list of the same War can count as hostile.
- 0.3.20 offers a diagnostic heuristic that excludes the largest connected friendly land component. This is not yet a verified capital/supply graph.
- Confirm the game's capital/supply root before promoting candidate detection to final encirclement status.
- Track pocket membership across consecutive snapshots to avoid one-frame false positives.

**Acceptance:** a test save with a manually created encirclement is detected; an open corridor, neutral edge or unknown edge is never classified as sealed; border changes update membership correctly.

## Gate 6 — in-game manpower attrition and pocket elimination

The current Core layer contains pure simulations for daily deployment/recovery, combat losses and sealed-pocket attrition. It does not currently write those results into the game.

The native bridge is read-only. Actual game effects require a separately reviewed, version-specific integration path:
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
| Multi-country manpower aggregation | Core simulation logic exists; no verified live manpower source |
| Reserve/deployment/loss model | Core simulation logic exists; not applied to game state |
| Nation / War reader | Source exists; native runtime and device schema validation still gated |
| Front combat-efficiency score | 0.3.20 aggregates NationBase.combatEfficiency across war participants; score semantics / UI conversion still need device validation |
| Nation tiles / occupiedTiles | 0.3.20 reader added; runtime collection type not yet device-verified |
| LandTile graph | 0.3.20 read-only reader added; runtime read and topology validation pending |
| Pocket candidate detector | Core graph algorithm and conservative unknown-boundary gates; live graph not tested |
| TroopManager reader | Reads global visual counters/collection descriptors; not per-country soldier headcount |
| WarBorder.unitsByTile | Metadata field found; runtime generic value type not verified |
| Native bridge | Read-only API; no write API |
| HUD/gameplay hooks | Not implemented |

## Definition of done

The feature is not called “actually integrated” until a real game save demonstrates the live HUD values and game-side state changes, and the result survives save/reload. CI builds and synthetic Core tests validate code, not device integration.


## 0.3.21 manual live diagnostic candidate

The user has confirmed that the 0.3.19 managed baseline can enter and play the game. The separate 0.3.21 branch now packages the Core assembly and ARM64 read-only sidecar behind an explicit in-game button.

- Native loading is not called from plugin Load, Awake, or Update.
- The user must press `START READ-ONLY DIAGNOSTIC` after entering the game.
- The native initialization attempt is one-shot per process; there is no automatic retry.
- `REFRESH GAME DATA` skips the full map scan. `SCAN MAP GRAPH` performs the expensive LandTile scan only after an explicit tap.
- The candidate displays current Nation / War / TroopManager diagnostics and raw CE score sums. It still does not know actual per-country soldier headcount.
- The candidate has no gameplay writes and does not modify saves or troop values.

This is a source / CI candidate until the 0.3.21 package passes on the target phone. If the manual native step crashes, return to 0.3.19 and do not retry blindly.

### Definition of completion remains unchanged

0.3.21 does not complete Gates 4–6. Actual dynamic manpower requires a verified live headcount source; real encirclement requires a validated supply/capital root and stable pocket tracking; attrition/elimination requires a verified, reversible game-side API or hook. Those steps cannot be honestly marked complete from static metadata or synthetic tests.


## 0.3.22 staged native diagnostic gate

0.3.21 crashed after the user pressed its one-shot native diagnostic button. The user disabled it and restored the 0.3.19 baseline successfully. The exact fault stage is unknown.

0.3.22 replaces that one-shot path with six individually triggered gates: private cache preparation, sidecar load, ABI/build identity, libil2cpp dlopen+dlsym preflight without calling IL2CPP functions, read-only bridge initialization, and VM-thread check. No scene object or gameplay data is read in this version.

The next gate after 0.3.22 is still not dynamic manpower. It must be a separate scene-root discovery probe, and must only be designed after the user confirms all six current gates pass on the target phone.
