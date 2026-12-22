namespace Tochki;

public partial class Shell
{
    void Setup()
    {
        Page("Семейная партия", Menu);
        Label("Размер поля", 60, 113, 655, 72, 41);
        Label("Пример позиции", 740, 120, 223, 60, 20, Muted, true);
        Label("Выбери поле", 993, 117, 395, 67, 29);
        (int w, int h, string name)[] sizes = [(16, 12, "Учебное"), (32, 24, "Среднее"), (59, 42, "Лист А4"), (80, 60, "Большое"), (F.W, F.H, "Свой размер")];
        int pick = Array.FindIndex(sizes, s => s.w == F.W && s.h == F.H);
        int w = F.W, h = F.H;
        var left = Put(new Canvas(), 54, 200, 900, 660);
        var tx = Input("Ширина", w.ToString(), 992, 638, 164, 3);
        var ty = Input("Высота", h.ToString(), 1218, 638, 164, 3);
        var cross = Label("×", 1156, 640, 62, 54, 30, Muted, true);
        var tip = Label("", 992, 698, 390, 88, 19, Muted, false, null, true);
        var start = MainBtn("Начать партию", 989, 801, 395, () => StartGame(w, h, -1));
        Button? resume = null;
        Button[] rows = new Button[5];
        void Preview()
        {
            left.Children.Clear();
            if (pick == 4)
            {
                if (!int.TryParse(tx.Text, out w) || !int.TryParse(ty.Text, out h) || w is < 4 or > 200 || h is < 4 or > 200)
                {
                    tip.Text = "Введи целые числа от 4 до 200"; start.IsEnabled = false; return;
                }
            }
            else { w = sizes[pick].w; h = sizes[pick].h; }
            start.IsEnabled = true; tip.Text = $"{w} × {h} клеток   •   {w + 1} × {h + 1} узлов\nКолесо меняет масштаб. Правая кнопка перемещает поле.";
            Board b = new(w, h); P mid = new(w / 2, h / 2);
            foreach (var d in new P[] { new(0, 0), new(-1, 0), new(0, 1), new(1, -1), new(2, 0), new(0, -1), new(1, 1), new(-1, 2) }) b.Stones[mid + d] = 1 + b.Stones.Count % 2;
            Card(0, 0, 900, 660, parent: left); Put(new Paper(b, 900, 660), 0, 0, 900, 660, left);
        }
        void Choose(int n)
        {
            pick = n; if (resume != null) resume.Visibility = n == 4 ? Visibility.Hidden : Visibility.Visible;
            for (int i = 0; i < 5; i++)
            {
                rows[i].Content = (i == n ? "◉   " : "○   ") + sizes[i].name + (i == 4 ? "" : $"       {sizes[i].w} × {sizes[i].h}");
                rows[i].BorderBrush = C(i == n ? Blue : "#C5D8ED"); rows[i].BorderThickness = new(2);
                rows[i].Background = C(i == n ? "#DFEDFF" : White);
            }
            tx.Visibility = ty.Visibility = ((Border)cross.Parent).Visibility = n == 4 ? Visibility.Visible : Visibility.Hidden;
            foreach (var border in screen.Children.OfType<Border>().Where(t => Canvas.GetTop(t) == 638)) border.Visibility = tx.Visibility;
            Preview();
        }
        for (int i = 0; i < 5; i++)
        {
            int n = i; rows[i] = Btn(sizes[i].name, 990, 201 + i * 86, 392, 70, () => Choose(n), White, Ink, 22);
        }
        tx.TextChanged += (_, _) => Preview(); ty.TextChanged += (_, _) => Preview(); Choose(pick);
        var active = F.Games.FirstOrDefault(g => !g.Done && g.Bot < 0 && Pick.Contains(g.Red.Id) && Pick.Contains(g.Blue.Id));
        if (active != null) { resume = Btn("Продолжить • ход " + (active.Moves.Count + 1), 990, 640, 392, 55, () => Open(active.Id)); Choose(pick); }
    }
    async void StartGame(int w, int h, int bot, string? red = null, string? blue = null, Rival? rival = null,string? theme=null,bool? strategy=null)
    {
        string id = "";
        if (await Save(f => {var game = f.New(red ?? Pick[0], blue ?? (rival == null && bot < 0 ? Pick[1] : "bot"), w, h, bot, rival);game.Theme=theme;if(strategy.HasValue)game.Strategic=strategy.Value;id=game.Id;})) Open(id);
    }
    void Camera(Paper view)
    {
        Btn("Всё поле", 54, 817, 168, 53, view.Fit);
        Btn("Вернуть вид", 234, 817, 190, 53, view.Back);
        Btn("−", 436, 817, 58, 53, () => view.Zoom(new(view.Width / 2, view.Height / 2), -1));
        Btn("+", 504, 817, 58, 53, () => view.Zoom(new(view.Width / 2, view.Height / 2), 1));
        Btn("Карта", 572, 817, 110, 53, view.ToggleMap);
        var notice = Label($"{view.B.W} × {view.B.H}   •   ПКМ — сдвиг", 688, 817, 273, 53, 17, Muted, true);
        view.Notice = s => notice.Text = s;
    }
    async void Open(string id)
    {
        var m = F.Game(id);
        var rival = m.Opponent();
        if (m.Bot != -1 && rival == null) { Replay(id,m.Moves.Count); return; }
        Page(rival == null ? "Семейная партия" : "Тренировка  •  " + m.BlueLabel(), Menu);
        var ct = life.Token;
        Board b;
        try { b = await Task.Run(() => m.Replay(null, ct), ct); } catch (OperationCanceledException) { return; }
        if (ct.IsCancellationRequested) return;
        Card(45, 120, 920, 676);
        var view = Put(new Paper(b, 920, 676, false) { Calm = F.Calm }, 45, 120, 920, 676);
        Camera(view);
        var right = Put(new Canvas(), 995, 114, 402, 760);
        bool busy = false;
        Danger? danger=null;
        var alerts=new Alerts{Last=m.AlertKey};
        bool entered=true;
        string? comment=null;
        var owner=F.Who(m.Red.Id);
        if(rival!=null)Btn("Звук",942,15,175,55,()=>AudioPanel(()=>Open(id),rival));
        async void Play(P p)
        {
            if (busy || view.Animating || m.Done || ct.IsCancellationRequested) return;
            var next = b.Copy();
            if (!next.Play(p)) return;
            busy = true;
            Sound.Stop();
            if(rival!=null&&next.Turn==2){
                comment=null;
                if(owner.Audio.Mode==2&&owner.Audio.Praise){
                    using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);
                    limit.CancelAfter(110);
                    try{comment=await Task.Run(()=>Danger.PlayerEvent(b,next,danger,limit.Token),limit.Token);}
                    catch(OperationCanceledException){}
                }
                if(ct.IsCancellationRequested)return;
                if(danger!=null&&(!next.Legal(danger.Move)||danger.Victims.Any(q=>next.Active(q)!=1)))alerts.Last=null;
            }
            Observation? observation=null;
            if(b.Turn==1||rival==null){
                using var review=CancellationTokenSource.CreateLinkedTokenSource(ct);
                review.CancelAfter(450);
                bool assisted=danger?.CanSave==true;
                try{observation=await Task.Run(()=>Coach.Observe(m,b,next,assisted,review.Token),review.Token);}
                catch(OperationCanceledException){}
                if(ct.IsCancellationRequested)return;
            }
            if (await Save(f => {var game=f.Game(id);game.AlertKey=alerts.Last;f.Commit(game, next,observation:observation);}))
            {
                danger=null;Pencil(b,next,b.Turn==2&&rival!=null,ct);
                b = next; m = F.Game(id); view.Show(b); Sound.Stop();entered=false;busy=false; Draw();
            }
            else if (m.Bot >= 0 && b.Turn == 2)
            {
                right.Children.Clear();
                MainBtn("Повторить ход робота", 0, 200, 400, () => Play(p), right);
            }
            busy = false;
        }
        void Draw()
        {
            right.Children.Clear();
            bool bot = m.Bot >= 0 && b.Turn == 2 && !m.Done;
            view.Click = m.Done || bot ? null : Play;
            Label(m.Done ? "Результат" : "Ход " + (b.Moves.Count + 1), 4, 0, 265, 68, 34, Ink, false, right);
            Label("Без таймера", 250, 6, 150, 56, 18, Muted, true, right);
            for (int c = 1; c <= 2; c++)
            {
                int y = 84 + (c - 1) * 164; var s = m.Side(c); var color = c == 1 ? Red : Blue;
                Card(0, y, 400, 141, White, !m.Done && c == b.Turn ? color : null, right);
                Face(s.Face, 12, y + 11, 116, right, s.Style);
                Label(s.Name, 144, y + 20, 183, 55, s.Name.Length > 10 ? 19 : 27, Ink, false, right);
                Label(c == 1 ? "●  Красные" : "●  Синие", 144, y + 68, 175, 48, 21, color, false, right);
                Label(b.Score(c).ToString(), 320, y + 18, 75, 100, b.Score(c) > 99 ? 27 : 44, Ink, true, right);
            }
            Card(0, 430, 400, 144, parent: right);
            Label(m.Done ? m.Result : bot ? "Робот думает…" : "Ходит " + m.Side(b.Turn).Name, 23, 438, 360, 61, 24, m.Done ? Green : b.Turn == 1 ? Red : Blue, false, right);
            string last = b.Moves.Count == 0 ? "Поставь точку на пересечение." : "Последний ход  " + b.Moves[^1];
            if (b.Moves.Count > 0 && b.Zones.LastOrDefault() is Zone z && (z.Path.Contains(b.Moves[^1]) || z.Inside.Contains(b.Moves[^1])))
                last = (z.Side == 1 ? "Красные" : "Синие") + " • захват +" + z.Taken;
            var info = Label(last, 23, 493, 356, 68, 20, Muted, false, right, true);
            Btn(m.Done ? "Разбор партии" : "История ходов", 0, 602, 400, 64, () => Replay(id, b.Moves.Count), Pale, Blue, 23, right);
            if (m.Done) MainBtn("Реванш", 0, 692, 400, () => StartGame(m.W, m.H, m.Bot, m.Red.Id, m.Blue.Id, rival,m.Theme,m.Strategic), right);
            else Btn("Завершить партию", 0, 690, 400, 62, async () =>
            {
                if (bot || busy || view.Animating) return;
                foreach (var s in m.Bot < 0 ? new[] { m.Red, m.Blue } : new[] { m.Red })
                    if (MessageBox.Show(s.Name + ", завершить партию?", s == m.Red ? "Красные" : "Синие", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                if (await Save(f => f.Commit(f.Game(id), b, true))) { m = F.Game(id); Draw(); }
            }, "#EDF4FA", Blue, 22, right);
            if(m.Done&&rival!=null){
                SayEvent("result",info,true);
                if(m.Theme!=null)Btn("К приёму",710,15,211,55,()=>{
                    optionsOwner=Me.Id;selectedTopic=Array.FindIndex(Topic.All,t=>t.Id==m.Theme.Split('.')[0]);
                    reverse=m.Theme.EndsWith(".reverse");mode=1;Topics();
                });
            }
            if (bot) {
                if(comment=="fork.against"){SayEvent(comment,info,false);comment=null;}
                Think();
            }
            else if(rival!=null&&!m.Done){
                if(owner.Warn(rival))Warn(b,info);
                else if(comment!=null)SayEvent(comment,info,false);
            }
        }
        void SayEvent(string category,TextBlock info,bool important){
            if(!important&&(!owner.Audio.Praise||owner.Audio.Mode!=2||!Rotation.Allow(Environment.TickCount64,false)))return;
            string key=Rotation.Pick(category);
            info.Text=Sound.Index[key].Text;info.FontSize=17;
            Speak(key,important:important,praise:!important);
            Btn("↻",349,438,45,46,()=>Speak(key,true),White,Blue,22,right);
        }
        async void Warn(Board position, TextBlock info)
        {
            try
            {
                using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);
                limit.CancelAfter(350);
                var threat=await Task.Run(()=>Danger.Find(position,limit.Token),limit.Token);
                if(ct.IsCancellationRequested||busy||b!=position||m.Done)return;
                danger=threat;
                bool fresh=alerts.Update(threat);
                if(threat?.CanSave==true){
                    info.Text="Угроза захвата • проверь "+threat.Move;
                    if(fresh&&!entered||owner.Audio.Mode==3){ 
                        if(fresh&&!entered&&owner.Audio.Mode is 1 or 2)PlayEffect("alert");
                        if(owner.Audio.Alerts&&owner.Audio.Robot&&owner.Audio.Mode!=0){
                            string key=Rotation.Pick(threat.Victims.Length>1?"threat.group":"threat.single");
                            Speak(key,important:true);
                            info.FontSize=16;
                            info.Text+="\n"+Sound.Index[key].Text;
                            Btn("↻",349,438,45,46,()=>Speak(key,true),White,Blue,22,right);
                        }
                    }
                }else if(comment!=null)SayEvent(comment,info,false);
            }
            catch (OperationCanceledException) { }
        }
        async void Think()
        {
            try
            {
                var position = b;
                await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
                ct.ThrowIfCancellationRequested();
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
                limit.CancelAfter(2200);
                P? p;
                try { p = await Task.Run(() => m.Strategic&&rival!.Number>=8?Strategy.Search(position,rival.Number,limit.Token).Move:Thematic.Choose(rival!,position,position.Moves.Count+17,m.Theme,limit.Token), limit.Token); }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    p = await Task.Run(() => Rival.Nearby(position, ct), ct);
                }
                while (view.Animating) await Task.Delay(20, ct);
                if (!ct.IsCancellationRequested && b == position && !m.Done && p is P q && b.Legal(q)) Play(q);
            }
            catch (OperationCanceledException) { }
        }
        Draw();
    }
}



