namespace AOC.ModernWarfare
{
    /// <summary>Read-only runtime contract; no game mutation or gameplay method calls are exposed.</summary>
    public interface IReadOnlyGameApiAdapter
    {
        RuntimeObjectSnapshot ReadNation(Il2CppObjectHandle nation);
        RuntimeObjectSnapshot ReadWar(Il2CppObjectHandle war);
        RuntimeObjectSnapshot ReadMap(Il2CppObjectHandle map);
    }
}