public static class AssistantTests
{
    public static void Run()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            count++;
        }

        float Quote(float value, int percent) => Preferences.Quote(value, percent, 0, 1000000);
        Check(Quote(100, 0) == 100, "no negotiation");
        Check(Quote(100, 15) == 115 && Quote(240, 15) == 276 && Quote(400, 25) == 500, "total markup");
        Check(Quote(10, 25) == 12 && Quote(30, 25) == 38, "nearest even dollar");
        Check(Quote(5, 5) == 5, "no identical counter");
        Check(Quote(900000, 100) == 1000000 && Quote(1000000, 100) == 1000000, "cap");
        Check(Preferences.Quote(10, 50, 1, 11) == 11 && Preferences.Quote(1, 50, 2, 10) == 0, "live bounds");
        foreach (var value in new[] { -1f, 0, float.NaN, float.PositiveInfinity, 1000001 })
            Check(Quote(value, 10) == 0, "invalid price");
        Check(Quote(100, -5) == 0 && Quote(100, 101) == 0, "markup boundaries");

        var p = new Preferences();
        Check(!p.Enabled && !p.Manual && p.Window == 2 && p.Markup == 0 && p.Limit == 0, "defaults");
        Check(p.ChooseWindow(0, _ => true) == 2, "prefer Night");
        Check(p.ChooseWindow(2, i => i != 2) == 3, "next Late Night");
        Check(p.ChooseWindow(3, i => i == 0) == 0, "wrap to Morning");
        Check(p.ChooseWindow(1, i => i == 1) == 1, "current first");
        Check(p.ChooseWindow(1, _ => false) == -1, "none valid");
        p.Manual = true;
        Check(p.ChooseWindow(2, i => i != 2) == -1, "manual fallback");
        Check(p.Destination("original", _ => true) == "original", "customer choice");
        p.Location = "removed";
        Check(p.Destination("original", id => id == "original") == null, "removed location");
        Check(p.Destination("original", _ => true) == "removed", "specific location");
        Check(!p.Full(10, 2), "unlimited");
        p.Limit = 2;
        Check(!p.Full(1, 0) && p.Full(1, 1) && p.Full(2, 0), "reservations");
        p.Window = 9; p.Markup = -5; p.Limit = 100;
        p.Normalize();
        Check(p.Location == "removed" && p.Window == 2 && p.Markup == 0 && p.Limit == 0, "normalize");

        var requests = new System.Collections.Generic.Dictionary<string, object>();
        var first = new object();
        var second = new object();
        bool Claim(string key, object offer) => Progress.Claim(requests, key, offer, ReferenceEquals);
        Check(!Claim("a", first), "preexisting inbox");
        requests["a"] = first;
        requests["b"] = second;
        Check(Claim("a", first) && !Claim("a", first) && Claim("b", second), "one claim per customer");
        requests["a"] = second;
        Check(!Claim("a", first) && Claim("a", second), "replacement");
        var a = new Progress();
        var b = new Progress();
        Check(a.Submit(115) && !a.Submit(132) && b.Submit(115), "simultaneous counters");
        Check(!a.Answer(125, true) && a.Answer(115, true) && !a.Answer(115, true), "one matched reply");
        Check(b.Answer(115, false) && !b.Answer(115, false), "one rejection notification");
        Check(!b.Commit(true, true, false, false), "no acceptance after rejection");
        Check(a.Commit(true, true, false, false) && !a.Commit(true, true, false, false), "one assignment");
        Check(!new Progress().Commit(false, true, false, false), "disabled");
        Check(!new Progress().Commit(true, false, false, false), "replaced");
        Check(!new Progress().Commit(true, true, true, false), "manual");
        Check(!new Progress().Commit(true, true, false, true), "expired");
        var paused = new Progress();
        paused.Submit(125);
        paused.Pause();
        Check(paused.Answer(125, true) && !paused.Commit(true, true, false, false), "pause persists after resume");

        p.Attention = false;
        Check(p.Allows(Outcome.Scheduled) && p.Allows(Outcome.Rejected) && !p.Allows(Outcome.Attention), "categories");
        var text = new NotificationText();
        Check(text.Scheduled("Eve", 276, "Court", "Night", false) == "Eve · $276\nCourt · Night", "actual terms");
        Check(NotificationText.Rejected("Eve", 276, 240) == "Eve declined $276.\nOriginal offer $240.", "rejection terms");
        string Next() => text.Scheduled("Eve", 100, "Park", "Morning", true);
        string regular = Next();
        Check(regular == Next() && regular != Next(), "restrained personality");
        Console.WriteLine($"{count} assistant checks passed.");
    }

    public static Type SaveType => typeof(Preferences);
    public static void Restore(object saved)
    {
        var p = (Preferences)saved;
        p.Normalize();
        if (!p.Enabled || p.Location != "point" || p.Window != 3 || p.Markup != 15 || p.Personality ||
            !p.Scheduled || new Preferences().Enabled) throw new Exception("Save isolation or missing defaults");
    }
}
