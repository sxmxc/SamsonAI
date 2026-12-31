#nullable enable
using System;

namespace SamsonAI;

internal sealed class Preferences
{
    public bool Enabled { get; set; }
    public string Location { get; set; } = "";
    public int Window { get; set; } = 2;
    public bool Manual { get; set; }
    public int Limit { get; set; }
    public int Markup { get; set; }
    public bool Scheduled { get; set; } = true;
    public bool Rejected { get; set; } = true;
    public bool Attention { get; set; } = true;
    public bool CustomerAlerts { get; set; }
    public bool Personality { get; set; } = true;

    internal void Normalize()
    {
        Location ??= "";
        if (Window < 0 || Window >= 4) Window = 2;
        if (Markup < 0 || Markup > 100) Markup = 0;
        if (Limit < 0 || Limit > 99) Limit = 0;
        // Keep missing IDs visible. Silently clearing one would change the meeting point.
    }

    internal string? Destination(string original, Func<string, bool> valid)
    {
        if (!valid(original)) return null;
        if (Location.Length == 0) return original;
        return valid(Location) ? Location : null;
    }

    internal bool Allows(Outcome result) => result == Outcome.Scheduled ? Scheduled :
        result == Outcome.Rejected ? Rejected : Attention;

    internal bool Full(int active, int reserved) => Limit > 0 && active + reserved >= Limit;

    internal int ChooseWindow(int current, Func<int, bool> valid)
    {
        if (valid(Window)) return Window;
        if (!Manual)
            for (int i = 0; i < 4; i++)
            {
                int next = (current + i) % 4;
                if (valid(next)) return next;
            }
        return -1;
    }

    internal static float Quote(float original, int percent, float min, float max)
    {
        if (!(original > 0) || float.IsInfinity(original) || percent < 0 || percent > 100 ||
            !(min >= 0 && min <= max && max <= int.MaxValue) || original < min || original > max)
            return 0;
        if (percent == 0) return original;
        float proposed = (float)(original * (100d + percent) / 100d);
        float rounded = (float)Math.Round(Math.Min(proposed, max), MidpointRounding.ToEven);
        return rounded > original && rounded <= max ? rounded : original;
    }
}

// One instance per generated request. A committed counter is never submitted again.
internal sealed class Progress
{
    internal enum Stage { Synchronizing, Ready, Waiting, Accepted, Rejected, Closed }
    internal Stage State { get; private set; }
    internal float Price { get; private set; }
    internal bool Paused { get; private set; }
    private bool askedWhen;
    private const string AcceptedKey = "Customer/deal_counteroffer_accepted";
    private const string RejectedKey = "Customer/deal_counteroffer_reject";

    // The host receives its own serialized offer. Acting on the original can
    // let the incoming copy restore an offer the server has already resolved.
    internal bool Synchronize(bool sameRequest)
    {
        if (State != Stage.Synchronizing) return false;
        State = sameRequest && !Paused ? Stage.Ready : Stage.Closed;
        return State == Stage.Ready;
    }

    // Delivery precedes rendering. A rejection can arrive on either side of
    // the host clearing the offer. A replacement never belongs to this counter.
    internal bool Delivered(string key, Preferences prefs, bool sameOffer, bool cleared)
    {
        bool mute = !Paused && prefs.Enabled && !prefs.CustomerAlerts;
        if (State == Stage.Synchronizing || State == Stage.Ready)
            return sameOffer && key == "Customer/deal_request" && mute;
        if (State != Stage.Waiting || askedWhen) return false;
        if (key == AcceptedKey) return sameOffer && mute;
        if (key != RejectedKey || !(sameOffer || cleared)) return false;
        State = Stage.Rejected;
        return mute;
    }

    internal bool ConfirmRejection(bool cleared)
    {
        if (State != Stage.Rejected || !cleared) return false;
        State = Stage.Closed;
        return true;
    }

    internal static bool Claim<T>(System.Collections.Generic.Dictionary<string, T> generated,
        string id, T offer, Func<T, T, bool> same)
    {
        if (!generated.TryGetValue(id, out var expected) || !same(expected, offer)) return false;
        return generated.Remove(id);
    }

    internal bool Submit(float price)
    {
        if (State != Stage.Ready || Paused || price <= 0) return false;
        Price = price;
        State = Stage.Waiting;
        return true;
    }

    // The customer asks for a time after accepting the price. Game dialogue
    // keys are stable across languages. A price decision alone isn't a prompt.
    internal void Reply(string key)
    {
        if (State != Stage.Waiting || askedWhen) return;
        if (key == AcceptedKey) askedWhen = true;
        if (key == RejectedKey) State = Stage.Rejected;
    }

    internal bool ScheduleReady(float payment, bool counterAccepted, bool scheduleAndCancel, bool delayedChoicesShown)
    {
        if (State != Stage.Waiting || payment != Price || !counterAccepted || !scheduleAndCancel ||
            !(askedWhen || delayedChoicesShown)) return false;
        State = Stage.Accepted;
        return true;
    }

    internal void Pause() => Paused = true;

    internal bool Commit(bool enabled, bool sameOffer, bool manual, bool expired)
    {
        bool ready = enabled && sameOffer && !manual && !expired && !Paused &&
            (State == Stage.Ready || State == Stage.Accepted);
        State = Stage.Closed;
        return ready;
    }
}

internal enum Outcome { Scheduled, Rejected, Attention }

internal sealed class NotificationText
{
    private int count;
    private int phrase;
    private static readonly string[] Aside = { "You're up, boss.", "Paperwork handled.", "Try to show up." };

    internal string Scheduled(string name, float price, string destination, string window, bool personality)
    {
        string line = $"{name} · ${price:0.##}";
        if (personality && ++count % 3 == 0 && line.Length < 18)
            line += "  " + Aside[phrase++ % Aside.Length];
        return $"{line}\n{destination} · {window}";
    }

    internal static string Rejected(string name, float price, float original) =>
        $"{name} declined ${price:0.##}.\nOriginal offer ${original:0.##}.";
}
