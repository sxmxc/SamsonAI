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
        if (!p.Allows(outcome))
        {
            Core.Trace($"Notification disabled for {outcome}");
            return;
        }
        Core.Guard("Sending notification", () =>
        {
            var manager = Singleton<NotificationsManager>.Instance;
            manager.SendNotification("SamsonAI", body, Artwork.Icon, 6f, true);
            Core.Trace($"Sent {outcome} notification, HUD active = {manager.isActiveAndEnabled}");
        });
    }
}
