using MelonLoader;
using S1API.Lifecycle;
using SamsonAI.Utils;

[assembly: MelonInfo(typeof(SamsonAI.Core), Constants.ModName, Constants.ModVersion, Constants.ModAuthor)]
[assembly: MelonGame(Constants.Game.Studio, Constants.Game.Name)]

namespace SamsonAI;

public sealed class Core : MelonMod
{
    private static MelonPreferences_Entry<bool>? debug;
    private static MelonLogger.Instance? logger;
    private bool logging;
    private static readonly HashSet<string> warnings = new();
    internal static bool Installed { get; private set; }
    internal static bool Loaded { get; private set; }

    public override void OnInitializeMelon()
    {
        logger = LoggerInstance;
        debug = MelonPreferences.CreateCategory(Constants.ModName).CreateEntry("DebugLogs", false, "Enable Debug Logs");
        GameLifecycle.OnPreSceneChange += Reset;
        GameLifecycle.OnPreLoad += Prepare;
        GameLifecycle.OnLoadComplete += Ready;
        Guard("Deal integration disabled", () =>
        {
            Patches.Install(HarmonyInstance);
            Installed = true;
        });
        LoggerInstance.Msg(Constants.ModDescription);
        CheckLogging();
    }

    private void CheckLogging()
    {
        bool enabled = debug?.Value == true;
        if (logging == enabled) return;
        logging = enabled;
        LoggerInstance.Msg(logging ? $"Debug logging enabled. Deal hooks installed = {Installed}" : "Debug logging disabled.");
    }

    public override void OnUpdate()
    {
        CheckLogging();
        try { SamsonApp.UpdateVisible(); }
        catch (Exception error)
        {
            Warn("Phone rendering disabled for this scene", error);
            Guard("Phone cleanup", SamsonApp.Reset);
            Deals.Pause();
        }
    }

    public override void OnDeinitializeMelon()
    {
        logger = null;
        Installed = false;
        GameLifecycle.OnPreSceneChange -= Reset;
        GameLifecycle.OnPreLoad -= Prepare;
        GameLifecycle.OnLoadComplete -= Ready;
        Reset();
    }

    private static void Reset()
    {
        Prepare();
        SamsonSave.Reset();
        warnings.Clear();
        Guard("Phone cleanup", SamsonApp.Reset);
    }

    private static void Prepare()
    {
        Loaded = false;
        Deals.Reset();
        Alerts.Reset();
    }

    private static void Ready()
    {
        Loaded = true;
        Guard("Checking saved location", () =>
        {
            var id = SamsonSave.Current.Location;
            if (id.Length > 0 && Locations.Resolve(id) == null)
                Warn("Saved meeting point unavailable. Select a new point in SamsonAI.");
            Trace($"Save ready. Host = {Deals.Host}, enabled = {SamsonSave.Current.Enabled}");
        });
    }

    internal static void Trace(string message)
    {
        if (debug?.Value == true) logger?.Msg(message);
    }

    internal static void Warn(string message, Exception? error = null)
    {
        if (warnings.Add(message)) MelonLogger.Warning(message + (error == null ? "" : $" — {error}"));
    }

    internal static void Guard(string action, Action work)
    {
        try { work(); }
        catch (Exception error) { Warn(action, error); }
    }
}
