using System.Text.Json;
namespace Dots;

public record Course(int Version, Lesson[] Lessons)
{
    public static Lesson[] Load(string path)
    {
        var c = JsonSerializer.Deserialize<Course>(File.ReadAllText(path), JsonSerializerOptions.Web)!;
        return c.Version == 1 ? c.Lessons : throw new InvalidDataException("Версия курса неизвестна");
    }
}
public record Step(int[] At, string Voice);
public record Lesson(string Id, string Name, int Chapter, string Kind, int Count, int[] Cells, int[][] Red, int[][] Blue, int Turn, int[] Sample, int[]? Target, string Ask, string Show, string Hint, string Error, string[] Steps, Lesson? Solo = null, Step[]? Sequence = null, int[]? Reply = null, string? Intro = null)
{
    public Board BeforeDemo()
    {
        var b = Start();
        foreach (var step in Sequence ?? []) b.Stones.Remove(Point(step.At));
        return b;
    }
    public static P Point(int[] p) => new(p[0], p[1]);
    public int Pairs => (Sequence?.Length ?? 0) / 2;
    public P NextStep(Board board) => Sequence!.Where((_, i) => i % 2 == 0)
        .Select(s => Point(s.At)).First(board.Legal);

    // Сохраняем рисунок урока и ответы красных. Другой порядок допустим,
    // если до самого конца остаётся рабочее продолжение.
    public Attempt TryStep(Board board, int pair, P move, CancellationToken ct = default)
    {
        var after = board.Copy();
        if (!after.Play(move) || after.Zones.Count != 0 ||
            !Sequence!.Where((_, i) => i % 2 == 0).Any(s => Point(s.At) == move))
            return new(false, after);
        var reply = Point(Sequence![pair * 2 + 1].At);
        if (Kind == "save" ? Tactics.Win(after, 1, ct) != null : Tactics.Win(after, 2, ct) == null)
            return new(false, after);
        var next = after.Copy();
        if (!next.Play(reply) || next.Zones.Count != 0) return new(false, after);
        if (pair + 1 < Pairs)
        {
            if ((Tactics.Win(next, Kind == "save" ? 1 : 2, ct) != null) != (Kind == "save"))
                return new(false, after);
            if (!TryStep(next, pair + 1, NextStep(next), ct).Success) return new(false, after);
        }
        return new(true, after, reply);
    }
    public Board Start()
    {
        Board b = new(Cells[0], Cells[1]) { Turn = Turn };
        foreach (var p in Red) b.Stones.Add(Point(p), 1);
        foreach (var p in Blue) b.Stones.Add(Point(p), 2);
        return b;
    }
}
public record Attempt(bool Success, Board After, P? Reply = null, P? Next = null);
public static class Tactics
{
    // Замыкающий ход всегда граничит хотя бы с двумя вершинами своего цвета.
    public static IEnumerable<P> Candidates(Board a, int side, CancellationToken ct = default)
    {
        HashSet<P> once = [], twice = [];
        foreach (var (p, c) in a.Stones)
        {
            ct.ThrowIfCancellationRequested();
            if (c != side || a.Off.ContainsKey(p)) continue;
            foreach (var d in Board.Dir)
            {
                var q = p + d;
                if (a.Legal(q) && !once.Add(q) && twice.Add(q)) yield return q;
            }
        }
    }
    public static int Gain(Board b, P p, int side)
    {
        var copy = b.Copy(side);
        return copy.Play(p) ? copy.Score(side) - b.Score(side) : 0;
    }
    public static P? Win(Board b, int c, CancellationToken ct = default)
    {
        foreach (var p in Candidates(b, c, ct))
        {
            ct.ThrowIfCancellationRequested();
            if (Gain(b, p, c) > 0) return p;
        }
        return null;
    }
    public static Attempt Try(Board a, P p, string kind, int n = 1, CancellationToken ct = default)
    {
        var c = a.Turn;
        var b = a.Copy();
        if (!b.Play(p)) return new(false, b);
        int delta = b.Score(c) - a.Score(c);
        if (kind == "move") return new(true, b);
        if (kind == "take") return new(delta >= n, b);
        var threat = Win(b, 3 - c, ct);
        if (kind == "save") return new(threat == null && b.Score(3 - c) == a.Score(3 - c), b, threat);
        if (kind != "fork") throw new ArgumentException(kind);
        P? answer = null, next = null;
        foreach (var q in b.LegalMoves().OrderByDescending(q => Gain(b, q, c) > 0))
        {
            ct.ThrowIfCancellationRequested();
            var d = b.Copy(); d.Play(q);
            var win = Win(d, c, ct);
            if (win == null) return new(false, b, q);
            if (answer == null) { answer = q; next = win; }
        }
        return new(answer != null, b, answer, next);
    }
    public static P? Bot(Board b, int level, int seed, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Random rand = new(seed);
        var c = b.Turn;
        var options = b.Stones.Keys.SelectMany(p => Board.Dir.Select(d => p + d)).Where(b.Legal).Distinct().ToList();
        if (options.Count == 0) options = b.LegalMoves().ToList();
        if (options.Count == 0) return null;
        if (level > 0)
        {
            var wins = Candidates(b, c, ct).Take(256).Select(p => { ct.ThrowIfCancellationRequested(); return (p, g: Gain(b, p, c)); }).OrderByDescending(t => t.g).FirstOrDefault();
            if (wins.g > 0) return wins.p;
            if (Win(b, 3 - c, ct) is P block) return block;
        }
        var best = options[rand.Next(options.Count)];
        double score = -1000;
        foreach (var p in options.OrderBy(_ => rand.Next()).Take(level == 2 ? 72 : 24))
        {
            ct.ThrowIfCancellationRequested();
            double s = rand.NextDouble() * (level == 0 ? 6 : 1);
            foreach (var d in Board.Dir)
            {
                int near = b.Active(p + d);
                if (near != 0) s += near == c ? 0.65 : 1;
            }
            if (level == 2)
            {
                var copy = b.Copy(); copy.Play(p);
                var forks = Candidates(copy, c, ct).Where(q => { ct.ThrowIfCancellationRequested(); return Gain(copy, q, c) > 0; }).Take(2).ToList();
                s += forks.Count * 7;
                if (forks.Count == 2)
                {
                    foreach (var q in forks)
                    {
                        var after = copy.Copy(); after.Play(q);
                        if (Win(after, c, ct) == null) s -= 6;
                    }
                }
                if (Win(copy, 3 - c, ct) != null || copy.Active(p) == 0) s -= 20;
            }
            if (s > score) { best = p; score = s; }
        }
        return best;
    }
}



