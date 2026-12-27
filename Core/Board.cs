namespace Dots;

public readonly record struct P(int X, int Y)
{
    public static P operator +(P a, P b) => new(a.X + b.X, a.Y + b.Y);
    public override string ToString() => $"({X}, {Y})";
}
public record Zone(int Side, P[] Path, P[] Inside, int Taken);
public sealed class Board(int w, int h)
{
    public int W { get; } = w;
    public int H { get; } = h;
    public int Turn = 1;
    public Dictionary<P, int> Stones = new();
    public Dictionary<P, int> Off = new();
    public List<Zone> Zones = new();
    public List<P> Moves = new();
    public int Free => (W + 1) * (H + 1) - Stones.Count - Off.Keys.Count(p => !Stones.ContainsKey(p));
    public int Score(int c) => Off.Count(k => k.Value == c && Stones.GetValueOrDefault(k.Key) == 3 - c);
    public int Active(P p) => Off.ContainsKey(p) ? 0 : Stones.GetValueOrDefault(p);
    public bool Legal(P p) => p.X >= 0 && p.X <= W && p.Y >= 0 && p.Y <= H && !Off.ContainsKey(p) && !Stones.ContainsKey(p);
    public IEnumerable<P> LegalMoves()
    {
        for (int y = 0; y <= H; y++) for (int x = 0; x <= W; x++) if (Legal(new(x, y))) yield return new(x, y);
    }
    public Board Copy(int? turn = null) => new(W, H) { Turn = turn ?? Turn, Stones = new(Stones), Off = new(Off), Zones = new(Zones), Moves = new(Moves) };
    public static readonly P[] Dir = [new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1), new(0, -1), new(1, -1)];
    // Обходим грани по полурёбрам, оставляя грань справа. Диагональ
    // полностью занятого квадрата не нужна ни для одной непустой грани.
    bool Edge(P a, int d, int c)
    {
        if (Active(a + Dir[d]) != c) return false;
        return d % 2 == 0 || Active(a + Dir[d - 1]) != c || Active(a + Dir[(d + 1) % 8]) != c;
    }
    IEnumerable<Zone> Faces(P start, int c)
    {
        HashSet<int> seen = [];
        for (int first = 0; first < 8; first++)
        {
            if (seen.Contains(first) || !Edge(start, first, c)) continue;
            var a = start; int d = first;
            List<P> path = [a];
            Dictionary<P, int> index = new() { { a, 0 } };
            do
            {
                if (a == start) seen.Add(d);
                a += Dir[d];
                if (index.TryGetValue(a, out int i))
                {
                    if (i == 0 && path.Count >= 4)
                    {
                        var zone = Interior(path, c);
                        if (zone != null) yield return zone;
                    }
                    while (path.Count > i + 1) { index.Remove(path[^1]); path.RemoveAt(path.Count - 1); }
                }
                else { index[a] = path.Count; path.Add(a); }
                d = (d + 3) % 8;
                while (!Edge(a, d, c)) d = (d + 7) % 8;
            } while (a != start || d != first);
        }
    }
    Zone? Interior(List<P> path, int c)
    {
        int area = 0;
        var prev = path[^1];
        foreach (var p in path) { area += prev.X * p.Y - prev.Y * p.X; prev = p; }
        if (area <= path.Count - 2) return null; // формула Пика
        HashSet<P> border = new(path);
        List<P> inside = [];
        int taken = 0;
        // На целой строке пересечение единичного ребра всегда совпадает с вершиной.
        foreach (var row in path.Select((p, i) => (p, q: path[(i + 1) % path.Count])).Where(e => e.p.Y != e.q.Y)
            .Select(e => e.p.Y < e.q.Y ? e.p : e.q).GroupBy(p => p.Y))
        {
            var xs = row.Select(p => p.X).Order().ToArray();
            for (int i = 0; i < xs.Length; i += 2) for (int x = xs[i] + 1; x < xs[i + 1]; x++)
            {
                P p = new(x, row.Key);
                if (border.Contains(p)) continue;
                inside.Add(p);
                if (Active(p) == 3 - c) taken++;
            }
        }
        if (taken == 0) return null;

        // Грань справа по ходу обхода. У каждой диагонали есть ровно один
        // внешний угол. Добавляем полклетки без новых внутренних узлов.
        // Не меняем граф Faces: у соседних областей могут быть общие вершины.
        List<P> outline = new(path.Count);
        for (int i = 0; i < path.Count; i++)
        {
            var a = path[i];
            var b = path[(i + 1) % path.Count];
            outline.Add(a);
            int dx = b.X - a.X, dy = b.Y - a.Y;
            if (dx == 0 || dy == 0) continue;
            P corner = dx == dy ? new(b.X, a.Y) : new(a.X, b.Y);
            if (Active(corner) == c && border.Add(corner)) outline.Add(corner);
        }
        return new(c, outline.ToArray(), inside.ToArray(), taken);
    }
    public bool Play(P p)
    {
        if (!Legal(p)) return false;
        Stones[p] = Turn; Moves.Add(p);
        var captures = Dir.Count(d => Active(p + d) == Turn) >= 2 ? Faces(p, Turn).ToList() : [];
        Turn = 3 - Turn;
        if (captures.Count == 0)
        {
            for (int x = p.X - 1; x >= 0; x--)
            {
                P q = new(x, p.Y);
                if (Active(q) != Turn) continue;
                var house = Faces(q, Turn).FirstOrDefault(f => f.Inside.Contains(p));
                if (house != null) { captures.Add(house); break; }
            }
        }
        foreach (var z in captures)
        {
            Zones.RemoveAll(old => z.Inside.Contains(old.Path[0]) && old.Side != z.Side);
            Zones.Add(z);
            foreach (var q in z.Inside) Off[q] = z.Side;
        }
        return true;
    }
}

