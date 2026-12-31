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
        const string question = "Customer/deal_counteroffer_accepted";
        const string declined = "Customer/deal_counteroffer_reject";
        const string request = "Customer/deal_request";
        Progress Ready()
        {
            var progress = new Progress();
            if (!progress.Synchronize(true)) throw new InvalidOperationException("Host did not receive its offer");
            return progress;
        }
        var sync = new Progress();
        var enabled = new Preferences { Enabled = true };
        Check(sync.Delivered(request, enabled, true, false), "quiet the original request while syncing");
        Check(!sync.Submit(539) && sync.State == Progress.Stage.Synchronizing, "no counter before host delivery");
        Check(!new Progress().Commit(true, true, false, false), "no direct assignment before host delivery");
        Check(sync.Synchronize(true) && !sync.Synchronize(true), "adopt the host copy once");
        Check(sync.Commit(true, true, false, false), "direct assignment after host delivery");
        var changed = new Progress();
        Check(!changed.Synchronize(false) && !changed.Synchronize(true) && !changed.Submit(539),
            "unmatched host delivery cannot be adopted later");
        var stopped = new Progress();
        stopped.Pause();
        Check(!stopped.Synchronize(true) && !stopped.Submit(539), "pause while awaiting host copy");
        var kyle = new Progress();
        var geraldine = new Progress();
        var counter = Quote(385, 40);
        Check(counter == 539 && !kyle.Submit(counter) && !geraldine.Submit(counter), "two pending $385 offers");
        Check(kyle.Synchronize(true) && kyle.Submit(counter) && !geraldine.Submit(counter),
            "Kyle's host copy cannot release Geraldine's counter");
        Check(kyle.Delivered(declined, enabled, true, false) && !kyle.ConfirmRejection(false) &&
            geraldine.Synchronize(true) && geraldine.Submit(counter), "second offer ready while first clears");
        Check(geraldine.Delivered(declined, enabled, false, true) && geraldine.ConfirmRejection(true) &&
            kyle.ConfirmRejection(true), "same-price rejections clear independently in either order");
        Check(!kyle.Synchronize(true) && !geraldine.Synchronize(true) && !kyle.Submit(counter) &&
            !geraldine.Submit(counter), "late copies cannot reopen either counter");
        var a = Ready();
        var b = Ready();
        var alerts = new Preferences();
        bool Deliver(Progress target, string key) => target.Delivered(key, alerts, true, false);
        Check(!Deliver(a, request), "disabled leaves alerts alone");
        alerts.Enabled = true;
        Check(Deliver(a, request) && !Deliver(a, question), "only mute the request initially");
        alerts.CustomerAlerts = true;
        Check(!Deliver(a, request), "customer alert opt-in");
        alerts.CustomerAlerts = false;
        float price = Quote(1230, 40);
        Check(price == 1722 && a.Submit(price) && !a.Submit(2411) && b.Submit(115), "simultaneous counters");
        Check(Deliver(a, question) && Deliver(b, declined) && !Deliver(a, request) &&
            !Deliver(a, "Customer/deal_request_expired"), "only mute matching counter replies");
        Check(!b.ConfirmRejection(false) && b.State == Progress.Stage.Rejected,
            "queued rejection waits for the host to clear the offer");
        Check(!a.ScheduleReady(1230, false, false, true), "original buttons cannot schedule a counter");
        a.Reply("Customer/deal_request");
        Check(!a.ScheduleReady(1722, true, true, false), "wait for the delayed question");
        a.Reply(question);
        Check(!a.ScheduleReady(1722, true, false, false), "wait for schedule and cancel");
        Check(!a.ScheduleReady(1230, true, true, true) && !a.ScheduleReady(1722, false, true, true),
            "wait for exact accepted terms");
        Check(a.ScheduleReady(1722, true, true, false), "rendered question advances without evaluation callback");
        a.Reply(question);
        Check(!a.ScheduleReady(1722, true, true, true), "one matched reply");
        b.Reply(declined);
        b.Reply(question);
        Check(b.State == Progress.Stage.Rejected && !b.ScheduleReady(115, true, true, true), "rejection is terminal");
        Check(b.ConfirmRejection(true) && !b.ConfirmRejection(true), "delivery and render report one rejection");
        Check(!b.Commit(true, true, false, false), "no acceptance after rejection");
        var michael = Ready();
        michael.Submit(price);
        Check(!michael.ConfirmRejection(true), "clearing an offer alone is not a rejection");
        Check(!michael.Delivered(question, alerts, false, true) &&
            !michael.Delivered(declined, alerts, false, false) && michael.State == Progress.Stage.Waiting,
            "cleared question and replacement offer stay visible");
        Check(michael.Delivered(declined, alerts, false, true) && michael.ConfirmRejection(true) &&
            alerts.Allows(Outcome.Rejected), "late rejection mutes customer and alerts without rendering");
        Check(NotificationText.Rejected("Michael", michael.Price, 1230) ==
            "Michael declined $1722.\nOriginal offer $1230.", "Michael's counter and original price");
        michael.Reply(declined);
        Check(!michael.ConfirmRejection(true), "delayed bubble cannot repeat the alert");
        foreach (bool customer in new[] { false, true })
        foreach (bool samson in new[] { false, true })
        {
            var pending = Ready();
            pending.Submit(price);
            var options = new Preferences { Enabled = true, CustomerAlerts = customer, Rejected = samson };
            Check(pending.Delivered(declined, options, true, false) == !customer &&
                pending.ConfirmRejection(true) && options.Allows(Outcome.Rejected) == samson,
                "independent customer and assistant rejection toggles");
        }
        Check(a.Commit(true, true, false, false) && !a.Commit(true, true, false, false), "one assignment");
        Check(!Ready().Commit(false, true, false, false), "disabled");
        Check(!Ready().Commit(true, false, false, false), "replaced");
        Check(!Ready().Commit(true, true, true, false), "manual");
        Check(!Ready().Commit(true, true, false, true), "expired");
        var paused = Ready();
        paused.Submit(125);
        paused.Pause();
        Check(!Deliver(paused, question), "paused counter leaves customer reply visible");
        Check(paused.ScheduleReady(125, true, true, true) && !paused.Commit(true, true, false, false), "pause persists after resume");
        var closedPhone = Ready();
        closedPhone.Submit(1722);
        Check(closedPhone.ScheduleReady(1722, true, true, true) && closedPhone.Commit(true, true, false, false),
            "closed phone can use the delayed prompt if the render callback is missed");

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
