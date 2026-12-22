using Dots;
using Xunit;
using System.Text.Json;

public class CoachTests
{
    [Fact] public void S01(){
        Player p=new("one","Игрок",1);
        Sample Stats()=>Coach.Stats(p,"capture",false,false);
        Assert.Equal("Пока нет данных",Stats().Text);
        for(int i=0;i<21;i++){
            var s=new Setup("capture",false,i);
            var d=s.Build();
            var series=new Series([s],103,false){Help=i==2?1:0,Wrong=i==3||i==4};
            if(i==20)d.Start.Stones[new(0,0)]=1;
            if(series.Wrong)Coach.Record(p,series,d,false);
            Coach.Record(p,series,d,true);Coach.Record(p,series,d,true);
            if(i==3)Assert.Equal("Мало попыток • 4",Stats().Text);
            if(i==4){
                Assert.Equal("2 из 5",Stats().Text);
                Assert.Empty(Stats().Trend);
                var reflected=d.Start.Copy();
                reflected.Stones=d.Start.Stones.ToDictionary(x=>new P(d.Start.W-x.Key.X,x.Key.Y),x=>x.Value);
                Assert.Equal(Coach.Position(d.Start),Coach.Position(reflected));
                Coach.Record(p,new([s],103,false),d,true);
                Assert.Equal("2 из 5",Stats().Text);
                Assert.True(Stats().Cases.Last().Repeated);
            }
            if(i==19)Assert.Equal(20,Stats().Count);
        }
        Assert.Equal(20,Stats().Count);
        Assert.Equal(1,Stats().Cases[0].Exercise!.Seed);
        Assert.NotEmpty(Stats().Trend);
        Assert.Empty(Coach.Stats(p,"capture",true,false).Cases);
        Assert.Empty(Coach.Stats(p,"capture",false,true).Cases);
        foreach(var t in Topic.All)foreach(bool reverse in new[]{false,true}){
            var queue=Coach.Queue(p,t,reverse);
            Assert.Equal(3,queue.Select(s=>Coach.Position(s.Build().Start)).Distinct().Count());
        }
    }
    [Fact] public void S02(){
        Family f=new();f.People.Add(new("one","Искра",0));f.People.Add(new("two","Иней",1));
        var m=f.New("one","two",12,8);var b=m.Replay();
        Observation Turn(P q,bool assist=false){
            var old=b.Copy();Assert.True(b.Play(q));
            var o=Coach.Observe(m,old,b,assist,default);
            f.Commit(m,b,observation:o);return o;
        }
        foreach(var q in new P[]{new(3,3),new(2,3),new(9,3),new(3,2),new(0,0),new(4,3)})Turn(q);
        Assert.False(Turn(new(0,1)).Event!.Success);Turn(new(8,3));
        Assert.Null(Turn(new(0,2)).Event);Turn(new(9,2));
        Assert.Null(Turn(new(3,4)).Event);Turn(new(10,3));
        var save=Turn(new(9,4),true).Event!;
        Assert.True(save.Success&&save.Help==1);
        Assert.Single(Coach.Stats(f.Who("one"),"save",false,true).Cases);
        var fork=new Setup("fork",false,0).Build();var attack=fork.Replay([fork.Sample]);
        var response=attack.Copy();response.Play(new(4,4));
        Assert.Null(Coach.Observe(m,attack,response,false,default).Event);
        var trade=new Setup("counter",false,1).Build();
        Assert.True(Coach.Observe(m,trade.Start,trade.Replay([trade.Sample]),false,default).Event!.Success);
        f.Commit(m,b,true);var snapshot=JsonSerializer.Serialize(f.People);
        f.Remember(Review.Find(m,default));f.Remember(Review.Find(m,default));
        Assert.Equal(snapshot,JsonSerializer.Serialize(f.People));
    }
    [Fact] public void Exposure(){
        var player=new Player("one","Искра",1);
        var spec=new Setup("capture",false,0);
        var d=spec.Build();
        var demo=new Series([spec],108,true);
        Coach.Help(player,demo,d,2);
        Assert.Empty(player.Skills);
        var attempt=new Series([spec],108,false);
        Coach.Record(player,attempt,d,true);
        Assert.False(player.Skills.Single().Value.Solo);
        var same=new Series([spec],108,false);
        Coach.Record(player,same,d,true);
        Assert.True(player.Skills.Single().Value.Repeated);
        Assert.False(player.Skills.Single().Value.Solo);
    }
    [Fact] public void Advice(){
        var player=new Player("one","Искра",1);
        for(int i=0;i<5;i++){
            var spec=new Setup("capture",false,i);
            Coach.Record(player,new([spec],108,false){Help=2},spec.Build(),true);
            PracticeEvent e=new("one","m/"+i,"m/"+i,"save",false,108,"Стратегия",0,i==0,false,DateTimeOffset.UtcNow,MatchId:"m",Index:i);
            player.Skills.Add(e.Key,e);
        }
        var tip=Coach.Advice(player);
        Assert.Equal("save",tip.Topic.Id);Assert.True(tip.Games);Assert.Equal("1 из 5",tip.Sample.Text);
        player.LastAdvice=tip.Topic.Id;
        Assert.Equal("capture",Coach.Advice(player).Topic.Id);
    }
    [Fact] public void S04(){
        var path=Directory.CreateTempSubdirectory();
        try{
            var store=new Store(path.FullName);var f=store.Load();
            Setup setup=new("capture",false,1);
            f=store.Change(f,x=>{
                x.People.Add(new("one","Искра",0){Training=new([setup],108,false)});
                x.People.Add(new("two","Иней",1));x.Who("one").Stars["move"]=3;
            });
            var stale=new Store(path.FullName);var old=stale.Load();
            f=store.Change(f,x=>x.Who("one").Strategic.Add(108));
            void Solve(Family x){
                var p=x.Who("one");Coach.Record(p,p.Training!,setup.Build(),true);
            }
            Assert.Throws<IOException>(()=>stale.Change(old,Solve));
            Assert.Empty(store.Load().Who("one").Skills);
            f=store.Change(f,Solve);f=store.Change(f,Solve);
            var actual=store.Load();
            Assert.Single(actual.Who("one").Skills);Assert.Empty(actual.Who("two").Skills);
            Assert.Equal(3,actual.Who("one").Total);
            Assert.True(actual.New("one","bot",16,12,rival:Rival.All[7]).Strategic);
            Assert.False(actual.New("two","bot",16,12,rival:Rival.All[7]).Strategic);
        }finally{path.Delete(true);}
    }
}
