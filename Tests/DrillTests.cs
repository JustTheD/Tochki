using Dots;
using Xunit;
public class DrillTests
{
    [Fact] public void Roles(){
        Assert.Equal("Не дать окружить",Topic.All[0].Reverse);
        Assert.Equal(26,Topic.All.SelectMany(t=>new[]{t.Main,t.Reverse}).Distinct().Count());
    }
    [Fact] public void P02(){
        List<string> errors=[];
        foreach(var topic in Topic.All)foreach(bool reverse in new[]{false,true}){
            HashSet<string> positions=[];
            for(int seed=0;seed<20;seed++){
                var setup=new Setup(topic.Id,reverse,seed);
                try{
                    var d=setup.Build();var b=d.Start.Copy();
                    Assert.All(b.Stones.Keys,p=>Assert.True(p.X>=0&&p.X<=b.W&&p.Y>=0&&p.Y<=b.H));
                    foreach(var (stone,color) in b.Stones){
                        if(b.Off.Count>0)break;
                        var previous=b.Copy(color);previous.Stones.Remove(stone);
                        Assert.True(previous.Play(stone)&&previous.Zones.Count==0,"closed before start "+stone);
                    }
                    if(d.Task is "fork" or "chase" or "sacrifice" or "trap" or "threat") Assert.Null(Tactics.Win(b,d.Side));
                    if(d.Task is "run" or "save" or "stop" or "protect" or "counter" or "avoid" or "detect")Assert.NotNull(Tactics.Win(b,d.Enemy));
                    Assert.True(positions.Add(string.Join(",",b.Stones.OrderBy(k=>k.Key.X*100+k.Key.Y))));
                    Assert.Equal(Outcome.Miss,d.Judge(b,new(0,0)));
                    var demo=d.Demo();
                    foreach(var p in demo){
                        if(b.Turn==d.Side)Assert.True(d.Judge(b,p)==(b.Moves.Count+1==demo.Count?Outcome.Success:Outcome.Continue),string.Join(" ",demo)+" at "+p+" "+d.Judge(b,p));
                        Assert.True(b.Play(p));
                    }
                    Assert.True(d.Enemy==b.Turn,string.Join(" ",demo));
                }catch(Exception e){errors.Add(setup.Key+" "+seed+" "+e.Message);break;}
            }
        }
        Assert.True(errors.Count==0,string.Join("\n",errors));
    }
    [Fact] public void Live(){
        foreach(var name in new[]{"fork","ladder","escape","sacrifice","trap"})
        foreach(var rival in Rival.All)
        for(int seed=0;seed<10;seed++){
            var d=new Setup(name,name=="escape",seed).Build();
            var b=d.Start.Copy();
            while(true){
                var p=d.Suggest(b);var state=d.Judge(b,p);
                Assert.True(state!=Outcome.Miss&&b.Moves.Count<12,$"{name}/{rival.Number}/{seed} "+string.Join(" ",b.Moves));
                b.Play(p);if(state==Outcome.Success)break;
                var q=rival.Choose(b,seed*100+b.Moves.Count)!.Value;b.Play(q);
                if(d.AfterReply(b)==Outcome.Declined)break;
            }
        }
    }
    [Fact] public void P03(){
        var d=new Setup("fork",false,0).Build();
        foreach(int x in new[]{4,8}){
            var b=d.Replay([new(6,4),new(x,4)]);
            Assert.Equal(Outcome.Success,d.Judge(b,new(12-x,4)));
        }
        // Обе цели закрываются через одну вершину. Общий блок снимает обе угрозы.
        var common=d.Start.Copy();
        common.Stones[new(4,4)]=1;
        Assert.False(Drill.Fork(common,new(8,4)));
        common.Play(new(8,4));
        Assert.Equal(2,Tactics.Gain(common,new(6,4),1));
        common.Play(new(6,4));Assert.Null(Tactics.Win(common,1));
        var chase=new Setup("ladder",false,0).Build();
        var away=chase.Replay([chase.Sample,new(0,0)]);
        Assert.Equal(Outcome.Success,chase.Judge(away,chase.Suggest(away)));
        var s=new Setup("sacrifice",false,0).Build();
        Assert.Equal(Outcome.Declined,s.AfterReply(s.Replay([s.Sample,new(0,0)])));
        var r=new Setup("recapture",false,0).Build();
        Assert.Equal(1,r.Start.Score(2));Assert.Equal(0,r.Replay([r.Sample]).Score(2));
    }
}