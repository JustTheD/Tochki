namespace Dots;
public static class Thematic
{
    // Только для свободного боя. Сравнение внутри одной группы по захвату,
    // защите и близости к соседям. Обычный выбор Rival не изменяется.
    public static P? Choose(Rival rival,Board b,int seed,string? theme,CancellationToken ct){
        var choice=rival.Choose(b,seed,ct);
        if(choice is not P original||theme==null||b.Stones.Count>150)return choice;
        int c=b.Turn;
        var topic=theme.Split('.')[0];
        bool reverse=theme.EndsWith(".reverse");
        int Near(P p)=>Board.Dir.Count(d=>b.Active(p+d)!=0);
        var gain=Tactics.Gain(b,original,c);var block=Tactics.Gain(b,original,3-c);
        int Fit(P p){
            var d=b.Copy();d.Play(p);
            if(d.Active(p)==0)return -1;
            int side=reverse?3-c:c;
            int own=Board.Dir.Count(k=>b.Active(p+k)==side);
            int other=Near(p)-own;
            int threats=Tactics.Candidates(d,c,ct).Where(q=>Tactics.Gain(d,q,c)>0).Take(2).Count();
            return topic switch{
                "bridge"=>own*2-other,"save" or "escape"=>own+other*2,
                "fork" or "antifork"=>threats*6+own,
                "ladder"=>other*2+own,
                "fronts"=>b.Moves.Count==0?0:Math.Abs(b.Moves[^1].X-p.X)+Math.Abs(b.Moves[^1].Y-p.Y),
                "recapture"=>b.Zones.Count(z=>z.Path.Any(q=>Board.Dir.Any(k=>p+k==q)))*4+own,
                "counter" or "trade"=>threats*3+other,"sacrifice" or "trap"=>other*2+threats,
                _=>threats*4+other};
        }
        return new[]{original}.Concat(b.Stones.Keys.SelectMany(p=>Board.Dir.Select(k=>p+k)).Distinct()
            .Where(p=>b.Legal(p)&&Math.Abs(Near(p)-Near(original))<=1&&Tactics.Gain(b,p,c)==gain&&Tactics.Gain(b,p,3-c)==block)
            .Take(6)).MaxBy(Fit);
    }
}