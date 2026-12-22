using System.Security.Cryptography;
using System.Text;
namespace Dots;

public record PracticeEvent(string Owner,string Episode,string Position,string Topic,bool Reverse,int Level,
    string Style,int Help,bool Success,bool Corrected,DateTimeOffset Time,Setup? Exercise=null,
    string? MatchId=null,int Index=0,string Action="решение",int Version=1,bool Available=true)
{
    public bool Solo=>Success&&Help==0&&!Corrected;
    public string Key=>MatchId==null?"practice/"+Topic+"/"+Reverse+"/"+Position:"game/"+Episode;
    public bool Repeated {get;set;}
    public DateTimeOffset? LastRepeat {get;set;}
    public List<P> Moves {get;init;}=[];
}

public record Sample(PracticeEvent[] Cases)
{
    public int Count=>Cases.Length;
    public int Wins=>Cases.Count(e=>e.Solo);
    public string Text=>Count==0?"Пока нет данных":Count<5?$"Мало попыток • {Count}":$"{Wins} из {Count}";
    public string Trend{
        get{
            int n=Count/2;
            if(n<5)return "";
            int diff=Cases.TakeLast(n).Count(e=>e.Solo)-Cases.Take(n).Count(e=>e.Solo);
            return diff==0?"Без изменений":$"{(diff>0?"Рост":"Снижение")} на {Math.Abs(diff)} из {n}";
        }
    }
}
public record Tip(Topic Topic,bool Reverse,bool Games,Sample Sample)
{
    public string Reason=>Sample.Count<5?"Давай познакомимся с приёмом «"+Topic.Name+"».": 
        (Games?"В партиях":"В упражнениях")+" самостоятельно получилось "+Sample.Text+". Потренируемся ещё?";
}
public record Observation(string Group,PracticeEvent? Event);
public static class Coach
{
    // Координаты относительно прямоугольника. Цвет задан относительно игрока.
    public static string Position(Board b){
        string Form(int mask){
            int w=mask<4?b.W:b.H,h=mask<4?b.H:b.W;
            string Cell(P p){
                int x=mask<4?p.X:p.Y,y=mask<4?p.Y:p.X;
                int Relative(int c)=>c==0?0:c==b.Turn?1:2;
                return $"{((mask&1)==0?x:w-x)},{((mask&2)==0?y:h-y)},{Relative(b.Stones.GetValueOrDefault(p))},{Relative(b.Off.GetValueOrDefault(p))}";
            }
            return $"{w}x{h}/"+string.Join(";",b.Stones.Keys.Union(b.Off.Keys).Select(Cell).Order(StringComparer.Ordinal));
        }
        var canonical=Enumerable.Range(0,8).Select(Form).Min(StringComparer.Ordinal)!;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
    public static void Help(Player p,Series s,Drill drill,int level){
        s.Help=Math.Max(level,s.Help);
        var key=drill.Spec.Key+"/"+Position(drill.Start);
        p.Assistance[key]=Math.Max(p.Assistance.GetValueOrDefault(key),level);
    }
    public static void Record(Player p,Series s,Drill drill,bool solved){
        var pos=Position(drill.Start);
        var spec=drill.Spec;
        var episode=s.Id+"/"+s.Scores.Count;
        var key=spec.Key+"/"+pos;
        if(!solved){p.Missed.Add(key);return;}
        var help=Math.Max(s.Help,p.Assistance.GetValueOrDefault(key));
        var item=new PracticeEvent(p.Id,episode,pos,spec.Id,spec.Reverse,s.Level,"Классика",help,true,
            p.Missed.Contains(key)||s.Error!=null||s.Wrong,DateTimeOffset.UtcNow,spec){Moves=[..s.Moves]};
        if(p.Skills.Values.Any(e=>e.Episode==episode))return;
        if(!p.Skills.TryAdd(item.Key,item)){
            var old=p.Skills[item.Key];

            old.LastRepeat=item.Time;
            old.Repeated|=s.Help==0&&!s.Wrong;
        }
    }
    public static Sample Stats(Player p,string topic,bool reverse,bool games)=>
        new(p.Skills.Values.Where(e=>e.Owner==p.Id&&e.Topic==topic&&e.Reverse==reverse&&
            (e.MatchId!=null)==games&&e.Available&&(!games||e.Help==0)).OrderBy(e=>e.Time).TakeLast(20).ToArray());
    public static Tip Advice(Player p){
        var options=from topic in Topic.All from reverse in new[]{false,true} from games in new[]{true,false}
            let sample=Stats(p,topic.Id,reverse,games)
            let misses=sample.Count-sample.Wins
            where sample.Count>=5&&misses>=2
            orderby games descending, misses descending, sample.Count descending, sample.Cases.Last().Time
            select new Tip(topic,reverse,games,sample);
        var known=options.ToArray();
        return known.FirstOrDefault(x=>x.Topic.Id!=p.LastAdvice)??
            Topic.All.Where(t=>t.Id!=p.LastAdvice).Select(t=>new Tip(t,false,false,Stats(p,t.Id,false,false)))
                .OrderBy(t=>t.Sample.Count).First();
    }
    public static Setup[] Queue(Player p,Topic topic,bool reverse){
        var recent=Stats(p,topic.Id,reverse,false).Cases;
        return Enumerable.Range(0,20).Select(i=>new Setup(topic.Id,reverse,i))
            .Select(s=>(s,pos:Position(s.Build().Start))).DistinctBy(x=>x.pos)
            .OrderBy(x=>recent.FirstOrDefault(e=>e.Position==x.pos)?.Time).Take(3).Select(x=>x.s).ToArray();
    }
    public static Observation Observe(Match m,Board before,Board after,bool assisted,CancellationToken ct){
        int c=before.Turn;
        var owner=m.Side(c).Id;
        if(owner=="bot")return new("",null);
        int i=before.Moves.Count;
        var danger=Danger.Find(before,ct);
        var win=Tactics.Win(before,c,ct);
        var move=after.Moves[^1];
        string group=danger?.Key??"";
        PracticeEvent Event(string topic,bool good,string action)=>new(owner,m.Id+"/"+i,m.Id+"/"+i,topic,false,
            m.Opponent()?.Id??0,m.StyleName,assisted?1:0,good,false,DateTimeOffset.UtcNow,null,m.Id,i,action);
        bool gain=after.Score(c)>before.Score(c);
        if(danger!=null){
            bool saved=danger.Victims.All(p=>after.Active(p)==c)&&Tactics.Win(after,3-c,ct)==null;
            var ongoing=m.Threats.GetValueOrDefault(c,"").Split('/').Intersect(group.Split('/')).Any();
            if(!danger.CanSave||ongoing)return new(saved?"":group,null);
            if(win!=null){
                // Полный расчёт ответа для каждого первого хода при конфликте целей.
                var actual=Strategy.Evaluate(before,move,ct);
                int best=actual.Delta;
                foreach(var q in before.LegalMoves()){
                    ct.ThrowIfCancellationRequested();
                    if(q!=move)best=Math.Max(best,Strategy.Evaluate(before,q,ct).Delta);
                }
                bool good=actual.Delta==best;
                return new(saved?"":group,good&&gain&&actual.Delta>0?
                    Event("counter",true,"контратака"):Event("trade",good,"размен"));
            }
            if(saved){
                var potential=before.Copy(3-c);potential.Play(danger.Move);
                return new("",potential.Score(c)<before.Score(c)?
                    Event("recapture",true,"удержал контур") with{Reverse=true}:Event("save",true,"спасение"));
            }
            if(Tactics.Win(after,c,ct)!=null)return new(group,null);
            return new(group,Event("save",false,"спасение"));
        }
        if(gain){
            if(after.Score(3-c)<before.Score(3-c))return new("",Event("recapture",true,"реализовал"));
            var captures=Tactics.Candidates(before,c,ct).Select(q=>Tactics.Gain(before,q,c)).Where(n=>n>0).Distinct().ToArray();
            if(captures.Length>1&&after.Score(c)-before.Score(c)==captures.Max())return new("",Event("fronts",true,"выбрал цель"));
            return new("",Event("capture",true,"реализовал"));
        }
        if(win!=null){
            if(Tactics.Win(after,c,ct)!=win||Drill.Fork(before,move,ct))return new("",null);
            var actual=Strategy.Evaluate(before,move,ct);
            if(Strategy.Evaluate(before,win.Value,ct).Delta>actual.Delta)return new("",Event("capture",false,"пропущен"));
        }else if(Drill.Fork(before,move,ct))return new("",Event("fork",true,"создал"));
        else if(Drill.Fork(before.Copy(3-c),move,ct)&&!Drill.CanFork(after,ct))
            return new("",Event("antifork",true,"предотвратил вилку"));
        else if(Tactics.Win(after,c,ct)!=null&&Tactics.Win(after,3-c,ct)==null)
            return new("",Event("save",true,"создал угрозу") with{Reverse=true});
        return new("",null);
    }
}
