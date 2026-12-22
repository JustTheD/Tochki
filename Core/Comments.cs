namespace Dots;

public record AudioOptions(int Mode=1,bool Sonya=true,bool Robot=true,bool Alerts=true,
    bool Hints=true,bool Praise=true,bool Effects=true,double Speech=1,double Level=.55)
{
    public static readonly string[] Names=["Тишина","По делу","С тренером","По запросу"];
    public double Volume(bool robot,bool request=false,bool important=false,bool praise=false){
        if(Mode==0||(!request&&(Mode==3||Mode==1&&!important))||!(robot?Robot:Sonya)||praise&&!Praise)return 0;
        return Speech;
    }
}
public class Rotation
{
    readonly Dictionary<string,Queue<int>> recent=[];
    long? last;
    public bool Allow(long ms,bool urgent){
        if(urgent)return true;
        if(last.HasValue&&ms-last<20000)return false;
        last=ms;return true;
    }
    public string Pick(string category,int count=8){
        if(!recent.TryGetValue(category,out var q))recent[category]=q=new();
        if(count<=5&&q.Count==count)q.Clear();
        var pool=Enumerable.Range(1,count).Except(q).ToArray();
        int n=pool[Random.Shared.Next(pool.Length)];q.Enqueue(n);
        if(q.Count>5)q.Dequeue();
        return $"v14.{category}.{n:00}";
    }
}
public record Danger(P Move,P[] Victims,bool CanSave)
{
    public string Key=>string.Join("/",Victims.OrderBy(p=>p.X).ThenBy(p=>p.Y));
    public static Danger? Find(Board b,CancellationToken ct=default){
        int attacker=3-b.Turn;
        Danger? best=null;
        foreach(var p in Tactics.Candidates(b,attacker,ct)){
            ct.ThrowIfCancellationRequested();
            var d=b.Copy(attacker);d.Play(p);
            if(d.Score(attacker)<=b.Score(attacker))continue;
            var group=d.Off.Keys.Where(q=>b.Active(q)==b.Turn&&d.Off[q]==attacker).ToArray();
            if(group.Length==0||group.Length<=(best?.Victims.Length??0))continue;
            bool safe=new[]{p}.Concat(Tactics.Candidates(b,b.Turn,ct)).Any(q=>Tactics.Try(b,q,"save",1,ct).Success);
            best=new(p,group,safe);
        }
        return best;
    }
    public static string? PlayerEvent(Board before,Board after,Danger? old,CancellationToken ct){
        int delta=after.Score(1)-before.Score(1);
        if(delta>0)return delta==1?"lost.one":"lost.many";
        if(old!=null&&old.Victims.All(p=>after.Active(p)==1)&&Tactics.Win(after,2,ct)==null)return "escaped";
        if(after.W*after.H<=900&&Tactics.Win(before,1,ct)==null&&Drill.Fork(before,after.Moves[^1],ct))return "fork.against";
        return null;
    }
}
public class Alerts
{
    public string? Last {get;set;}
    public bool Update(Danger? threat){
        var key=threat?.CanSave==true?threat.Key:null;
        bool fresh=key!=null&&key!=Last;Last=key;return fresh;
    }
}
