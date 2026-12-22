namespace Dots;

public record Topic(string Id,string Name,string Main,string Reverse)
{
    public static readonly Topic[] All = [
        new("capture","Захват","Окружить","Не дать окружить"),
        new("save","Спасение","Спасти точку","Создать угрозу"),
        new("fork","Вилка","Создать вилку","Сорвать вилку"),
        new("antifork","Защита от вилки","Предвидеть вилку","Найти двойную угрозу"),
        new("bridge","Мостик","Соединить группы","Помешать соединению"),
        new("ladder","Лесенка","Догнать","Уйти от погони"),
        new("escape","Выход из лесенки","Вырваться","Продолжить погоню"),
        new("counter","Контратака","Ответить атакой","Отразить контратаку"),
        new("sacrifice","Жертва","Предложить приманку","Распознать приманку"),
        new("trade","Размен","Выгодно обменять","Уменьшить потери"),
        new("recapture","Контрокружение","Окружить снаружи","Удержать контур"),
        new("fronts","Два фронта","Выбрать цель","Спасти важную группу"),
        new("trap","Ловушка","Подготовить ловушку","Обойти ловушку")];
    public string Goal(bool reverse) => reverse ? Reverse : Main;
}
public record Setup(string Id,bool Reverse,int Seed,int Rules=1)
{
    public Topic Topic => Topic.All.Single(t=>t.Id==Id);
    public string Key => Id+(Reverse?".reverse":"");
    public int Side => 1+Seed/5%2;
    public Drill Build() => new(this);
}
public record Mistake(Setup Position,string Attempt,List<P> Moves);
public record Series(Setup[] Queue,int Level,bool Study)
{
    public string Id {get;init;}=Guid.NewGuid().ToString("N");
    public List<int> Scores {get;init;}=[];
    public List<P> Moves {get;set;}=[];
    public int Help {get;set;}
    public int Attempts {get;set;}
    public string? Error {get;init;}
    public string State {get;set;}="play";
    public bool Wrong {get;set;}
    public bool Coached {get;init;}
    public bool Previewed {get;set;}
    public bool Paired {get;init;}
    public Series? Return {get;init;}
}

public enum Outcome { Miss, Continue, Success, Declined }
public sealed class Drill
{
    public Setup Spec {get;}
    public Board Start {get;}
    public P Sample, Target, Other, Bait;
    public int Count;
    public string Task;
    public int Side => Spec.Side;
    public int Enemy => 3-Side;
    public string Detail => Task switch {
        "trade" => $"За два хода с лучшим ответом получи разницу {Best:+0;-0;0} или лучше.",
        "chase" => "Оставляй один выход. Доведи погоню до захвата.",
        "run" => "Продли цепь через брешь к своим точкам.",
        "sacrifice" => "Подготовь взятие группы, пока робот может взять одну.",
        "trap" => "Создай угрозу. Если робот её пропустит, замкни контур.",
        "avoid" => "Не бери одну, если в ответ потеряешь больше.",
        "counter" => "Бери больше, чем можешь потерять за ответ.",
        "stop" => "Не оставь встречного захвата после своего хода.",
        "take" or "front" => $"Возьми не меньше {Count} за один ход.",
        "protect" => $"Сохрани группу из {Count} точек.",
        "fork" => "Создай две угрозы, затем замкни один из контуров.",
        _ => Spec.Topic.Goal(Spec.Reverse)
    };
    public int Best;
    public Drill(Setup spec)
    {
        Spec=spec;
        int n=spec.Seed%5+1, v=spec.Seed/5;
        bool rev=spec.Reverse;
        Task=(spec.Id,rev) switch {
            ("capture",false)=>"take",("capture",true) or ("save",false)=>"save",
            ("save",true)=>"threat",("bridge",false)=>"link",("bridge",true)=>"cut",
            ("fork",false) or ("antifork",true)=>"fork",("fork",true) or ("antifork",false)=>"block",
            ("ladder",false) or ("escape",true)=>"chase",("ladder",true) or ("escape",false)=>"run",
            ("counter",false)=>"counter",("counter",true)=>"stop",
            ("sacrifice",true)=>"avoid",("trade",_)=>"trade",
            ("recapture",false)=>"retake",("recapture",true)=>"hold",
            ("fronts",false)=>"front",("fronts",true)=>"protect",
            ("trap",true)=>"detect",_=>spec.Id };
        bool small=Task is "fork" or "block" && spec.Id=="fork" && n==1;
        var b=Start=new(small?12:18,small?8:10){Turn=Side};
        P At(int x,int y)=>new((v%2==1)?b.W-x:x,(v/2%2==1)?b.H-y:y);
        void Put(int x,int y,int c)=>b.Stones[At(x,y)]=c;
        // Полоса целей с разрывом на правом конце и, при подготовке, вторым слева.
        P Row(int x,int y,int length,int c,bool open=false)
        {
            for(int i=x;i<x+length;i++){
                Put(i,y,3-c);Put(i,y-1,c);Put(i,y+1,c);
            }
            if(!open) Put(x-1,y,c);
            return At(x+length,y);
        }
        // Контур — внешние ортогональные соседи связной группы.
        // Варьируем и очертание цели, и место последнего звена.
        P Shape(int x,int y,int length,int c,bool prepare=false){
            P[] cells=length switch {
                1=>[new(0,0)],
                2=>[new(0,0),new(0,1)],
                3=>[new(0,0),new(1,0),new(1,1)],
                4=>[new(0,0),new(1,0),new(1,1),new(0,1)],
                5=>[new(0,0),new(1,0),new(1,1),new(2,1),new(3,1)],
                6=>[new(0,0),new(0,1),new(1,1),new(2,1),new(2,0),new(3,1)],
                _=>[new(0,0),new(1,0),new(2,0),new(2,1),new(3,1),new(4,1),new(4,2)]
            };
            var gap=cells.MaxBy(p=>p.X*5+p.Y)+new P(1,0);
            foreach(var p in cells){
                Put(x+p.X,y+p.Y,3-c);
                foreach(var k in new[]{0,2,4,6}){
                    var q=p+Board.Dir[k];
                    if(!cells.Contains(q)&&q!=gap&&(!prepare||q!=new P(-1,0)))Put(x+q.X,y+q.Y,c);
                }
            }
            return At(x+gap.X,y+gap.Y);
        }
        Count=n; Target=At(4,5);
        switch(Task){
        case "take": case "save": case "threat":
            Sample=Shape(4,5,n,Task=="save"?Enemy:Side,Task=="threat");
            if(spec.Id=="save") {Put(4,3,Side);Put(5,2,Enemy);Put(6,3,Side);}
            break;
        case "link": case "cut":
            int join=Task=="link"?Side:Enemy;
            Target=At(7,4);Other=At(9,6);Sample=At(8,5);
            for(int i=0;i<n;i++) Put(7-i,4-i%2,join);
            Put(9,6,join);Put(10,6+n%2,join);Put(8,6,3-join);break;
        case "fork": case "block":
            int a=Task=="fork"?Side:Enemy, mid=small?6:9,y=small?4:5;
            Sample=At(mid,y);
            Row(mid-n,y,n,a,true);Row(mid+1,y,1+n/3,a,true);
            if(small){
                Put(2,6,a);Put(10,2,a);Put(2,5,3-a);Put(10,3,3-a);Put(3,6,3-a);Put(9,2,3-a);
            } else if(spec.Id=="antifork"){
                Row(3,2,1,a,true);Put(5,1,a);Put(5,2,3-a); // ложная вторая цепь
            }
            break;
        case "run": case "chase":
            int hunter=Task=="run"?Enemy:Side;
            int last=4+n, end=last+(spec.Id=="escape"?4:3);
            Put(2,5,hunter);
            for(int x=3;x<=end;x++){
                if(x<=last)Put(x,5,3-hunter);
                if(x<last||x==end)Put(x,4,hunter);
                Put(x,6,hunter);
            }
            if(Task=="run"){
                Put(last,4,hunter);Put(last+2,4,3-hunter);Sample=At(last+1,5);Other=At(last+2,4);
            }else{
                Sample=At(last,4);Put(end+1,5,hunter);
                if(spec.Id=="escape")Put(last+2,3,3-hunter);
            }
            break;
        case "retake": case "hold":
            int outer=Task=="retake"?Side:Enemy;
            var inner=Row(5,5,n,3-outer);
            b.Turn=3-outer;b.Play(inner);b.Moves.Clear();b.Turn=Side;
            for(int i=5;i<5+n;i++){Put(i,3,outer);Put(i,7,outer);}
            foreach(int x in new[]{4,5+n}){Put(x,4,outer);Put(x,6,outer);}
            Put(3,5,outer);Sample=At(6+n,5);break;
        case "front":case "protect":
            int attack=Task=="front"?Side:Enemy;
            Count=n+1;Sample=Shape(3,3,Count,attack);Target=At(3,3);Other=Row(13,7,1+n/4,attack);break;
        case "trade":
            Sample=Shape(3,3,n+(rev?2:1),rev?Enemy:Side);
            Other=Row(12,7,1,rev?Side:Enemy);
            Bait=Row(12,3,1,rev?Enemy:Side);
            if(!rev) Row(4,8,1,Enemy);
            Best=new[]{Sample,Other,Bait}.Max(p=>Balance(b,p));break;
        case "counter":case "stop":case "avoid":case "sacrifice":
            bool give=Task is "counter" or "sacrifice";
            Other=Row(3,3,1,give?Enemy:Side);
            Sample=Shape(9,6,n+1,give?Side:Enemy,Task=="sacrifice");
            if(Task=="stop"){Put(7,6,Side);Put(8,5,Side);}
            break;
        case "trap":case "detect":
            Sample=Shape(5,5,n,rev?Enemy:Side,!rev);
            if(rev){Other=Row(13,2,1,Side);}
            else {Put(3,3,Side);Put(4,2,Enemy);Put(3,2,Enemy);}
            break;
        default: throw new ArgumentException(spec.Id);
        }
        if(!small&&v>=2&&spec.Id is "capture" or "save" or "bridge"){
            // Добавляем отвлекающую пару у края.
            Put(0,8,Side);Put(0,9,Enemy);
        }
        if(!small||v!=0){
            Put(1,1+v%2,Side);Put(2,1+v%2,Enemy);
            if(v>=4)Put(b.W-1,1+v%6,Side);
        }
    }
    public Board Replay(IEnumerable<P> moves){
        var b=Start.Copy();
        foreach(var p in moves) if(!b.Play(p))throw new InvalidDataException("Позиция повреждена");
        return b;
    }
    static bool Connected(Board b,P from,P to,int c){
        if(b.Active(from)!=c||b.Active(to)!=c)return false;
        HashSet<P> seen=[from];Queue<P> queue=new();queue.Enqueue(from);
        while(queue.TryDequeue(out var p)){
            if(p==to)return true;
            foreach(var d in Board.Dir)if(b.Active(p+d)==c&&seen.Add(p+d))queue.Enqueue(p+d);
        }
        return false;
    }
    static IEnumerable<P> Wins(Board b,int c,CancellationToken ct=default)=>
        Tactics.Candidates(b,c,ct).Where(p=>Tactics.Gain(b,p,c)>0);
    public static bool Fork(Board b,P p,CancellationToken ct=default){
        var d=b.Copy();if(!d.Play(p)||d.Active(p)==0||Wins(d,b.Turn,ct).Take(2).Count()<2)return false;
        return Tactics.Try(b,p,"fork",1,ct).Success;
    }
    public static bool CanFork(Board b,CancellationToken ct){
        // Первая точка может иметь только одного соседа.
        return b.Stones.Keys.Where(p=>b.Active(p)==b.Turn).SelectMany(p=>Board.Dir.Select(d=>p+d))
            .Distinct().Where(b.Legal).Any(p=>Fork(b,p,ct));
    }
    public int Balance(Board b,P p){
        var d=b.Copy(Side);d.Play(p);
        int delta=d.Score(Side)-d.Score(Enemy);
        return delta-Tactics.Candidates(d,Enemy).Select(q=>Tactics.Gain(d,q,Enemy)).DefaultIfEmpty().Max();
    }
    public Outcome Judge(Board before,P p,CancellationToken ct=default){
        var b=before.Copy();
        if(before.Turn!=Side||!b.Play(p)||b.Active(p)!=Side)return Outcome.Miss;
        int gain=b.Score(Side)-before.Score(Side);
        bool safe()=>Tactics.Win(b,Enemy,ct)==null;
        if(before.Moves.Count>0 && Task is "fork" or "trap" or "sacrifice" or "chase"){
            if(gain>0 && (Task!="sacrifice"||b.Score(Enemy)>0&&b.Score(Side)>b.Score(Enemy)))return Outcome.Success;
            if(Task!="chase")return Outcome.Miss;
        }
        if(Task=="chase"){
            var gaps=Wins(b,Side,ct).ToArray();
            if(gaps.Length==0)return Outcome.Miss;
            if(gaps.Length>1)return Fork(before,p,ct)?Outcome.Continue:Outcome.Miss;
            var after=b.Copy();after.Play(gaps[0]);
            if(Tactics.Win(after,Side,ct)!=null)return Outcome.Continue;
            // После единственной защиты должна остаться новая ступенька.
            foreach(var d in Board.Dir){
                var q=gaps[0]+d;if(!after.Legal(q))continue;
                var step=after.Copy();step.Play(q);
                if(Wins(step,Side,ct).Any())return Outcome.Continue;
            }
            return Outcome.Miss;
        }
        bool ok=Task switch{
            "take" or "front"=>gain>=Count,
            "save" or "hold"=>safe(),
            "retake"=>gain>0&&b.Score(Enemy)<before.Score(Enemy),
            "threat"=>Tactics.Win(b,Side,ct)!=null,
            "link"=>Connected(b,Target,Other,Side),
            "cut"=>!b.LegalMoves().Any(q=>{var t=b.Copy();t.Play(q);return Connected(t,Target,Other,Enemy);}),
            "fork"=>Fork(before,p,ct),
            "block"=>!CanFork(b,ct),
            "run"=>Connected(b,Target,Other,Side)&&safe(),
            "counter"=>gain>0&&Balance(before,p)>0,
            "avoid" or "stop" or "detect"=>safe(),
            "trade"=>Balance(before,p)>=Best,
            "protect"=>b.Active(Target)==Side&&!Wins(b,Enemy,ct).Any(q=>{var t=b.Copy();t.Play(q);return t.Active(Target)==0;}),
            "sacrifice" or "trap"=>Wins(b,Side,ct).Any(q=>Tactics.Gain(b,q,Side)>= (Task=="trap"?1:2)),
            _=>false
        };
        return !ok?Outcome.Miss:Task is "fork" or "trap" or "sacrifice"?Outcome.Continue:Outcome.Success;
    }
    public Outcome AfterReply(Board b,CancellationToken ct=default){
        if(Task=="sacrifice"&&b.Score(Enemy)==0)return Outcome.Declined;
        if(Task is "trap" or "sacrifice" && Tactics.Win(b,Side,ct)==null)return Outcome.Declined;
        return Outcome.Continue;
    }
    public P Suggest(Board b,CancellationToken ct=default){
        if(b.Moves.Count==0)return Sample;
        if(Tactics.Win(b,Side,ct) is P win)return win;
        return b.LegalMoves().OrderBy(p=>Math.Abs(p.Y-Sample.Y)).First(p=>Judge(b,p,ct)!=Outcome.Miss);
    }
    public List<P> Demo(CancellationToken ct=default){
        var b=Start.Copy();
        while(b.Moves.Count<12){
            var p=Suggest(b,ct);var result=Judge(b,p,ct);b.Play(p);
            if(result!=Outcome.Continue)break;
            var response=Task switch{
                "sacrifice"=>Other,"trap"=>b.LegalMoves().First(q=>Tactics.Gain(b,q,Side)==0),
                _=>Tactics.Win(b,Side,ct)!.Value};
            b.Play(response);
        }
        return b.Moves;
    }
}
