using Dots;
using System.Diagnostics;
using System.Globalization;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var seeds = Enumerable.Range(101, 20).ToArray();
var old = new[] { 1, 8, 10 };
P? Pick(Board b, int n, int seed) => Rival.All[n - 1].Choose(b, seed);
Board Scene(int skill, int i)
{
    int c = 1 + i % 2, enemy = 3 - c;
    Board b = new(12, 7) { Turn = c };
    void Stone(P p, int side) { b.Stones.Add(p, side); b.Moves.Add(p); }
    void Ring(P center, int side, int gaps)
    {
        Stone(center, 3 - side);
        for (int k = 0; k < 4; k++) if ((gaps & (1 << k)) == 0) Stone(center + Board.Dir[k * 2], side);
    }
    int y = 1 + i % 6, x = i % 3 + 1;
    P left = new(x, y), right = new(11 - i % 3, 7 - y);
    int gap = 1 << (i % 4);
    if (skill == 6)
    {
        Ring(new(9, 7 - y), enemy, 1);
        Ring(new(11, 7 - y), enemy, 4);
        Ring(left, c, gap);
    }
    else if (skill < 4)
    {
        if (skill == 2 || skill == 3) Ring(right, enemy, 1 << ((i + 1) % 4));
        if (skill == 3) Ring(left, c, 3);
        else Ring(left, skill == 1 ? enemy : c, gap);
    }
    else
    {
        int side = skill == 4 ? c : enemy;
        Ring(left, side, 1 | (i % 2 == 0 ? 2 : 8));
        Ring(new(x + 2, y), side, 4 | (i % 3 == 0 ? 1 : 2));
    }
    // Отвлекающие группы разной длины, последний ход у левого участка.
    for (int j = 0; j < i % 5 + 1; j++) Stone(new(i >= 6 && skill is 4 or 5 ? 9 : 7, j + 1), 1 + j % 2);
    Stone(new(x - 1, y == 6 ? y - 1 : y + 1), enemy);
    if (i >= 6)
    {
        Board rotated = new(b.H, b.W) { Turn = c };
        foreach (var p in b.Moves)
        {
            P q = new(p.Y, b.W - p.X);
            rotated.Stones.Add(q, b.Stones[p]); rotated.Moves.Add(q);
        }
        return rotated;
    }
    return b;
}
IEnumerable<string> Reference(bool all=false)
{
    for (int k = 0; k < 8; k++) for (int i = 0; i < 6; i++)
    {
        var b = Scene(k, i);
        if (k == 6) { b = new(8, 8); b.Play(new(4, 4)); }
        if (k == 7) { b = Scene(0, i); foreach (var pair in b.Stones.ToArray().Where(a => a.Key.X < 5)) b.Stones.Add(pair.Key + new P(8, 0), pair.Value); }
        foreach (var n in all?Enumerable.Range(1,10):old) foreach (var seed in seeds)
            yield return $"{k} {i} {n} {seed} {Pick(b, n, seed)}";
    }
}
void Speed(IEnumerable<int> levels, bool cluster)
{
    foreach (var (w, h) in new[] { (59, 42), (200, 200) })
        foreach (var n in levels)
        {
            Board b = new(w, h);
            for (int j = 0; j < 20; j++) b.Play(cluster ? new(3 + j % 5, 3 + j / 5 + j % 2 * 6) : new(3 + j % 5 * 7, 3 + j / 5 * 7));
            Pick(b, n, 1);
            var times = seeds.Select(s => { var t = Stopwatch.StartNew(); var p = Pick(b, n, s); if (!b.Legal(p!.Value)) throw new Exception(); return t.Elapsed.TotalMilliseconds; }).Order().ToArray();
            Console.WriteLine($"{w} {n} {times[10]:F3} {times[18]:F3}");
        }
}
if(args.Contains("all-levels")){
    foreach(var item in Reference(true))Console.WriteLine(item);
    return;
}
var path = "tools/Ladder/legacy.txt";
if (!File.ReadLines(path).SequenceEqual(Reference())) throw new Exception("legacy");
Console.WriteLine("2880 legacy OK");
var levels = Enumerable.Range(1, 10);
if(args.Contains("strategy")){Arena.Run(args);return;}
if(args.Contains("voice")){
    Console.WriteLine("| Поле | Точек | Ступень | Без анализа, мс | С анализом, мс | Тайм-ауты |");
    Console.WriteLine("|---|---|---|---|---|---|");
    foreach(var (w,h) in new[]{(59,42),(200,200)})
    foreach(var dense in args.Contains("filled")?new[]{true}:new[]{false,true}){
        var b=new Board(w,h);
        if(args.Contains("filled")){
            // Полосы не образуют замкнутых областей с чужими точками.
            foreach(var p in b.LegalMoves().ToArray()){
                if(p.Y==0&&(p.X==0||p.X==w)||p.Y==1&&(p.X==0||p.X==w))continue;
                int color=1+p.Y%2;
                if(p.Y==h&&p.X>w/2)color=2;
                b.Stones[p]=color;
            }
        }else if(dense){
            for(int y=1;y<=12;y++)for(int x=1;x<=14;x++)
                if((x+3*y)%4!=0)b.Play(new(x+w/2-7,y+h/2-6));
        }else for(int j=0;j<20;j++)b.Play(new(3+j%5*7,3+j/5*7));
        foreach(var rival in Rival.All){
            int timeouts=0;
            P? Measure(int seed,bool on,out double ms){
                var clock=Stopwatch.StartNew();
                using var token=new CancellationTokenSource(2200);
                try{
                    var q=Thematic.Choose(rival,b,seed,null,token.Token);
                    if(q==null||!b.Legal(q.Value))throw new Exception("choice");
                    var d=b.Copy();d.Play(q.Value);
                    if(on)Danger.Find(d,token.Token);
                    return q;
                }catch(OperationCanceledException){timeouts++;return null;}
                finally{ms=clock.Elapsed.TotalMilliseconds;}
            }
            Measure(100,true,out _);timeouts=0;
            List<double> before=[],after=[];
            foreach(var seed in seeds){
                var x=Measure(seed,false,out double t);var y=Measure(seed,true,out double t2);
                if(x!=null&&y!=null&&x!=y)throw new Exception("sound changed bot");
                before.Add(t);after.Add(t2);
            }
            before.Sort();after.Sort();
            Console.WriteLine($"| {w} × {h} | {b.Stones.Count} | {rival.Number} | {before[10]:F2} / {before[18]:F2} | {after[10]:F2} / {after[18]:F2} | {timeouts} |");
        }
    }
    return;
}
if (args.Contains("speed"))
{
    bool cluster = args.Contains("cluster");
    Speed(old, cluster);
    Speed(levels.Except(old), cluster);
    return;
}
int offset = args.Contains("control") ? 10000 : 0;
int starts = int.Parse(args.FirstOrDefault(x => int.TryParse(x, out _)) ?? "240");
var pairs = Enumerable.Range(1, 9).Select(i => (i, i + 1)).Concat([(1, 8), (8, 10), (1, 10), (1, 4), (4, 8), (7, 10)]);
foreach (var (low, high) in pairs)
{
    int[] counts = new int[4];
    double[] margins = new double[starts];
    var openings = new string[starts];
    Parallel.For(0, starts, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
    {
        int seed = offset + 300 + i;
        Random r = new(seed);
        Board start = new(5 + i % 3, 5 + i % 2);
        for (int j = 0; j < 4 + i % 5; j++)
            start.Play(start.LegalMoves().Where(p => p.X > 0 && p.Y > 0 && p.X < start.W && p.Y < start.H).OrderBy(_ => r.Next()).First());
        openings[i] = $"{start.W}x{start.H} " + string.Join(" ",start.Moves);
        for (int side = 1; side <= 2; side++)
        {
            var b = start.Copy();
            while (b.Free > 0 && b.Moves.Count < 80)
            {
                var move = Pick(b, b.Turn == side ? high : low, seed * 100 + b.Moves.Count);
                if (move == null || !b.Play(move.Value)) throw new Exception("illegal");
            }
            if (b.Free == 0) margins[i] += .5 * Math.Sign(b.Score(side) - b.Score(3 - side));
            Interlocked.Increment(ref counts[b.Free > 0 ? 3 : 1 - Math.Sign(b.Score(side) - b.Score(3 - side))]);
        }
    });
    if (openings.Distinct().Count() != starts) throw new Exception("duplicate opening");
    double mean = margins.Average();
    double width = 1.96 * Math.Sqrt(margins.Sum(v => (v - mean) * (v - mean)) / starts / (starts - 1));
    Console.WriteLine($"{high}/{low} {string.Join(" ", counts)} {(mean-width)*100:F1} {(mean+width)*100:F1}");
}
bool Fork(Board b, P p)
{
    var a = b.Copy();
    if (!a.Play(p)) return false;
    // Одного опровергающего ответа достаточно. Успех требует всех ответов.
    if (a.LegalMoves().FirstOrDefault() is P q)
    {
        var test = a.Copy();
        if (test.Play(q) && Tactics.Win(test, b.Turn) == null) return false;
    }
    return Tactics.Try(b, p, "fork").Success;
}
bool Solves(Board b, P p, int skill)
{
    var a = b.Copy(); if (!a.Play(p)) throw new Exception("illegal");
    return skill switch
    {
        0 => a.Score(b.Turn) > b.Score(b.Turn),
        2 => a.Score(b.Turn) > b.Score(b.Turn) || Tactics.Win(a, a.Turn) == null,
        6 => a.Score(a.Turn) == 0 && Tactics.Win(a, a.Turn) == null,
        1 or 3 => a.Score(a.Turn) == b.Score(a.Turn) && Tactics.Win(a, a.Turn) == null,
        4 => Fork(b, p),
        _ => !a.LegalMoves().Any(q => Fork(a, q))
    };
}
// Порядок столбцов: захват, спасение, равный конфликт, дальняя защита,
// вилка, ответ, спасение двух против захвата одной, атака в равном конфликте.
var results = new int[10, 8];
Parallel.For(0, 42, new ParallelOptions { MaxDegreeOfParallelism = 8 }, index =>
{
    int skill = index / 6, i = index % 6 + (offset > 0 ? 6 : 0);
    var b = Scene(skill, i);
    var cache = new Dictionary<P, bool>();
    if (skill == 6 && !Tactics.Candidates(b, 3 - b.Turn).Any(q => Tactics.Gain(b, q, 3 - b.Turn) == 2)) throw new Exception("double");
    if (skill == 5 && !b.LegalMoves().Any(q => Fork(b.Copy(3 - b.Turn), q))) throw new Exception("no fork " + i);
    if ((skill is 1 or 2 or 3 or 6) != (Tactics.Win(b, 3 - b.Turn) != null) ||
       (skill is 0 or 2 or 6) != (Tactics.Win(b, b.Turn) != null)) throw new Exception($"bad {skill} {i}");
    foreach (var n in levels) foreach (int seed in seeds)
    {
        var p = Pick(b, n, seed + offset)!.Value;
        if (!cache.TryGetValue(p, out bool ok)) cache[p] = ok = Solves(b, p, skill);
        if (skill == 2 && Tactics.Gain(b, p, b.Turn) > 0) Interlocked.Increment(ref results[n - 1, 7]);
        if (ok) Interlocked.Increment(ref results[n - 1, skill]);
    }
    if (!cache.Values.Any(x => x) && !b.LegalMoves().Any(p => Solves(b, p, skill))) throw new Exception($"unsolved {skill} {i}");
});
foreach (var n in levels) Console.WriteLine($"{n} " + string.Join(" ", Enumerable.Range(0, 8).Select(k => results[n - 1, k])));
