using S1API.Map;

namespace SamsonAI;

internal static class Locations
{
    internal sealed class Option
    {
        internal readonly string Id;
        internal string Label;
        internal Option(string id, string label) { Id = id; Label = label; }
    }

    internal static ScheduleOne.Economy.DeliveryLocation? Resolve(string id)
    {
        if (!Guid.TryParse(id, out var guid) || guid == Guid.Empty) return null;
        var wrapper = DeliveryLocation.GetByGuid(id);
        if (wrapper is null) return null;
        var point = wrapper.ToS1();
        if (point == null || !point.isActiveAndEnabled || point.CustomerStandPoint == null ||
            point.TeleportPoint == null || GUIDManager.GetObject<ScheduleOne.Economy.DeliveryLocation>(point.GUID) != point)
            return null;
        return point;
    }

    internal static List<Option> Discover()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<Option>();
        foreach (var wrapper in DeliveryLocation.GetAll())
        {
            try
            {
                string id = wrapper.GUID;
                var native = Resolve(id);
                if (native == null || !seen.Add(id)) continue;
                string label = wrapper.Name;
                if (!string.IsNullOrWhiteSpace(label)) result.Add(new Option(id, label));
            }
            catch (Exception error) { Core.Warn("Skipping unusable meeting point", error); }
        }
        result.Sort((a, b) =>
        {
            int order = StringComparer.CurrentCultureIgnoreCase.Compare(a.Label, b.Label);
            return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        });
        for (int i = 0; i < result.Count;)
        {
            int end = i + 1;
            while (end < result.Count && StringComparer.CurrentCultureIgnoreCase.Equals(result[i].Label, result[end].Label)) end++;
            if (end > i + 1)
                for (int j = i; j < end; j++) result[j].Label += $" ({j - i + 1})";
            i = end;
        }
        return result;
    }
}
