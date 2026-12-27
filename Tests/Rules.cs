using Xunit;
using Dots;
public class Rules
{
    static Board Set(int c, P[] r, P[] b)
    {
        Board a = new(6, 6) { Turn = c };
        foreach (var p in r) a.Stones.Add(p, 1);
        foreach (var p in b) a.Stones.Add(p, 2);
        return a;
    }
    static P[] loop = [new(2, 3), new(3, 2), new(4, 3)];
    static P mid = new(3, 3), end = new(3, 4);
    [Theory]
    [InlineData(16, 12, 221)]
    [InlineData(32, 24, 825)]
    [InlineData(59, 42, 2580)]
    [InlineData(80, 60, 4941)]
    [InlineData(200, 200, 40401)]
    public void A01(int w, int h, int n)
    {
        Board a = new(w, h); Assert.Equal(n, a.Free);
        foreach (P p in new P[] { new(0, 0), new(w, 0), new(0, h), new(w, h) }) Assert.True(a.Play(p));
        foreach (P p in new P[] { new(w, h), new(w + 1, h), new(w, h + 1), new(-1, 0) }) Assert.False(a.Play(p));
        Assert.Equal((1, 4, 0), (a.Turn, a.Moves.Count, a.Score(1)));
    }
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A02(int c)
    {
        var a = c == 2 ? Set(2, [mid], loop) : Set(1, loop, [mid]);
        Assert.Empty(a.Zones); a.Play(end);
        Assert.Equal((1, 0, 0, 3 - c), (a.Score(c), a.Score(3 - c), a.Active(mid), a.Stones[mid]));
        Assert.Equal(new[] { end, loop[0], loop[1], loop[2] }, Assert.Single(a.Zones).Path);
    }
    [Fact]
    public void A03()
    {
        var a = Set(2, [], loop); a.Play(end); Assert.Empty(a.Zones); a.Play(mid); Assert.Equal(1, a.Score(2));
        a = Set(2, [.. loop, end], [new(2, 2), new(3, 1), new(4, 2)]); a.Play(mid);
        Assert.Equal((1, 0, 2), (a.Score(2), a.Score(1), a.Active(mid)));
    }
    [Fact]
    public void HouseWithInnerStone()
    {
        P[] wall = new Board(6, 6).LegalMoves().Where(p => Math.Abs(p.X - 3) + Math.Abs(p.Y - 3) == 3).ToArray();
        var a = Set(2, [.. wall, mid], []);
        Assert.True(a.Play(new(4, 3))); Assert.Equal(1, a.Score(1)); Assert.Equal(0, a.Active(mid));
    }
    [Fact]
    public void A04()
    {
        var a = Set(2, [mid, .. new Board(6, 6).LegalMoves().Where(p => Math.Abs(p.X - 3) + Math.Abs(p.Y - 3) == 2 && p.Y != 5)], loop);
        foreach (var b in new[] { a.Copy(), a.Copy() })
        {
            b.Play(end); Assert.Equal(1, b.Score(2)); b.Play(new(3, 5));
            Assert.Equal((4, 0, 0), (b.Score(1), b.Score(2), b.Active(mid)));
        }
    }
    [Fact]
    public void A05()
    {
        var a = Set(2, [mid, new(5, 3)], [loop[0], loop[1], end, new(5, 2), new(5, 4), new(6, 3)]);
        a.Play(new(4, 3)); Assert.Equal((2, 2), (a.Zones.Count, a.Score(2)));
        a = Set(2, [mid], [.. loop, new(2, 2), new(4, 2)]); a.Play(end); Assert.Equal(new[] { end, loop[0], new(2, 2), loop[1], new(4, 2), loop[2] }, Assert.Single(a.Zones).Path);
    }
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void FullCorners(int side, bool house)
    {
        Board a = new(16, 12) { Turn = house ? 3 - side : side };
        P last = new(16, 4), target = new(15, 6);
        var rim = a.LegalMoves().Where(p => p.X is 0 or 16 || p.Y is 0 or 12).ToArray();
        foreach (var p in rim) a.Stones[p] = side;
        if (!house) { a.Stones.Remove(last); a.Stones[target] = 3 - side; }
        Assert.True(a.Play(house ? target : last));
        var z = Assert.Single(a.Zones);
        Assert.Equal(rim.Length, z.Path.Length);
        Assert.True(rim.ToHashSet().SetEquals(z.Path));
        Assert.Equal(15 * 11, z.Inside.Length);
        Assert.Equal(1, a.Score(side));
        Assert.All(rim, p => Assert.Equal(side, a.Active(p)));
    }
    [Fact]
    public void MissingOrInactiveCorners()
    {
        var a = Set(2, [mid, new(4, 2)], [.. loop, new(2, 2)]);
        a.Off[new(2, 2)] = 1;
        a.Play(end);
        Assert.Equal(4, Assert.Single(a.Zones).Path.Length);
        Assert.Equal(1, a.Score(2));
    }
    [Fact]
    public void A06()
    {
        var a = Set(2, [new(0, 2)], [new(0, 1), new(1, 2)]); a.Play(new(0, 3)); Assert.Empty(a.Zones);
        a = Set(2, [mid], a.LegalMoves().Concat(a.Stones.Keys).Where(p => Math.Abs(p.X - 3) + Math.Abs(p.Y - 3) == 3 && p.Y != 6).ToArray());
        a.Play(new(3, 6)); Assert.Equal(13, a.Off.Count); foreach (var p in a.Off.Keys) Assert.False(a.Play(p));
        Assert.Equal((1, 1, 1), (a.Moves.Count, a.Turn, a.Score(2)));
        var rand = new Random(31);
        for (int i = 0; i < 100; i++)
        {
            Board b = new(8, 8), c = new(8, 8), r = new(8, 8);
            foreach (var p in b.LegalMoves().OrderBy(_ => rand.Next()).ToArray())
            {
                Assert.Equal(b.Play(p), c.Play(i % 2 == 0 ? new(8 - p.Y, p.X) : new(8 - p.X, p.Y)));
                Assert.Equal((b.Score(1), b.Score(2)), (c.Score(1), c.Score(2)));
            }
            foreach (var p in b.Moves) Assert.True(r.Play(p));
            Assert.Equal(b.Off, r.Off); Assert.Equal(0, b.Free);
        }
    }
}

