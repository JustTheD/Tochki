using Dots;
using System.Diagnostics;
static class Arena
{
    static Board Start(int seed,int free){
        var b=new Board(4,4);
        Random random=new(seed);
        if(seed<0){
            var mid=new P(2,2);
            b.Stones[mid]=1;
            foreach(int i in new[]{0,2,4})b.Stones[mid+Board.Dir[i]]=2;
            b.Turn=2;b.Play(new(2,1));
            var ring=b.LegalMoves().Where(p=>Math.Abs(p.X-2)+Math.Abs(p.Y-2)==2).ToArray();
            foreach(var p in ring.Where(p=>p!=ring[-seed-1]))b.Stones[p]=1;
            foreach(var p in b.LegalMoves().Where(p=>!ring.Contains(p)).OrderBy(_=>random.Next()).Take(7))b.Stones[p]=random.Next(1,3);
            return b;
        }
        while(b.Free>free){
            var moves=b.LegalMoves().ToArray();
            b.Play(moves[random.Next(moves.Length)]);
        }
        return b;
    }
    static int Net(Board b,int c)=>b.Score(c)-b.Score(3-c);
    static Board After(Board b,P p){var d=b.Copy();d.Play(p);return d;}
    // Независимое дерево без отсечений, ограничений по кандидатам и эвристик.
    static Dictionary<P,int> Oracle(Board b,int depth){
        return b.LegalMoves().ToDictionary(p=>p,p=>{
            var d=After(b,p);
            return depth==1||d.Free==0?Net(d,b.Turn):-Oracle(d,depth-1).Values.Max();
        });
    }
    static IEnumerable<string> Motifs(Board b){
        int c=b.Turn;
        var enemy=b.Copy(3-c);
        P[] Wins(Board a)=>a.LegalMoves().Where(p=>After(a,p).Score(a.Turn)>a.Score(a.Turn)).ToArray();
        var own=Wins(b);var threats=Wins(enemy);
        if(own.Length>0&&threats.Length>0)yield return "Размен";
        if(threats.Length==1&&own.Length==0&&Wins(After(b,threats[0])).Length==0)yield return "Защита";
        if(own.Any(p=>After(b,p).Score(3-c)<b.Score(3-c)))yield return "Перезахват";
        if(own.Any(p=>own.Any(q=>After(b,p).Score(c)!=After(b,q).Score(c)&&Math.Abs(p.X-q.X)+Math.Abs(p.Y-q.Y)>=3)))yield return "Два фронта";
        bool Fork(Board a)=>a.LegalMoves().Any(p=>Drill.Fork(a,p));
        if(own.Length==0&&Fork(b))yield return "Вилка";
        if(threats.Length==0&&Fork(enemy)&&b.LegalMoves().Any(p=>!Fork(After(b,p))))yield return "Против вилки";
        if(own.Length==0||threats.Length==0)yield break;
        var scores=Oracle(b,5);
        var best=scores.Keys.Where(p=>scores[p]==scores.Values.Max()).ToArray();
        if(best.Length==1&&!own.Contains(best[0])&&own.All(p=>scores[p]<Net(b,c))){
            yield return "Отказ от жертвы";
            if(own.Any(p=>Wins(After(b,p)).Length>0))yield return "Ловушка";
        }
    }
    static void Control(){
        Dictionary<string,List<int>> sets=[];
        for(int i=-6;i<300000;i++){
            if(i==0)i=44000;
            var b=Start(i,6);
            if(b.Free!=6)continue;
            if(i<0&&!Motifs(b).Contains("Перезахват"))throw new Exception("retake");
            foreach(var m in i<0?new[]{"Перезахват"}:Motifs(b)){
                if(!sets.ContainsKey(m))sets[m]=[];
                if(sets[m].Count<6){sets[m].Add(i);break;}
            }
            if(sets.Count==8&&sets.Values.All(x=>x.Count==6))break;
        }
        Console.WriteLine("| Мотив | Seed | К8 / С8 | К9 / С9 | К10 / С10 |\n|---|---|---|---|---|");
        foreach(var (name,seeds) in sets){
            Console.Write($"| {name} | {string.Join(", ",seeds)} |");
            foreach(int n in new[]{8,9,10}){
                int old=0,current=0;
                foreach(int seed in seeds){
                    var b=Start(seed,6);int depth=n==8?2:n==9?3:5;
                    var oracle=Oracle(b,depth);
                    var answer=Strategy.Search(b,n);
                    if(answer.Depth!=depth||answer.Selective)throw new Exception("incomplete");
                    if(oracle[Rival.All[n-1].Choose(b,seed)!.Value]==oracle.Values.Max())old++;
                    if(oracle[answer.Move!.Value]==oracle.Values.Max())current++;
                }
                Console.Write($" {old} / {current} |");
            }
            Console.WriteLine();
        }
    }
    static void Matches(int w=4,int h=4){
        Board Opening(int seed){
            if(w==4)return Start(seed,9);
            var b=new Board(w,h);
            // Эндшпили со свободными узлами в двух участках и сплошными полосами вне участков.
            int y=3+(seed-7300)/5,x=2+(seed-7300)%5;
            P[] holes=[new(x,y),new(w-x,y),new(x+1,y+1),new(w-x-1,y-1),new(x,y+2),new(w-x,y-2)];
            foreach(var p in b.LegalMoves().Except(holes).ToArray())
                b.Stones[p]=1+p.Y%2;
            return b;
        }
        Console.WriteLine($"Поле {w} × {h}");
        Console.WriteLine("| Пара | Победы | Ничьи | Поражения | Обрывы | Лимиты |\n|---|---|---|---|---|---|");
        foreach(var (a,z) in new[]{(8,-8),(9,-9),(10,-10),(9,8),(10,9)}){
            int[] counts=new int[5];
            Parallel.For(0,40,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{
                var b=Opening(7300+i/2);
                while(b.Free>0){
                    int level=b.Turn==i%2+1?a:z;
                    P? p;
                    if(level<0)p=Rival.All[-level-1].Choose(b,7300+i/2+b.Moves.Count);
                    else{
                        var result=Strategy.Search(b,level);
                        if(result.Interrupted)Interlocked.Increment(ref counts[4]);
                        p=result.Move;
                    }
                    if(p==null||!b.Play(p.Value))break;
                }
                Interlocked.Increment(ref counts[b.Free>0?3:1-Math.Sign(Net(b,i%2+1))]);
            });
            Console.WriteLine($"| С{a} / {(z<0?"К":"С")}{Math.Abs(z)} | {string.Join(" | ",counts)} |");
        }
    }
    static void Speed(bool broad){
        Console.WriteLine("| Поле | Заполнение | Стиль | мс медиана / p95 / max | min глубина | Тайм-аут / резерв |\n|---|---|---|---|---|---|");
        foreach(var (w,h) in new[]{(16,12),(59,42),(200,200)})
        foreach(int mode in broad?new[]{3}:new[]{0,1,2}){
            var b=new Board(w,h);
            if(mode==3){
                foreach(var p in b.LegalMoves().Where(p=>p.Y<=h*2/3).ToArray())b.Stones[p]=1+p.Y%2;
            }else if(mode==2){
                foreach(var p in b.LegalMoves().Skip(4).ToArray())b.Stones[p]=1+p.Y%2;
            }else if(mode==1){
                for(int y=1;y<=12;y++)for(int x=1;x<=14;x++)
                    if((x+3*y)%4!=0)b.Play(new(x+w/2-7,y+h/2-6));
            }else for(int j=0;j<20;j++)b.Play(new(3+j%5*2,3+j/5*2));
            foreach(int n in new[]{-8,8,-9,9,-10,10}){
                int min=6,timeouts=0,reserve=0;
                List<double> samples=[];
                for(int i=0;i<20;i++){
                    var sw=Stopwatch.StartNew();
                    P? p;
                    if(n<0){
                        using var ct=new CancellationTokenSource(2200);
                        try{p=Rival.All[-n-1].Choose(b,101+i,ct.Token);}
                        catch(OperationCanceledException){timeouts++;reserve++;p=Rival.Nearby(b,default);}
                    }else{
                        var r=Strategy.Search(b,n);
                        min=Math.Min(min,r.Depth);
                        if(r.Interrupted)timeouts++;
                        if(r.Depth==0)reserve++;
                        p=r.Move;
                    }
                    samples.Add(sw.Elapsed.TotalMilliseconds);
                    if(!b.Legal(p!.Value))throw new Exception("illegal");
                }
                samples.Sort();
                Console.WriteLine($"| {w} × {h} | {b.Stones.Count} | {(n<0?"К":"С")}{Math.Abs(n)} | {samples[9]:F1} / {samples[18]:F1} / {samples[19]:F1} | {(n<0?"—":min)} | {timeouts} / {reserve} |");
            }
        }
    }
    public static void Run(string[] args){
        if(args.Contains("time"))Speed(args.Contains("dense"));
        else if(args.Contains("control"))Control();
        else if(args.Contains("large")){Matches(16,12);Matches(59,42);}
        else Matches();
    }
}

