using Dots;
using Xunit;
using System.Text.Json;

public class TrainingTests
{
    [Fact]
    public void Formats()
    {
        Assert.Equal(10, Rival.All.Select(x => x.Id).Distinct().Count());
        Assert.Equal(Enumerable.Range(1, 10), Rival.All.Select(x => x.Number));
        foreach (var (id, n) in new[] { (0, 1), (1, 8), (2, 10) })
        {
            var game = JsonSerializer.Deserialize<Match>($$"""{"Id":"x","W":6,"H":6,"Bot":{{id}}}""")!;
            Assert.Equal(n, game.Opponent()!.Number);
            Assert.Null(Rival.Resolve(2, id));
        }
        Assert.Null(Rival.Resolve(1, 101));
        Assert.Null(Rival.Resolve(3, 101));
        Assert.Null(Rival.Resolve(2, 999));
        Assert.Equal("Уровень неизвестен", new Match("x", new("a", "Звезда", 2, 0), new("bot", "Робот", 1, 0), 6, 6, 9).BlueLabel());
    }

    [Fact]
    public void IndependentWarnings()
    {
        Player player = new("p", "Имя", 0);
        foreach (var level in Rival.All)
        {
            Assert.Equal(level.Number == 1, player.Warn(level));
            Board b = new(8, 8);
            foreach (var p in new P[] { new(4, 4), new(3, 4), new(0, 0), new(4, 3), new(0, 1), new(5, 4) }) b.Play(p);
            var legal = b.LegalMoves().ToArray();
            foreach (int seed in Enumerable.Range(101, 20))
            {
                P? Response(bool enabled)
                {
                    player.Warnings[level.Id] = enabled;
                    var copy = b.Copy();
                    if (player.Warn(level)) Assert.Equal(new P(4, 5), Tactics.Win(copy, 2));
                    Assert.Equal(legal, copy.LegalMoves());
                    Assert.True(copy.Play(new(4, 5)));
                    Assert.Null(Tactics.Win(copy, 2));
                    var p = level.Choose(copy, seed);
                    Assert.True(copy.Legal(p!.Value));
                    return p;
                }
                Assert.Equal(Response(true), Response(false));
            }
            Assert.Throws<OperationCanceledException>(() => level.Choose(b, 7, new CancellationToken(true)));
            Board full = new(4, 4);
            while (full.Free > 0) Assert.True(full.Play(level.Choose(full, 42)!.Value));
            Assert.Null(level.Choose(full, 42));
        }
    }
}
