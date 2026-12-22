using Dots;
using Xunit;
using System.Text.Json;

public class VoiceTests
{
    [Fact] public void V03(){
        var single=new Setup("capture",true,0).Build();
        var group=new Setup("capture",true,3).Build();
        var a=Danger.Find(single.Start)!;Assert.Single(a.Victims);Assert.True(a.CanSave);
        var b=Danger.Find(group.Start)!;Assert.Equal(4,b.Victims.Length);Assert.True(b.CanSave);
        Alerts alerts=new();
        for(int i=0;i<10;i++){
            var board=group.Start.Copy();board.Stones[new(i,0)]=1;
            Assert.Equal(i==0,alerts.Update(Danger.Find(board)));
        }
        var escaped=group.Replay([b.Move]);Assert.Null(Danger.Find(escaped.Copy(1)));
        Assert.Equal("escaped",Danger.PlayerEvent(group.Start,escaped,b,default));
        Assert.False(alerts.Update(null));Assert.True(alerts.Update(b));
        var empty=single.Start.Copy();empty.Stones.Remove(single.Target);
        Assert.Null(Danger.Find(empty));empty.Stones[single.Sample]=2;
        Assert.Null(Danger.Find(empty));Assert.True(empty.Play(single.Target));Assert.Equal(1,empty.Score(2));
        foreach(int i in new[]{0,2}){
            var d=new Setup("capture",false,i).Build();
            Assert.Equal(i==0?"lost.one":"lost.many",Danger.PlayerEvent(d.Start,d.Replay([d.Sample]),null,default));
        }
        var fork=new Setup("fork",false,0).Build();
        Assert.Equal("fork.against",Danger.PlayerEvent(fork.Start,fork.Replay([fork.Sample]),null,default));
        var failed=fork.Start.Copy();failed.Stones[new(6,3)]=2;
        Assert.False(Drill.Fork(failed,fork.Sample));
        Assert.Null(Danger.PlayerEvent(failed,After(failed,fork.Sample),null,default));
        static Board After(Board b,P p){var copy=b.Copy();copy.Play(p);return copy;}
        var danger=Danger.Find(fork.Replay([fork.Sample]))!;
        Assert.False(danger.CanSave);
        Assert.Throws<OperationCanceledException>(()=>Drill.Fork(fork.Start,fork.Sample,new CancellationToken(true)));
        var rotation=new Rotation();
        foreach(int size in new[]{3,8}){
            List<string> ids=[];
            for(int i=0;i<36;i++){
                string next=rotation.Pick("x"+size,size);
                Assert.DoesNotContain(next,ids.TakeLast(size==3?i%3:5));ids.Add(next);
            }
        }
        Assert.True(rotation.Allow(0,false));Assert.False(rotation.Allow(19999,false));
        Assert.True(rotation.Allow(19999,true));Assert.True(rotation.Allow(20000,false));
    }
    [Fact] public void Modes(){
        foreach(bool robot in new[]{true,false}){
            Assert.Equal(0,new AudioOptions(0).Volume(robot,true));
            Assert.Equal(0,new AudioOptions().Volume(robot));
            Assert.Equal(1,new AudioOptions().Volume(robot,important:true));
            Assert.Equal(1,new AudioOptions(2).Volume(robot));
            Assert.Equal(0,new AudioOptions(3).Volume(robot,important:true));
            Assert.Equal(1,new AudioOptions(3).Volume(robot,true));
            Assert.Equal(0,new AudioOptions(2,!robot?false:true,!robot).Volume(robot,true));
        }
    }
    [Fact] public void V01(){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(SchoolTests.Assets,"voice/index.json")));
        var all=doc.RootElement.EnumerateObject().ToDictionary(x=>x.Name,x=>x.Value);
        Assert.Equal(428,all.Count);
        foreach(var id in Topic.All.Select(t=>"coach."+t.Id).Append("compare"))
            Assert.Equal("xenia",all[id].GetProperty("speaker").GetString());
        foreach(var t in Topic.All)
        foreach(string role in new[]{"",".reverse"})
        foreach(string kind in new[]{"goal","success","hint"})
            Assert.Equal("xenia",all[$"v14.{t.Id}{role}.{kind}.01"].GetProperty("speaker").GetString());
        foreach(string category in "threat.single threat.group lost.one lost.many escaped fork.against result success review retry series".Split())
        for(int i=1;i<=8;i++){
            var entry=all[$"v14.{category}.{i:00}"];
            Assert.Equal(category,entry.GetProperty("event").GetString());
            Assert.Equal(category is "success" or "review" or "retry" or "series"?"xenia":"aidar",entry.GetProperty("speaker").GetString());
        }
    }
}