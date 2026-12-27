using Dots;
using Xunit;
public class SchoolTests
{
    public static string Assets => Environment.GetEnvironmentVariable("TOCHKI_ASSETS") ?? Path.GetFullPath("../../../../assets");
    public static Lesson[] All => Course.Load(Path.Combine(Assets, "course.json"));
    [Fact]
    public void IndependentLaddersStartBeforeFirstMove()
    {
        var routes = All.Where(l => l.Sequence is { Length: > 0 }).ToList();
        Assert.Equal(7, routes.Count);
        foreach (var lesson in routes)
        {
            var solo = lesson.Solo!;
            var start = solo.BeforeDemo();
            Assert.Equal(lesson.BeforeDemo().Stones.Count, start.Stones.Count);
            Assert.Equal(lesson.Sequence!.Select(s => new P(start.W - s.At[0], s.At[1])),
                solo.Sequence!.Select(s => Lesson.Point(s.At)));
            foreach (var route in new[] { lesson, solo })
            {
                var board = route.BeforeDemo();
                for (int i = 0; i < route.Pairs; i++)
                {
                    Assert.False(route.TryStep(board, i, Lesson.Point(route.Sample)).Success);
                    var step = route.TryStep(board, i, route.NextStep(board));
                    Assert.True(step.Success, route.Id + " step " + i);
                    Assert.Equal(i * 2, board.Moves.Count);
                    board = step.After;
                    Assert.True(board.Play(step.Reply!.Value));
                }
                Assert.Equal(route.Start().Stones, board.Stones);
                Assert.True(Tactics.Try(board, Lesson.Point(route.Sample), route.Kind, route.Count).Success);
            }
        }
    }
    [Fact]
    public void B01()
    {
        var m = All[0].Start();
        Assert.All(m.LegalMoves(), p => Assert.True(Tactics.Try(m, p, "move").Success));
        var s = All[2].Start();
        Assert.True(Tactics.Try(s, new(6, 5), "save").Success);
        var bad = Tactics.Try(s, new(0, 0), "save");
        Assert.Equal(new P(6, 5), bad.Reply); bad.After.Play(bad.Reply!.Value); Assert.Equal(0, bad.After.Active(new(6, 4)));
        var trap = All[3].Start(); trap.Play(new(4, 3));
        foreach (var q in trap.LegalMoves())
        {
            var b = trap.Copy(); b.Play(q); Assert.NotNull(Tactics.Win(b, 2));
        }
    }
    [Fact]
    public void C01()
    {
        Assert.Equal(new[] { 5, 6, 6, 8, 8, 6, 8, 5 }, All.GroupBy(l => l.Chapter).Select(g => g.Count()));
        Assert.Equal(52, All.Select(l => l.Id).Distinct().Count());
        List<string> errors = [];
        foreach (var l in All.SelectMany(l => l.Solo == null ? new[] { l } : new[] { l, l.Solo }))
        {
            var b = l.Start();
            if (!b.Stones.Keys.All(p => p.X >= 0 && p.X <= b.W && p.Y >= 0 && p.Y <= b.H)) errors.Add(l.Name + " bounds");
            var demo = l.BeforeDemo();
            foreach (var step in l.Sequence ?? [])
            {
                int side = demo.Turn;
                if (!demo.Play(Lesson.Point(step.At)) || demo.Zones.Count != 0) errors.Add(l.Name + " illegal demo " + Lesson.Point(step.At));
                int attacker = l.Kind == "save" ? 1 : 2;
                if ((side == attacker || step == l.Sequence![^1]) != (Tactics.Win(demo, attacker) != null)) errors.Add(l.Name + " wrong threat " + Lesson.Point(step.At));
            }
            Assert.Equal(b.Stones, demo.Stones);
            var good = Tactics.Try(b, Lesson.Point(l.Sample), l.Kind, l.Count);
            if (l.Reply is { } reply && Tactics.Gain(good.After, Lesson.Point(reply), 1) != 1) errors.Add(l.Name + " bad reply");
            if (!good.Success) errors.Add(l.Name + " bad sample " + good.Reply);
            if (l.Kind == "save" && Tactics.Win(b, 1) == null) errors.Add(l.Name + " safe");
            if (l.Kind == "fork" && Tactics.Win(b, 2) != null) errors.Add(l.Name + " already win");
            var answers = b.LegalMoves().Where(q => Tactics.Try(b, q, l.Kind, l.Count).Success).ToList();
            if (answers.Count == 0) errors.Add(l.Name + " impossible");
        }
        Assert.True(errors.Count == 0, string.Join(", ", errors));
    }
}


