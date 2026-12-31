using S1API.PhoneApp;
using ScheduleOne.DevUtilities;
using ScheduleOne.Economy;
using ScheduleOne.GameTime;
using ScheduleOne.UI.Phone;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SamsonAI.PhoneView;

namespace SamsonAI;

public sealed class SamsonApp : PhoneApp
{
    protected override string AppName => "SamsonAI";
    protected override string AppTitle => AppName;
    protected override string IconLabel => AppName;
    protected override string IconFileName => "icon.png";
    protected override Sprite IconSprite => Artwork.Icon;
    protected override EOrientation Orientation => EOrientation.Vertical;

    private enum Page { Home, Locations, Time, Alerts }
    private static SamsonApp? active;
    internal static bool Available => active is not null;
    private Transform container = null!;
    private PhoneView view = null!;
    private Page page;
    private bool visible;
    private Image orb = null!, veil = null!;
    private TextMeshProUGUI status = null!, greeting = null!, amount = null!, example = null!, limit = null!;
    private List<Locations.Option> points = new();
    private const int Rows = 9;
    private int first;
    private static Preferences Prefs => SamsonSave.Current;
    private static TimeManager Clock => NetworkSingleton<TimeManager>.Instance;
    private static bool CanRun => Core.Installed && Deals.Host && !GameManager.IS_TUTORIAL;

    protected override void OnCreatedUI(GameObject parent)
    {
        container = parent.transform;
        active = this;
        Core.Trace($"SamsonAI panel {parent.GetComponent<RectTransform>().rect.size}");
        // PhoneApp builds during HomeScreen startup, before the save and Messages are ready.
    }

    protected override void OnDestroyed()
    {
        if (ReferenceEquals(active, this)) Reset();
        base.OnDestroyed();
    }

    internal static void Reset()
    {
        var app = active;
        active = null;
        app?.view?.Clear();
        Artwork.Clear();
    }

    protected override void OnPhoneClosed() => visible = false;

    public override void Exit(ExitAction exit)
    {
        if (!exit.Used && visible && IsOpen() && page != Page.Home)
        {
            exit.Used = true;
            Core.Guard("Back navigation", Home);
        }
        else base.Exit(exit);
    }

    internal static void UpdateVisible()
    {
        var app = active;
        if (app is null || !Core.Loaded) return;
        if (!app.IsOpen() || !PlayerSingleton<Phone>.Instance.IsOpen)
        {
            app.visible = false;
            return;
        }
        if (!app.visible)
        {
            app.visible = true;
            app.Home();
        }
        if (app.page == Page.Home) app.Animate();
    }

    private void StartPage(Page next, string title)
    {
        view?.Clear();
        view = new PhoneView(container);
        page = next;
        if (next == Page.Home)
        {
            view.Label("SamsonAI", 38, 35, 215, 52, 37, Color.white, TextAlignmentOptions.Left, true);
            view.Label("PERSONAL ASSISTANT", 260, 40, 358, 44, 22, Soft, TextAlignmentOptions.Right);
        }
        else
        {
            view.Action("‹  Back", 36, 42, 148, 74, Panel, Home);
            view.Label(title, 199, 42, 421, 74, 35, Color.white, TextAlignmentOptions.Right, true);
        }
    }

    private void Home()
    {
        StartPage(Page.Home, AppName);
        orb = view.Paint("Core", 195, 73, 265, 265, Color.white);
        orb.sprite = Artwork.Orb;
        orb.preserveAspect = true;
        veil = view.Paint("Wave", 195, 73, 265, 265, Color.white);
        veil.sprite = Artwork.Veil;
        veil.preserveAspect = true;
        greeting = view.Label("", 28, 305, 599, 53, 37, Color.white, bold: true);
        status = view.Label("", 20, 357, 615, 45, 26, Aqua);
        bool running = CanRun && Prefs.Enabled;
        view.Action(!CanRun ? "Unavailable" : running ? "Pause assistant" : "Enable assistant",
            36, 419, 583, 82, running || !CanRun ? Panel : Accent, () =>
            {
                if (!CanRun) return;
                Prefs.Enabled = !Prefs.Enabled;
                if (!Prefs.Enabled) Deals.Pause();
                Home();
            });
        view.Section("SCHEDULING", 524);
        string point = Prefs.Location.Length == 0 ? "Customer's Choice" :
            Locations.Discover().Find(p => p.Id == Prefs.Location)?.Label ?? "Unavailable";
        view.Row("Meeting location", point, 573, PickLocation);
        view.Row("Preferred time", Clock.GetDealWindowName((EDealWindow)Prefs.Window), 657, PickWindow);
        view.Row("If unavailable", Prefs.Manual ? "Manual review" : "Next available", 741, () =>
        {
            Prefs.Manual = !Prefs.Manual;
            Home();
        });
        view.Section("NEGOTIATION", 841);
        view.Label("Preferred markup", 39, 899, 266, 72, 29, Color.white, TextAlignmentOptions.Left);
        view.Action("−", 317, 895, 84, 80, Panel, () => Adjust(-5), 42);
        amount = view.Label("", 401, 895, 134, 80, 35, Aqua, bold: true);
        view.Action("+", 535, 895, 84, 80, Panel, () => Adjust(5), 42);
        example = view.Label("", 30, 983, 595, 57, 25, Soft);
        Adjust(0);
        view.Row("Notifications", Prefs.Personality ? "Personality" : "Professional", 1067, Notifications);
        Animate();
    }

    private void Adjust(int delta)
    {
        Prefs.Markup = Math.Clamp(Prefs.Markup + delta, 0, 100);
        amount.text = $"{Prefs.Markup}%";
        example.text = Prefs.Markup == 0 ? "I'll accept the original offer." :
            $"A $100 offer becomes a ${100 + Prefs.Markup} counteroffer.";
    }

    private void Animate()
    {
        float now = Time.unscaledTime;
        bool enabled = CanRun && Prefs.Enabled;
        bool busy = enabled && Deals.Processing;
        bool pulse = enabled && now < Alerts.Until;
        var color = !enabled ? Soft : !pulse ? Aqua : Alerts.Last == Outcome.Attention ?
            new Color(1, .73f, .25f) : Alerts.Last == Outcome.Scheduled ?
            new Color(.38f, 1, .7f) : new Color(1, .49f, .49f);
        int time = Clock.CurrentTime;
        string hello = time < 600 || time >= 1800 ? "Good evening, boss." :
            time < 1200 ? "Good morning, boss." : "Good afternoon, boss.";
        string line = !Core.Installed ? "Integration unavailable. Check the log." :
            !Deals.Host ? "Host only · Schedule manually on this client." :
            GameManager.IS_TUTORIAL ? "Unavailable during the tutorial." :
            !enabled ? "Paused · Ready when you are." :
            pulse ? Alerts.Last == Outcome.Scheduled ? "Scheduled · The rest is on you." :
            Alerts.Last == Outcome.Rejected ? "Counteroffer declined." : "Needs attention · Check Messages." :
            busy ? "Processing a customer request..." : "Active · I'm handling new orders.";
        if (greeting.text != hello) greeting.text = hello;
        if (status.text != line) status.text = line;
        status.color = color;
        float beat = Mathf.Sin(now * (busy ? 4f : 1.55f));
        orb.color = enabled ? Color.white : new Color(.6f, .65f, .78f, .78f);
        orb.rectTransform.localScale = Vector3.one * (1 + beat * (enabled ? .035f : .012f));
        veil.rectTransform.Rotate(0, 0, Time.unscaledDeltaTime * (busy ? 65 : enabled ? 19 : 5));
        veil.rectTransform.localScale = Vector3.one * (pulse ? 1.2f + .09f * beat : 1.07f - .05f * beat);
        veil.color = pulse || busy ? color : new Color(1, 1, 1, enabled ? .84f : .37f);
    }

    private void PickLocation()
    {
        points = Locations.Discover();
        first = Math.Max(0, points.FindIndex(p => p.Id == Prefs.Location)) / Rows * Rows;
        ShowLocations();
    }

    private void Move(int pages)
    {
        int next = Math.Clamp(first + pages * Rows, 0, Math.Max(0, points.Count - 1) / Rows * Rows);
        if (next == first) return;
        first = next;
        ShowLocations();
    }

    private void Choose(string id)
    {
        Prefs.Location = id;
        Home();
    }

    private void ShowLocations()
    {
        StartPage(Page.Locations, "Meeting location");
        view.Action(Prefs.Location == "" ? "Selected · Customer's Choice" : "Customer's Choice", 36, 151, 583, 83, Prefs.Location == "" ? Accent : Panel, () => Choose(""));
        for (int i = first; i < Math.Min(first + Rows, points.Count); i++)
        {
            var point = points[i];
            bool selected = point.Id == Prefs.Location;
            view.Action((selected ? "Selected · " : "") + point.Label, 36, 255 + 87 * (i - first),
                583, 82, selected ? Accent : Panel, () => Choose(point.Id), 27);
        }
        view.Action("Previous", 36, 1060, 186, 83, Panel, () => Move(-1));
        view.Label($"{first / Rows + 1} / {Math.Max(1, (points.Count + Rows - 1) / Rows)}",
            226, 1060, 203, 83, 27, Soft);
        view.Action("Next", 433, 1060, 186, 83, Panel, () => Move(1));
        if (points.Count > Rows) view.Scroll(Move);
    }

    private void PickWindow()
    {
        StartPage(Page.Time, "Preferred time");
        view.Label("Choose a preference for future requests.\nAvailability is checked for each deal.",
            36, 154, 583, 115, 27, Soft);
        for (int i = 0; i < 4; i++)
        {
            int choice = i;
            var window = (EDealWindow)i;
            var hours = DealWindowInfo.GetWindowInfo(window);
            string title = Clock.GetDealWindowName(window);
            string span = $"{TimeManager.Get12HourTime(hours.StartTime)} – {TimeManager.Get12HourTime(hours.EndTime)}";
            view.Action((Prefs.Window == i ? "Selected · " : "") + $"{title}   ·   {span}", 36, 294 + 113 * i, 583, 101, Prefs.Window == i ? Accent : Panel,
                () => { Prefs.Window = choice; Home(); }, 28);
        }
        view.Section("CAPACITY", 787);
        view.Label("Maximum deals per window", 36, 842, 583, 56, 31, Color.white);
        view.Action("−", 63, 925, 105, 88, Panel, () => SetLimit(-1), 40);
        limit = view.Label("", 168, 925, 319, 88, 34, Aqua);
        view.Action("+", 487, 925, 105, 88, Panel, () => SetLimit(1), 40);
        SetLimit(0);
        view.Label("Full windows leave the request in Messages.", 36, 1041, 583, 95, 26, Soft);
    }

    private void SetLimit(int delta)
    {
        Prefs.Limit = Math.Clamp(Prefs.Limit + delta, 0, 99);
        limit.text = Prefs.Limit == 0 ? "Unlimited" : Prefs.Limit.ToString();
    }

    private void Notifications()
    {
        StartPage(Page.Alerts, "Notifications");
        view.Section("ALERTS", 186);
        void Toggle(string label, int y, bool state, Action change) =>
            view.Row(label, state ? "On" : "Off", y, () => { change(); Notifications(); });
        Toggle("Scheduled deals", 257, Prefs.Scheduled, () => Prefs.Scheduled = !Prefs.Scheduled);
        Toggle("Rejected counters", 347, Prefs.Rejected, () => Prefs.Rejected = !Prefs.Rejected);
        Toggle("Needs attention", 437, Prefs.Attention, () => Prefs.Attention = !Prefs.Attention);
        Toggle("Customer alerts", 527, Prefs.CustomerAlerts, () => Prefs.CustomerAlerts = !Prefs.CustomerAlerts);
        view.Section("TONE", 664);
        view.Row("Style", Prefs.Personality ? "Personality" : "Professional", 726,
            () => { Prefs.Personality = !Prefs.Personality; Notifications(); });
        view.Label(Prefs.Personality ? "A little commentary between deals.\nI'll keep it professional. Mostly." :
            "Just the customer, terms and outcome.", 39, 834, 577, 136, 29, Soft);
        view.Label(Prefs.CustomerAlerts ? "Customer texts and alerts arrive normally." :
            "I'll mute customer alerts for orders I handle.\nThe texts stay in Messages.",
            36, 1011, 583, 130, 26, Soft);
    }
}
