namespace Dots;

public record Line(P Move,P? Reply,int Delta);
public record Decision(P? Move,int Depth,bool Selective,bool Interrupted,int Delta);
public static class Strategy
{
    static int Net(Board b,int side)=>b.Score(side)-b.Score(3-side);
    // В разборе сравниваем по всем ответам, включая вход в домик.
    public static Line Evaluate(Board b,P move,CancellationToken ct=default)
    {
        int c=b.Turn;
        var d=b.Copy();
        if(!d.Play(move))throw new ArgumentException(nameof(move));
        int worst=int.MaxValue;
        P? reply=null;
        foreach(var q in d.LegalMoves()){
            ct.ThrowIfCancellationRequested();
            var e=d.Copy();e.Play(q);
            int value=Net(e,c);
            if(value<worst || value==worst && q==TacticsBlock()){
                worst=value;reply=q;
            }
            P? TacticsBlock()=>b.Legal(q)&&Board.Dir.Count(v=>b.Active(q+v)==c)>=2&&Tactics.Gain(b,q,c)>0?q:null;
        }
        return new(move,reply,(reply==null?Net(d,c):worst)-Net(b,c));
    }
    public static (Line Actual,Line Other)? Compare(Board b,P actual,CancellationToken ct)
    {
        var a=Evaluate(b,actual,ct);
        var best=a;Line? alternative=null;
        foreach(var p in Urgent(b,ct).Keys.Where(p=>p!=actual)){
            var line=Evaluate(b,p,ct);
            if(line.Delta>best.Delta)best=line;
            if(line.Delta<a.Delta&&alternative==null)alternative=line;
        }
        if(best!=a)return (a,best);
        return alternative==null?null:(a,alternative);
    }
    static Dictionary<P,int> Urgent(Board b,CancellationToken ct)
    {
        Dictionary<P,int> hot=[];
        foreach(int side in new[]{b.Turn,3-b.Turn}){
            int before=Net(b,side);
            foreach(var p in Tactics.Candidates(b,side,ct)){
                ct.ThrowIfCancellationRequested();
                var d=b.Copy(side);d.Play(p);
                int gain=Net(d,side)-before;
                if(gain>0)hot[p]=hot.GetValueOrDefault(p)+gain*4+(side==b.Turn?1:0);
            }
        }
        return hot;
    }
    public static Decision Search(Board board,int level,CancellationToken cancel=default,int milliseconds=2030)
    {
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(milliseconds);
        var ct=limit.Token;
        int target=level==8?2:level==9?3:5;
        int side=board.Turn,baseline=Net(board,side);
        var fallback=board.LegalMoves().Select(p=>(P?)p).FirstOrDefault();
        Decision complete=new(fallback,0,true,true,0);
        if(fallback==null)return new(null,0,false,false,0);
        bool selective=false;
        int horizon=0;
        IEnumerable<P> Order(Board b,bool root){
            var hot=Urgent(b,ct);
            // Учитываем обе стороны по всему полю до ограничения ширины.
            var forced=hot.OrderByDescending(x=>x.Value).Select(x=>x.Key).ToArray();
            if(root&&complete.Depth==0&&forced.Length>0)complete=complete with{Move=forced[0]};
            var center=b.Moves.LastOrDefault(new P(b.W/2,b.H/2));
            int Rank(P p){
                ct.ThrowIfCancellationRequested();
                int own=0,enemy=0;
                foreach(var v in Board.Dir){
                    int c=b.Active(p+v);
                    if(c==b.Turn)own++;else if(c!=0)enemy++;
                }
                return 1000*(own*enemy+own+enemy)-Math.Abs(center.X-p.X)-Math.Abs(center.Y-p.Y);
            }
            int width=horizon<=2?24:horizon==3?14:7;
            bool full=board.Free<=(horizon<=2?230:horizon==3?32:14);
            IEnumerable<P> rest;
            if(full)rest=b.LegalMoves();
            else{
                selective=true;
                rest=b.Stones.Keys.SelectMany(p=>Board.Dir.Select(v=>p+v)).Where(b.Legal).Distinct()
                    .Concat(b.LegalMoves().Take(1));
                if(b.Stones.Count==0)rest=[center];
            }
            var ordered=rest.Where(p=>!hot.ContainsKey(p)).OrderByDescending(Rank);
            return forced.Concat(full?ordered:ordered.Take(width)).Distinct();
        }
        int Visit(Board b,int remaining,int alpha,int beta,out P? move){
            ct.ThrowIfCancellationRequested();
            move=null;
            if(remaining==0||b.Free==0)return Net(b,side)-baseline;
            bool max=b.Turn==side;
            int value=max?int.MinValue:int.MaxValue;
            foreach(var q in Order(b,remaining==horizon)){
                ct.ThrowIfCancellationRequested();
                var next=b.Copy();next.Play(q);
                int score=Visit(next,remaining-1,alpha,beta,out _);
                if(max?score>value:score<value){value=score;move=q;}
                if(max)alpha=Math.Max(alpha,value);else beta=Math.Min(beta,value);
                if(alpha>=beta)break;
            }
            return value;
        }
        try{
            for(horizon=2;horizon<=target;horizon++){
                selective=false;
                int value=Visit(board,horizon,int.MinValue,int.MaxValue,out var p);
                complete=new(p,horizon,selective,false,value);
                if(horizon>=board.Free)break;
            }
        }catch(OperationCanceledException){return complete with{Interrupted=true};}
        return complete;
    }
}
