using Dots;
using System.Windows;
using System.Windows.Input;
using Tochki;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using Microsoft.Data.Sqlite;

partial class Run
{
    static async Task Training()
    {
        var db = new Store(file("data"));
        var family = db.Load();
        db.Change(family, f =>
        {
            f.People.Add(new("a", "Звезда", 2)); f.People.Add(new("b", "Кедр", 0));
            foreach (int i in new[] { 0, 1, 2 })
            {
                var m = f.New("a", "bot", new[] { 16, 59, 200 }[i], new[] { 12, 42, 200 }[i], i);
                var b = m.Replay();
                foreach (var p in new P[] { new(4, 4), new(3, 4), new(0, 0), new(4, 3), new(0, 1), new(5, 4) })
                { Check(b.Play(p), "legacy"); f.Commit(m, b); }
            }
        });
        using (var sql = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file("data/family.sqlite"), Pooling = false }.ToString()))
        {
            sql.Open(); using var cmd = sql.CreateCommand();
            cmd.CommandText = "UPDATE library SET json=json_remove(json,'$.Games[0].BotFormat','$.Games[1].BotFormat','$.Games[2].BotFormat','$.People[0].TrainingId','$.People[1].TrainingId','$.People[0].Warnings','$.People[1].Warnings')";
            cmd.ExecuteNonQuery();
        }
        CheckBox Warn() => Find<CheckBox>().Single();
        async Task Enter(string player)
        {
            window = new Shell(); window.Show();
            await Press(player); await Press("Продолжить  →"); await Press("Тренировка");
        }
        async Task Toggle()
        {
            var peer = new CheckBoxAutomationPeer(Warn());
            ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)!).Toggle();
            await Until(() => panel.IsEnabled, "toggle");
        }
        await Enter("Звезда");
        await Press("Поле · 16 × 12");
        await Press("Лист А4"); await Press("Отмена");
        await Press("Поле · 16 × 12"); await Press("Свой размер");
        var fields = Find<TextBox>().Where(t=>t.IsVisible).ToArray();
        fields[0].Text="3"; fields[1].Text="201";
        Check(Button("Выбрать")==null && Button("Начать тренировку")==null,"invalid size or modal");
        fields[0].Text="37"; fields[1].Text="25";
        await Shot("TrainingSize"); await Press("Выбрать");
        await Press("Начать тренировку");
        await Until(()=>Find<Paper>().Length==1,"custom training");
        Check(BoardView.B.W==37 && BoardView.B.H==25,"custom size");
        await Press("Завершить партию"); await Press("Завершить");
        await Shot("Draw"); await Press("Реванш");
        await Until(()=>Find<Paper>().Length==1,"rematch");
        Check(BoardView.B.W==37 && BoardView.B.H==25,"rematch size");
        await Press("В меню"); await Press("Тренировка");
        Check(Has("3 · Следопыт") && Warn().IsChecked == false, "initial");
        var first = Button(Rival.All[0].Title)!;
        first.Focus();
        first.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(first), Environment.TickCount, Key.Down)
            { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Check(Button(Rival.All[5].Title)!.IsKeyboardFocused && Has("3 · Следопыт"), "keyboard focus");
        foreach (var level in Rival.All)
        {
            await Press(level.Title);
            Check(Has(level.Title) && Warn().IsChecked == (level.Number == 1) && !Find<Paper>().Any(), "selection");
            if (level.Number == 5) await Shot("Training");
        }
        await Press("8 · Средний"); await Toggle(); window.Close();
        await Enter("Кедр"); Check(Has("3 · Следопыт"), "independent");
        Check(Button("Поле · 16 × 12")!=null,"separate board settings");
        await Press("8 · Средний"); Check(Warn().IsChecked == false, "independent warnings");
        await Press("1 · Начальный"); await Toggle(); window.Close();
        await Enter("Звезда"); Check(Has("8 · Средний") && Warn().IsChecked == true, "restart");
        Check(Button("Поле · 37 × 25")!=null && db.Load().W==59,"size restart / family isolation");
        await Press("В меню");
        foreach (int n in new[] { 1, 8, 10 })
        {
            var level = Rival.All[n - 1];
            await Press("Разбор партий"); await Press("Звезда  0 : 0  " + level.Title+(level.Number>=8?" / Классика":""));
            await Until(() => Find<Paper>().Length == 1 && Has("Тренировка  •  " + level.Title+(level.Number>=8?" / Классика":"")), "legacy");
            if (n != 10) await Until(() => Has("Угроза захвата • проверь (4, 5)"), "warning");
            else Check(!Find<TextBlock>().Any(x => x.Text.StartsWith("Угроза захвата")), "silent");
            if (n == 1) await Shot("TrainingGame");
            var before = BoardView.B.Moves.ToArray();
            await Move(new(4, 5)); await Until(() => BoardView.B.Moves.Count == 8, "reply");
            Check(BoardView.B.Moves.Take(6).SequenceEqual(before), "legacy changed");
            await Press("В меню");
        }
        window.Close();
        await Enter("Кедр"); Check(Has("1 · Начальный") && Warn().IsChecked == false, "second restart");
        string current = "Поле · 16 × 12";
        foreach (var (name,w,h) in new[] {
            ("Среднее",32,24), ("Лист А4",59,42), ("Большое",80,60),
            ("Свой размер",4,4), ("Свой размер",200,200), ("Учебное",16,12) })
        {
            await Press(current); await Press(name);
            if(name=="Свой размер")
            {
                var inputs=Find<TextBox>().Where(t=>t.IsVisible).ToArray();
                inputs[0].Text=w.ToString(); inputs[1].Text=h.ToString();
            }
            await Press("Выбрать");
            current=$"Поле · {w} × {h}";
            Check(Button(current)!=null,"size label");
            await Press("Начать тренировку");
            await Until(()=>Find<Paper>().Length==1,"training board");
            Check(BoardView.B.W==w && BoardView.B.H==h,name);
            await Move(new(1,1));
            await Until(()=>BoardView.B.Moves.Count==2,"reply "+name);
            await Press("В меню"); await Press("Тренировка");
        }
        Check(db.Load().W==59 && db.Load().H==42,"family dimensions");
        window.Close();
        Console.WriteLine("Training profiles, warnings, legacy 0/1/2, A4, 200 OK");
    }
}
