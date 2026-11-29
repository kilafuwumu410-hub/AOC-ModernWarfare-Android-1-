# AOC Modern Warfare 0.3.19 MANAGED BASELINE

## Purpose

0.3.19 is a smaller managed-only candidate intended to confirm that the BepInEx plugin and Unity callback can start and remain active without native runtime activity.

## Changes from 0.3.18

- HostProbe version: `0.3.19.0`.
- The package contains only `AOC.ModernWarfare.HostProbe.dll`.
- Removed the HostProbe reference to the Core assembly.
- Removed the first-frame background-thread synchronization-context test.
- Removed file trace initialization from the plugin load path.
- The active plugin does not call the native loader, `libil2cpp.so`, IL2CPP bridge, live snapshot readers, or gameplay APIs.
- The overlay reports `MANAGED_ONLY_NATIVE_DISABLED`.

## Expected overlay

Title: `AOC Modern Warfare 0.3.19 — MANAGED BASELINE`

- Plugin component: ACTIVE
- Unity Update: OK
- Runtime: `MANAGED_ONLY_NATIVE_DISABLED`
- Frame and Update counters continue to advance.
- Native loader: OFF
- IL2CPP: untouched

## Device acceptance gate

The candidate is not considered device-verified until all of the following are confirmed on the target phone:

1. MOD enabled and game reaches the main menu.
2. Overlay appears and reports Plugin ACTIVE / Unity Update OK.
3. The frame and update counters continue increasing for at least 10 minutes.
4. Entering and leaving a game session does not crash or disable the component.
5. Two full game relaunches with the MOD enabled also reach the main menu.

A screenshot can establish the overlay state at one moment; sustained runtime and relaunch stability require actual device testing.

## Not included

- No native sidecar.
- No IL2CPP data reading.
- No dynamic manpower HUD.
- No changes to nation, troop, war, map, or AI state.
- No active encirclement attrition.

This is a managed startup baseline only. The 0.3.18 SAFE MODE package remains a fallback.
