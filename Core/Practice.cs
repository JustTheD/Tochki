namespace Dots;

// Вариант урока имеет тот же Id, но отдельный результат. Звёзды даёт только школа.
public record Puzzle(string Key, Lesson? Lesson, Moment? Moment, bool Done)
{
    public bool IsVariant => Key.EndsWith("/solo", StringComparison.Ordinal);

    public static Puzzle FromMoment(Moment t, Player player) =>
        new(t.SolvedKey, null, t, player.Events.Contains(t.SolvedKey) || player.Events.Contains("fixed/" + t.Key));

    public static IEnumerable<Puzzle> Available(Family family, Player player, IEnumerable<Lesson> unlocked)
    {
        foreach (var t in family.Tasks.Where(t => t.PlayerId == player.Id).DistinctBy(t => t.Key))
            yield return FromMoment(t, player);
        foreach (var l in unlocked)
        {
            string key = "practice/" + l.Id;
            yield return new(key, l, null, player.Events.Contains(key));
            if (l.Solo != null)
                yield return new(key + "/solo", l.Solo, null, player.Events.Contains(key + "/solo"));
        }
    }

    public void Complete(Family family, string playerId)
    {
        if (Moment is { } t)
        {
            if (t.PlayerId == playerId) family.Solved(t);
            return;
        }
        var p = family.Who(playerId);
        p.Events.Add(Key);
        // Один приём на урок во всех режимах, включая отражённую позицию.
        p.RecordSkill(Lesson!);
    }
}
