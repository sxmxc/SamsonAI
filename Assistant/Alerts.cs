using ScheduleOne.DevUtilities;
using ScheduleOne.UI;

namespace SamsonAI;

internal static class Alerts
{
    internal static NotificationText Text { get; private set; } = new();
    internal static Outcome Last { get; private set; }
    internal static float Until { get; private set; }

    internal static void Reset()
    {
        Text = new();
        Until = 0;
    }

    internal static void Show(Outcome outcome, string body)
    {
        Last = outcome;
        Until = UnityEngine.Time.unscaledTime + 3f;
        var p = SamsonSave.Current;
        if (!p.Allows(outcome)) return;
        Core.Guard("Sending notification", () =>
            Singleton<NotificationsManager>.Instance.SendNotification("SamsonAI", body, Artwork.Icon, 6f, true));
    }
}
