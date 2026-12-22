using Dots;
using Xunit;
using System.Text.Json;

public class StrategyTests
{
    [Fact] public void Trade(){
        var path=Path.GetFullPath("../../../../Tochki_160/trade.json",AppContext.BaseDirectory);
        using var doc=JsonDocument.Parse(File.ReadAllText(path));
        foreach(bool swap in new[]{false,true})
        foreach(int mask in Enumerable.Range(0,8)){
            P Map(JsonElement p){
                int x=p[0].GetInt32(),y=p[1].GetInt32();
                if((mask&1)>0)x=12-x;if((mask&2)>0)y=8-y;
                return mask<4?new(x,y):new(y,x);
            }
            Board b=mask<4?new(12,8):new(8,12);if(swap)b.Turn=2;
            foreach(var p in doc.RootElement.GetProperty("moves").EnumerateArray())Assert.True(b.Play(Map(p)));
            foreach(var test in doc.RootElement.GetProperty("cases").EnumerateArray()){
                var line=Strategy.Evaluate(b,Map(test.GetProperty("move")));
                Assert.Equal(test.GetProperty("worstDelta").GetInt32(),line.Delta);
                var pair=Strategy.Compare(b,line.Move,default);
                if(line.Delta<0)Assert.Equal(0,pair!.Value.Other.Delta);
            }
            var choice=Strategy.Search(b,8);
            Assert.False(choice.Interrupted||choice.Selective);
            Assert.Equal(0,Strategy.Evaluate(b,choice.Move!.Value).Delta);
            var flip=b.Copy(3-b.Turn);
            Assert.Equal(1,Strategy.Evaluate(flip,Strategy.Search(flip,8).Move!.Value).Delta);
            Assert.Equal(12,b.Moves.Count);
        }
    }
    [Fact] public void Distant(){
        foreach(var level in new[]{8,9,10}){
            Board b=new(200,200);
            foreach(var p in new P[]{new(3,3),new(2,3),new(4,3),new(3,2),new(0,0),new(3,4),new(0,1),new(4,2),new(0,2),new(5,3),new(170,170),new(171,170)})
                Assert.True(b.Play(p));
            Assert.Equal(2,Tactics.Gain(b,new(4,4),2));
            var result=Strategy.Search(b,level);
            Assert.True(result.Selective);
            Assert.NotNull(result.Move);
            var d=b.Copy();d.Play(result.Move.Value);
            Assert.Null(Tactics.Win(d,2));
        }
    }
    [Fact] public void Cancel(){
        var b=new Board(200,200);b.Play(new(1,1));
        var result=Strategy.Search(b,10,new CancellationToken(true));
        Assert.True(result.Interrupted&&b.Legal(result.Move!.Value));
    }
}
