# AOC Modern Warfare 0.3.16 — Unity AndroidJava reflection fix

## 0.3.15 device screenshot analysis

The screenshot's overlay title says `0.3.14`, but this title was hard-coded in `HostProbeBehaviour.OnGUI`; it was not sourced from `HostProbePlugin.PluginVersion`. Therefore the title alone cannot establish which binary was installed. The screenshot shows:
- Plugin component ACTIVE.
- Unity Update OK.
- Runtime initialization failed with `MissingMethodException`.
- Missing method: `UnityEngine.AndroidJavaObject.Call<UnityEngine.AndroidJavaObject>`.

This is a later initialization stage than the original shared-storage .so load error. The previous 0.3.15 helper used a narrow reflection filter that accepted only a one-generic-argument method with either a single string parameter or exactly `(string, object[])`. Unity 6 exposes additional generic AndroidJavaObject Call overload shapes, including `Call<ReturnType, T>(string, T[])`. The helper could therefore reject a valid overload and throw its own MissingMethodException.

## 0.3.16 fix

- Fix the diagnostic overlay title to `0.3.16`; plugin metadata and native ABI build identity also move to 0.3.16.
- Resolve Unity AndroidJava methods by inspecting all public/non-public instance overloads.
- Support one-generic-argument and two-generic-argument Unity 6 overloads.
- Close the generic method before constructing its argument array, so array element type comes from the closed signature.
- Include candidate method signatures and rejection reasons in MissingMethodException diagnostics when no compatible overload exists.
- Keep private code-cache staging, SHA-256 verification, shared-storage rejection, and read-only native runtime behavior.

## CI / device gates

0.3.16 is a new candidate and requires its own CI build/package verification. After CI succeeds, import the new package and capture the diagnostic overlay. The required next marker remains `READONLY_RUNTIME_READY`.

CI compile/package success is not a device runtime pass. No Nation/War/Map writes, gameplay calls, AI orders, or HUD writes are enabled. A ready runtime still does not prove a successful live Nation/War snapshot.
