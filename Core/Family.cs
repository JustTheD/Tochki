using Microsoft.Data.Sqlite;
using System.Text.Json;
namespace Dots;

public record Player(string Id, string Name, int Face)
{
    public Dictionary<string,PracticeEvent> Skills {get;init;}=[];
    public Dictionary<string,int> Assistance {get;init;}=[];
    public HashSet<string> Missed {get;init;}=[];
    public HashSet<int> Strategic {get;init;}=[];
    public bool Tips {get;set;}=true;
    public string? LastAdvice {get;set;}
    public AudioOptions Audio {get;set;}=new();
    public Series? Training {get;set;}
    public List<Mistake> Mistakes {get;init;}=[];
    public Dictionary<string,int> Mastery {get;init;}=[];
    public Dictionary<string,List<P>> Episodes {get;init;}=[];
    public Dictionary<string, int> Stars { get; init; } = [];
    public HashSet<string> Events { get; init; } = [];
    public int Style { get; set; }
    public int TrainingWidth { get; set; } = 16;
    public int TrainingHeight { get; set; } = 12;
    public int? TrainingId { get; set; }
    public Dictionary<int,bool> Warnings { get; init; } = [];
    public bool Warn(Rival rival) => Warnings.GetValueOrDefault(rival.Id, rival.Number == 1);
    public int Total => Stars.Values.Sum();
    public void Complete(Lesson l, int stars)
    {
        Stars[l.Id] = Math.Max(Stars.GetValueOrDefault(l.Id), stars);
        RecordSkill(l);
    }
    internal void RecordSkill(Lesson l)
    {
        Events.Add(l.Kind + "/" + l.Id);
        if (l.Kind is "take" or "fork") Events.Add("capture");
    }
    public bool[] Badges() => [Events.Contains("capture"),Events.Count(e=>e.StartsWith("save/"))>=10,
        Events.Any(e=>e.StartsWith("fork/")),Events.Count(e=>e.StartsWith("fixed/"))>=5,Events.Contains("winner"),Stars.Count>=52];
}
public record Seat(string Id, string Name, int Face, int Style)
{
    public static Seat From(Player p) => new(p.Id, p.Name, p.Face, p.Style);
}
public record Match(string Id, Seat Red, Seat Blue, int W, int H, int Bot = -1)
{
    public bool Strategic {get;set;}
    public string StyleName=>Bot<0?"Семья":Strategic?"Стратегия":"Классика";
    public Dictionary<int,string> Threats {get;init;}=[];
    public string? Theme {get;set;}
    public string? AlertKey {get;set;}
    public int BotFormat { get; init; } = 1;
    public Rival? Opponent() => Rival.Resolve(BotFormat,Bot);
    public string BlueLabel() => Bot == -1 ? Blue.Name : Opponent() is {} r ? r.Title+(r.Number>=8?" / "+StyleName:"") : "Уровень неизвестен";
    public int Rules { get; init; } = 1;
    public string Initial { get; init; } = "empty-red";
    public List<P> Moves { get; init; } = [];
    public int R { get; set; }
    public int B { get; set; }
    public bool Done { get; set; }
    public int Turn => 1 + Moves.Count % 2;
    public string Result => !Done ? "Игра идёт" : R == B ? "Ничья" : "Победа • " + Side(R > B ? 1 : 2).Name;
    public Seat Side(int c) => c == 1 ? Red : Blue;
    public Board Replay(int? count = null, CancellationToken ct = default)
    {
        if (Rules != 1 || Initial != "empty-red") throw new InvalidDataException("Неизвестные правила");
        Board b = new(W, H);
        foreach (var p in Moves.Take(count ?? Moves.Count))
        {
            ct.ThrowIfCancellationRequested();
            if (!b.Play(p)) throw new InvalidDataException("Повреждена запись хода");
        }
        if (count == null && (b.Score(1) != R || b.Score(2) != B)) throw new InvalidDataException("Не совпадает счёт");
        return b;
    }
}
public record Moment(string MatchId, int Index, string PlayerId, string Kind, P Solution, P Target, bool Good)
{
    public string Key => MatchId + "/" + Index;
    public string SolvedKey => "solved/" + Key;
}
public class Family
{
    public List<Player> People { get; init; } = [];
    public List<Match> Games { get; init; } = [];
    public List<Moment> Tasks { get; init; } = [];
    public int W { get; set; } = 59;
    public int H { get; set; } = 42;
    public bool Calm { get; set; }
    public double Volume { get; set; } = .8;
    public Player Who(string id) => People.Single(p => p.Id == id);
    public Match Game(string id) => Games.Single(g => g.Id == id);
    public Match New(string a, string b, int w, int h, int bot = -1, Rival? rival = null)
    {
        if (a == b || w is < 4 or > 200 || h is < 4 or > 200) throw new ArgumentException("Проверьте размер и игроков");
        if (rival != null) bot = rival.Id;
        Match m = new(Guid.NewGuid().ToString("N"), Seat.From(Who(a)), bot < 0 ? Seat.From(Who(b)) : new("bot", "Робот", 1, 0), w, h, bot) { BotFormat = rival == null ? 1 : 2 };
        if(rival is {Number:>=8})m.Strategic=Who(a).Strategic.Contains(rival.Id);
        if (bot < 0) { W = w; H = h; }
        Games.Insert(0, m); return m;
    }
    public void Commit(Match m, Board b, bool finish = false,Observation? observation=null)
    {
        if (m.Done || b.Moves.Count != m.Moves.Count + (finish ? 0 : 1) || !m.Moves.SequenceEqual(b.Moves.Take(m.Moves.Count))) throw new InvalidOperationException();
        if(!finish&&observation!=null){
            m.Threats[m.Turn]=observation.Group;
            if(observation.Event is {} e)Who(m.Side(m.Turn).Id).Skills.TryAdd(e.Key,e);
        }
        if (!finish) m.Moves.Add(b.Moves[^1]);
        m.R = b.Score(1); m.B = b.Score(2);
        m.Done = finish || b.Free == 0;
        foreach (var user in People.Where(p => m.Red.Id == p.Id || m.Blue.Id == p.Id))
        {
            int c = user.Id == m.Red.Id ? 1 : 2;
            if (b.Score(c) > 0) user.Events.Add("capture");
            if (m.Done && m.Bot < 0 && b.Score(c) > b.Score(3 - c)) user.Events.Add("winner");
        }
    }
    public void Remember(IEnumerable<Moment> moments)
    {
        foreach (var task in moments) if (!Tasks.Any(t => t.Key == task.Key)) Tasks.Add(task);
    }
    public void Solved(Moment t)
    {
        var owner = Who(t.PlayerId);
        owner.Events.Add(t.SolvedKey);
        if (t.Kind == "take") owner.Events.Add("capture");
        if (!t.Good) owner.Events.Add("fixed/" + t.Key);
        if (t.Kind == "save") owner.Events.Add("save/" + t.Key);
    }
}
public static class Review
{
    public static List<Moment> Find(Match m, CancellationToken token)
    {
        List<Moment> list = [];
        if (!m.Done) return list;
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(6000);
        var ct = budget.Token;
        Board b = new(m.W, m.H);
        try
        {
            for (int i = 0; i < m.Moves.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                int c = b.Turn;
                var before = b.Copy(); var move = m.Moves[i]; b.Play(move);
                var seat = m.Side(c);
                if (seat.Id == "bot") continue;
                bool good = b.Score(c) > before.Score(c);
                P? choice = good ? move : Tactics.Win(before, c, ct);
                if (choice is P q)
                {
                    var win = before.Copy(); win.Play(q);
                    var target = before.Stones.Keys.First(p => before.Active(p) == 3 - c && win.Off.GetValueOrDefault(p) == c);
                    list.Add(new(m.Id, i, seat.Id, "take", q, target, good));
                }
                else if (i + 1 < m.Moves.Count && Tactics.Gain(b, m.Moves[i + 1], 3 - c) > 0 && Tactics.Win(before, 3 - c, ct) is P threat)
                {
                    var loss = before.Copy(3 - c); loss.Play(threat);
                    var target = before.Stones.Keys.First(p => before.Active(p) == c && loss.Off.GetValueOrDefault(p) == 3 - c);
                    foreach (var option in new[] { threat }.Concat(Tactics.Candidates(before, c)))
                    {
                        ct.ThrowIfCancellationRequested();
                        if (Tactics.Try(before, option, "save", 1, ct).Success)
                        {
                            list.Add(new(m.Id, i, seat.Id, "save", option, target, false)); break;
                        }
                    }
                }
            }
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        token.ThrowIfCancellationRequested();
        return list.GroupBy(t => t.PlayerId).SelectMany(g => g.Where(t => t.Good).Take(1).Concat(g.Where(t => !t.Good)).Concat(g.Where(t => t.Good).Skip(1)).Take(3)).ToList();
    }
}

// Единый снимок семейной библиотеки и индекс ходов фиксируются одной транзакцией.
public sealed class Store(string directory)
{
    string PathName => Path.Combine(directory, "family.sqlite");
    SqliteConnection Open()
    {
        Directory.CreateDirectory(directory);
        var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = PathName, Pooling = false, DefaultTimeout = 2 }.ToString());
        try { c.Open(); return c; } catch { c.Dispose(); throw; }
    }
    static object? Query(SqliteConnection c, string sql, params object[] args)
    {
        using var cmd = c.CreateCommand(); cmd.CommandText = sql;
        for (int i = 0; i < args.Length; i++) cmd.Parameters.AddWithValue("@p" + i, args[i]);
        return cmd.ExecuteScalar();
    }
    long revision;
    public Family Load()
    {
        bool exists = File.Exists(PathName);
        if (exists && new FileInfo(PathName).Length == 0) throw new InvalidDataException("Пустой файл базы");
        using var c = Open();
        var v = (long)Query(c, "pragma user_version")!;
        if (exists && (v is < 1 or > 3 || (string?)Query(c, "pragma quick_check") != "ok")) throw new InvalidDataException("Неизвестная или повреждённая база");
        if (v is 1 or 2)
        {
            using var backup = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = PathName + $".v{v}-" + Guid.NewGuid() + ".bak", Pooling = false }.ToString());
            backup.Open(); c.BackupDatabase(backup);
        }
        using var tx = c.BeginTransaction();
        if (!exists) Query(c, "create table library(id integer primary key, json text not null); insert into library values(1,'{}')");
        if (v < 2) Query(c, "alter table library add column rev integer not null default 0; create table moves(game text, num integer,x integer,y integer,primary key(game,num)); pragma user_version=2");
        var data = JsonSerializer.Deserialize<Family>((string)Query(c, "select json from library where id=1")!)!;
        if(v<3)Query(c,"pragma user_version=3");
        revision = (long)Query(c, "select rev from library where id=1")!;
        foreach (var game in data.Games)
        {
            game.Replay();
            if (v < 2) for (int i = 0; i < game.Moves.Count; i++) Insert(c, game, i);
        }
        Query(c, "update library set rev=rev where id=1"); tx.Commit();
        return data;
    }
    static void Insert(SqliteConnection c, Match game, int i) => Query(c, "insert into moves values(@p0,@p1,@p2,@p3)", game.Id, i, game.Moves[i].X, game.Moves[i].Y);
    public Family Change(Family previous, Action<Family> edit)
    {
        var next = JsonSerializer.Deserialize<Family>(JsonSerializer.Serialize(previous))!;
        edit(next);
        foreach(var player in next.People){
            if(player.Skills.Any(x=>x.Key!=x.Value.Key||x.Value.Owner!=player.Id)||
               player.Skills.Values.DistinctBy(x=>x.Episode).Count()!=player.Skills.Count)
                throw new InvalidDataException("Проверьте записи навыков");
        }
        using var c = Open(); using var tx = c.BeginTransaction();
        if ((long)Query(c, "select rev from library where id=1")! != revision) throw new IOException("База изменена в другом окне. Откройте игру заново.");
        foreach (var m in next.Games)
        {
            int n = previous.Games.FirstOrDefault(g => g.Id == m.Id)?.Moves.Count ?? 0;
            for (int i = n; i < m.Moves.Count; i++) Insert(c, m, i);
        }
        Query(c, "update library set json=@p0,rev=rev+1 where id=1", JsonSerializer.Serialize(next));
        tx.Commit(); revision++; return next;
    }
}
