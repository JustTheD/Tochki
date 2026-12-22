using Dots;
using Xunit;
using System.Text.Json;
using Microsoft.Data.Sqlite;
public class FamilyTests : IDisposable
{
    readonly string path = Directory.CreateTempSubdirectory("Семья Точки ").FullName;
    public void Dispose() => Directory.Delete(path, true);
    static Family Players() => new() { People = { new("a", "Снег", 0), new("b", "Снег", 0) } };
    static void Put(Family f, Match m, params P[] moves)
    {
        var b = m.Replay();
        foreach (var p in moves) { Assert.True(b.Play(p)); f.Commit(m, b); }
    }
    static P[] match = [new(2, 3), new(3, 3), new(3, 2), new(6, 5), new(4, 3), new(6, 6), new(0, 0), new(5, 5), new(3, 4)];
    [Fact]
    public void PracticeProgress()
    {
        var family = Players();
        var p = family.Who("a");
        var items = Puzzle.Available(family, p, SchoolTests.All).ToArray();
        Assert.Equal(99, items.Length);
        Assert.Equal(99, items.DistinctBy(x => x.Key).Count());
        foreach (var item in items) item.Complete(family, p.Id);
        var events = p.Events.Count;
        foreach (var item in items) item.Complete(family, p.Id);
        Assert.Equal(events, p.Events.Count);
        Assert.Empty(p.Stars);
        Assert.Equal(0, p.Total);
        Assert.False(p.Badges()[5]);
        Assert.All(Puzzle.Available(family, p, SchoolTests.All), x => Assert.True(x.Done));
        Assert.Empty(family.Who("b").Events);
    }
    [Fact]
    public void PersonalProgress()
    {
        var family = Players();
        var m = family.New("a", "b", 6, 6);
        Put(family, m, match); family.Commit(m, m.Replay(), true);
        family.Remember(Review.Find(m, default));
        var p = family.Who("a");
        var personal = Puzzle.Available(family, p, []).ToArray();
        Assert.Equal(2, personal.Length);
        var good = personal.Single(x => x.Moment!.Good);
        good.Complete(family, "b");
        Assert.Empty(family.Who("b").Events);
        Assert.DoesNotContain(good.Key, p.Events);
        good.Complete(family, "a");
        good.Complete(family, "a");
        Assert.Single(Puzzle.Available(family, p, []), x => x.Done);
        p.Events.Add("fixed/" + personal.Single(x => !x.Moment!.Good).Moment!.Key);
        Assert.All(Puzzle.Available(family, p, []), x => Assert.True(x.Done));
    }
    [Fact]
    public void ReloadEnclosure()
    {
        var s = new Store(path); var f = s.Load();
        f = s.Change(f, x =>
        {
            x.People.AddRange(Players().People);
            var g = x.New("a", "b", 6, 6);
            Put(x, g, new(3, 3), new(2, 3), new(3, 1), new(3, 2), new(1, 3), new(4, 3), new(5, 3), new(3, 4), new(2, 2), new(0, 0), new(2, 4), new(0, 6), new(4, 2), new(6, 0), new(4, 4), new(6, 6));
            Assert.Equal(1, g.B);
            Put(x, g, new P(3, 5));
        });
        var b = new Store(path).Load().Games.Single().Replay();
        Assert.Equal((4, 0, 0), (b.Score(1), b.Score(2), b.Active(new(3, 3))));
    }
    [Fact]
    public void A07()
    {
        var s = new Store(path); var f = s.Load();
        Assert.Empty(f.People); f = s.Change(f, x => x.People.AddRange(Players().People));
        Assert.Throws<ArgumentException>(() => f.New("a", "a", 6, 6));
        f = s.Change(f, x => Put(x, x.New("a", "b", 6, 6), match));
        var m = f.Games[0]; Assert.False(m.Done);
        var restart = new Store(path); f = restart.Load();
        Assert.Equal(m.Moves, f.Games[0].Moves); Assert.Equal(1, f.Games[0].Replay().Score(1));
        f = restart.Change(f, x =>
        {
            x.People[0] = x.People[0] with { Name = "Иней", Face = 2 };
            var g = x.Games[0]; x.Commit(g, g.Replay(), true);
            var rematch = x.New("a", "b", 6, 6); x.Commit(rematch, rematch.Replay(), true);
        });
        var read = new Store(path).Load();
        Assert.Equal("Ничья", read.Games[0].Result); Assert.Equal("Победа • Снег", read.Games[1].Result);
        Assert.Equal(("Иней", 2), (read.Who("a").Name, read.Who("a").Face));
        Assert.True(read.Who("a").Badges()[4]); Assert.False(read.Who("b").Badges()[4]);
        Assert.Throws<IOException>(() => s.Change(f, x => x.Games.Clear()));
        Assert.Equal(2, new Store(path).Load().Games.Count);
    }
    [Fact]
    public void A10BadDb()
    {
        var file = Path.Combine(path, "family.sqlite");
        File.WriteAllText(file, "Нечитаемая база"); Assert.ThrowsAny<Exception>(() => new Store(path).Load());
        Assert.Equal("Нечитаемая база", File.ReadAllText(file));
    }
    [Fact]
    public void Migration()
    {
        var file = Path.Combine(path, "family.sqlite");
        using (var con = new SqliteConnection("Pooling=false;Data Source=" + file))
        {
            con.Open(); using var cmd = con.CreateCommand();
            cmd.CommandText = "create table library(id integer primary key,json text);insert into library values(1,@a);pragma user_version=1";
            cmd.Parameters.AddWithValue("@a", JsonSerializer.Serialize(Players())); cmd.ExecuteNonQuery();
        }
        Assert.Equal(2, new Store(path).Load().People.Count); Assert.Single(Directory.GetFiles(path, "*.bak"));
    }
    [Fact]
    public void B03()
    {
        var db = new Store(path); var family = db.Load();
        family = db.Change(family, f =>
        {
            f.People.AddRange(Players().People);
            var p = f.People[0]; var lessons = SchoolTests.All;
            foreach (var stars in new[] { 1, 3, 1 }) p.Complete(lessons[0], stars);
            Assert.Equal(3, p.Total);
            foreach (var l in lessons)
            {
                p.Complete(l, 3); p.Complete(l, 2);
            }
            var m = f.New("b", "a", 6, 6); Put(f, m, match); f.Commit(m, m.Replay(), true);
        });
        var read = new Store(path).Load();
        Assert.Equal(156, read.People[0].Total); Assert.Equal(0, read.People[1].Total);
        Assert.Equal(new[] { true, true, true, false, false, true }, read.People[0].Badges());
    }
    [Fact]
    public void B04()
    {
        var f = Players(); var m = f.New("a", "b", 6, 6); Put(f, m, match); f.Commit(m, m.Replay(), true);
        var before = JsonSerializer.Serialize(m);
        var tasks = Review.Find(m, default);
        Assert.True(tasks.First().Good);
        Assert.Contains(tasks, t => t.Kind == "save" && t.Index == 7);
        Assert.Contains(tasks, t => !t.Good && t.Index == 6);
        foreach (var t in tasks) Assert.True(Tactics.Try(m.Replay(t.Index), t.Solution, t.Kind).Success);
        Assert.Equal(before, JsonSerializer.Serialize(m));
        Assert.ThrowsAny<OperationCanceledException>(() => Review.Find(m, new(true)));
        var empty = f.New("a", "b", 6, 6); f.Commit(empty, empty.Replay(), true);
        Assert.Empty(Review.Find(empty, default));
    }
    [Fact]
    public void C02()
    {
        var db = new Store(path); var f = db.Load();
        f = db.Change(f, x =>
        {
            x.People.AddRange(Players().People);
            for (int i = 0; i < 5; i++)
            {
                var m = x.New("a", "b", 6, 6); Put(x, m, match); x.Commit(m, m.Replay(), true);
                var tasks = Review.Find(m, default); x.Remember(tasks); x.Remember(tasks);
                foreach (var t in tasks.Where(t => t.PlayerId == "a")) { x.Solved(t); x.Solved(t); }
            }
        });
        var copy = new Store(path).Load(); Assert.True(copy.Who("a").Badges()[3]); Assert.False(copy.Who("b").Badges()[3]);
        Assert.Equal(15, copy.Tasks.Count);
        foreach (int level in new[] { 0, 1, 2 })
        {
            Board b = new(6, 6);
            while (b.Free > 0)
            {
                var p = Tactics.Bot(b, level, 42, default); Assert.NotNull(p); Assert.True(b.Play(p.Value));
            }
            Assert.Null(Tactics.Bot(b, level, 42, default));
        }
    }
}


