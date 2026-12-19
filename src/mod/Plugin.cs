using BepInEx;

namespace MenuFramework
{
    /// <summary>
    /// BepInEx entry point. Other mods depend on this GUID:
    /// [BepInDependency(MenuFramework.Mod.Guid)] or [BepInDependency("zacharyacoon.menuframework")].
    /// Marked vanilla-compatible (AssemblyMetadata in MenuFramework.csproj).
    /// </summary>
    [BepInPlugin(Mod.Guid, Mod.Name, ModVersion.Numeric)] // BepInEx needs plain X.Y.Z
    public class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            var log = Logger;
            Mod.Log = new ModLogger((level, message) =>
            {
                switch (level)
                {
                    case "Error": log.LogError(message); break;
                    case "Warning": log.LogWarning(message); break;
                    default: log.LogInfo(message); break;
                }
            });

            Mod.Init();
        }
    }
}
