using S1API.Internal.Abstraction;
using S1API.Saveables;

namespace SamsonAI;

internal sealed class SamsonSave : Saveable
{
    private static SamsonSave? instance;
    private static Preferences defaults = new();

    [SaveableField("assistant")]
    private Preferences data = defaults;

    public SamsonSave() => instance = this;
    internal static Preferences Current => instance?.data ?? defaults;

    internal static void Reset()
    {
        defaults = new();
        if (instance is { } current) current.data = defaults;
    }

    protected override void OnLoaded()
    {
        data ??= new();
        data.Normalize();
        Core.Trace("Loaded assistant preferences.");
    }
}
