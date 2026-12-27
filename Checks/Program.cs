using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using Dots;
using Tochki;
using NAudio.Wave;
using System.Text.Json;
using System.Security.Cryptography;

partial class Run
{
    static string root = Path.GetFullPath("artifacts");
    static string temp = "";
    static string file(string s) => Path.Combine(temp, s);
    static Shell window = null!;
    static Canvas panel => (Canvas)((Viewbox)window.Content).Child;
    static T[] Find<T>() where T : DependencyObject
    {
        IEnumerable<T> Walk(DependencyObject d)
        {
            if (d is T t) yield return t;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) foreach (var child in Walk(VisualTreeHelper.GetChild(d, i))) yield return child;
        }
        return Walk(panel).ToArray();
    }
    static void Check(bool v, string message) { if (!v) throw new Exception(message); }
    static Button? Button(string n) => Find<Button>().FirstOrDefault(b => b.IsVisible && b.IsEnabled && AutomationProperties.GetName(b) == n);
    static async Task Until(Func<bool> done, string msg, int ms = 5000)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            if (watch.ElapsedMilliseconds > ms) throw new Exception(msg + " / " + string.Join(" | ", Find<Button>().Select(AutomationProperties.GetName)));
            await Task.Delay(20);
        }
    }
    static async Task Press(string name)
    {
        await Until(() => Button(name) != null, name);
        var peer = new ButtonAutomationPeer(Button(name)!);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        await Task.Delay(28);
        await Until(() => panel.IsEnabled, "save");
    }
    static async Task Shot(string name)
    {
        await Task.Delay(90);
        window.UpdateLayout();
        foreach (var (w, h) in new[] { (1366, 768), (1920, 1080), (1440, 900) })
            foreach (var scale in new[] { 1.5, 1.25, 1.0 })
            {
                window.Width = w / scale; window.Height = h / scale;
                await Task.Delay(28); window.UpdateLayout();
                foreach (var item in Find<Button>().Where(b => b.IsVisible))
                {
                    var bounds = item.TransformToAncestor(window).TransformBounds(new Rect(item.RenderSize));
                    Check(bounds.Left >= -1 && bounds.Top >= -1 && bounds.Right <= window.ActualWidth + 1 && bounds.Bottom <= window.ActualHeight + 1, name + " cropped " + item.Content);
                }
            }
        var bitmap = new RenderTargetBitmap(1440, 900, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(panel);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
        using var f = File.Create(Path.Combine(root, "screens", name + ".png")); png.Save(f);
    }
    static Paper BoardView => Find<Paper>().Single();
    static async Task PlayRoute(Lesson lesson, bool guided)
    {
        if (lesson.Pairs == 0) return;
        var steps = lesson.Sequence!;
        for (int i = 0; i < steps.Length; i += 2)
        {
            var p = Lesson.Point(steps[i].At);
            Check(BoardView.B.Moves.Count == i && BoardView.Mark == (guided ? p : (P?)null), lesson.Name + " start");
            if (guided && lesson.Id == "school26" && i == 2)
            {
                await Move(new(0, 0)); await Press("Попробовать ещё");
                Check(BoardView.B.Moves.Count == i, "retry step");
                await Press("С начала"); await Press("Показать этот ход");
                await Until(() => BoardView.Click != null && BoardView.B.Moves.Count == i, "replay");
            }
            if (lesson.Id == "school26" && i == 2) await Shot(guided ? "Ladder-Guided" : "Ladder-Solo");
            await Move(p);
            await Until(() => BoardView.Click != null && BoardView.B.Moves.Count == i + 2, lesson.Name);
            Check(BoardView.B.Moves.Last() == Lesson.Point(steps[i+1].At), "red reply");
        }
        Check(BoardView.B.Stones.Count == lesson.Start().Stones.Count, "final step");
    }
    static async Task Move(P p)
    {
        await Until(() => Find<Paper>().Length == 1 && BoardView.Click != null && !BoardView.Animating && panel.IsEnabled, "Ход " + p);
        var view = BoardView;
        if (view.Step >= 12) Check(view.Hit(view.At(p)) == p, "Hit " + p);
        void KeyPress(Key key)
        {
            view.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(view), Environment.TickCount, key)
                { RoutedEvent = Keyboard.KeyDownEvent });
        }
        // Стрелки до края задают известное положение курсора даже после предыдущего хода.
        for (int i = 0; i < view.B.W; i++) KeyPress(Key.Left);
        for (int i = 0; i < view.B.H; i++) KeyPress(Key.Up);
        for (int i = 0; i < p.X; i++) KeyPress(Key.Right);
        for (int i = 0; i < p.Y; i++) KeyPress(Key.Down);
        KeyPress(Key.Enter); await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        await Task.Delay(28);
        await Until(() => panel.IsEnabled, "save");
    }
    static async Task Audio(Lesson[] lessons)
    {
        Voice voice = new(file("voice"));
        var ids = lessons.SelectMany(l => l.Solo == null ? new[] { l } : new[] { l, l.Solo }).SelectMany(l => new[] { l.Ask, l.Hint, l.Show, l.Error })
            .Concat("ladder.attack ladder.defend ladder.miss ladder.blocked fork.next fork.fail fork.win trap.show review.take review.save review.hint review.close review.block review.miss review.no hello try ok award.cup bot.warn err.house".Split());
        foreach (var id in ids.Concat(lessons.SelectMany(l => (l.Sequence ?? []).Select(s => s.Voice))).Concat("trade ladder.gap review.good review.actual review.choice review.loss review.protect review.hint.save review.hint.take".Split())) Check(voice.Index.ContainsKey(id), id);
        foreach (var clip in voice.Index.Values)
        {
            var path = file("voice/" + clip.File);
            using var wave = new WaveFileReader(path);
            Check(wave.WaveFormat.SampleRate == 24000 && wave.WaveFormat.Channels == 1 && wave.WaveFormat.BitsPerSample == 16 && wave.TotalTime.TotalMilliseconds >= 250, path);
            byte[] data = new byte[wave.Length]; Check(wave.Read(data, 0, data.Length) == data.Length && data.Any(x => x != 0), path);
        }
        int done = 0;
        Check(voice.Play("hello", .08, () => done++), "audio output");
        await Task.Delay(180); voice.Pause(); Check(voice.Paused, "pause");
        voice.Pause(); voice.Repeat(.08); await Task.Delay(100); voice.Stop();
        Check(done == 0, "cancel"); voice.Play("ok", .08, () => done++); await Task.Delay(150); voice.Repeat(.08);
        await Until(() => done == 1, "audio end"); await Task.Delay(180); Check(done == 1, "duplicate");
        var wav = file("voice/hello.wav"); File.Move(wav, wav + ".off");
        Check(!voice.Play("hello", .2, () => done++) && done == 2, "missing clip");
        File.Move(wav + ".off", wav);
        Console.WriteLine("B02 WAV " + voice.Index.Count + " decode, pause, repeat, cancel, complete, missing PASS");
    }
    static async Task Exercise()
    {
        var course = Course.Load(file("course.json"));
        await Audio(course);
        window = new Shell { WindowStyle = WindowStyle.None, Width = 1440, Height = 900 };
        window.Show(); Console.WriteLine("DPI " + VisualTreeHelper.GetDpi(window).PixelsPerInchX);
        await Until(() => Button("Дракоша") != null, "Avatar");
        await Press("Дракоша"); Find<TextBox>().Single().Text = "    ";
        await Press("Создать профиль"); Check(Button("Робот") != null, "blank");
        Find<TextBox>().Single().Text = "  Комета  "; await Shot("05-Avatars"); await Press("Создать профиль");
        foreach (var (name, face) in new[] { ("Ветер", "Строитель"), ("Лиса", "Лиса") })
        {
            await Press("Новый игрок"); await Press(face); Find<TextBox>().Single().Text = name; await Press("Создать профиль");
        }
        await Until(() => Button("Лиса") != null && Button("Играть вдвоём  →") != null, "profiles");
        string[] riders = ["Королевский страж", "Огненная атака", "Ожившая фигурка", "Кубический рыцарь", "Покоритель миров", "Повелитель лавы"];
        var original = new Store(file("data")).Load().People;
        for (int i = 0; i < riders.Length; i++)
        {
            await Press("Изменить профили"); await Press("Комета"); await Press(riders[i]);
            if (i == 3) await Shot("Riders");
            await Press("Сохранить");
            await Until(() => Button("Играть вдвоём  →") != null, "saved rider");
            var people = new Store(file("data")).Load().People;
            Check(people[0].Id == original[0].Id && people[0].Face == 9 + i &&
                people[1].Face == original[1].Face && people[2].Face == original[2].Face, riders[i]);
        }
        Console.WriteLine("A07 six riders OK");
        await Press("Изменить профили"); await Press("Комета"); await Press("Кубический рыцарь"); await Press("Сохранить");
        await Until(() => Button("Играть вдвоём  →") != null, "save");
        await Shot("01-Profiles");
        await Press("Играть вдвоём  →"); await Shot("06-Board");
        await Press("Свой размер");
        var inputs = Find<TextBox>(); inputs[0].Text = "201"; Check(Button("Начать партию") == null, "limit");
        inputs[0].Text = "200"; inputs[1].Text = "200";
        await Press("Начать партию");
        await Until(() => Find<Paper>().Length == 1 && Button("История ходов") != null, "board");
        var large = BoardView;
        Camera(large);
        await Press("В меню"); await Press("Игра вдвоём"); await Press("Лист А4"); await Press("Начать партию");
        await Until(() => Find<Paper>().Length == 1 && Button("История ходов") != null, "A4");
        Camera(BoardView);
        await Press("В меню"); await Press("Игра вдвоём"); await Press("Учебное"); await Press("Начать партию");
        foreach (var p in new P[] { new(7, 6), new(6, 6), new(5, 6), new(7, 5), new(10, 6), new(8, 6), new(4, 4), new(7, 7) }) await Move(p);
        Check(BoardView.Animating, "capture animation");
        BoardView.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(BoardView), Environment.TickCount, Key.Left)
            { RoutedEvent = Keyboard.KeyDownEvent });
        BoardView.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(BoardView), Environment.TickCount, Key.Enter)
            { RoutedEvent = Keyboard.KeyDownEvent });
        Check(BoardView.B.Moves.Count == 8, "animation lock");
        await Task.Delay(600); await Shot("03-Game");
        await Press("В меню"); await Press("Профили"); await Press("Ветер");
        await Press("Продолжить  →"); await Press("Ход"); await Press("Повторить фразу"); await Press("Пауза"); await Press("Пауза");
        await Press("Звук"); await Until(() => Button("Повторить ход") != null, "mute");
        await Press("Повторить фразу"); Check(BoardView.B.Moves.Count == 1, "repeated demo");
        await Press("В меню"); await Press("Ход"); await Press("В меню"); await Press("Профили");
        await Press("Настройки"); Find<Slider>().Single().Value = 0; Find<CheckBox>().Single().IsChecked = true; await Press("Сохранить");
        await Press("Продолжить  →");
        await Press("Задачки");
        Check(Has("Решено 0 из 1") && Button("Контур") == null, "REG-03 до урока");
        await Press("В меню");
        foreach (var l in course)
        {
            await Press(l.Name);
            foreach (var step in l.Sequence ?? []) await Press("Дальше по шагам");
            if (l.Intro != null) await Press("Посмотреть ход");
            if (l.Reply != null) await Press("Ответ соперника");
            await Press(l.Pairs > 0 ? "Сыграть по шагам" : "Повторить ход");
            await PlayRoute(l, true);
            await Move(Lesson.Point(l.Sample));
            if (l.Id == "school21")
            {
                await Until(() => BoardView.Click != null && BoardView.B.Moves.Count == 2, l.Name);
                await Shot("Lesson21-Fork");
                var reply = BoardView.B.Moves.Last();
                await Move(new(0, 0));
                await Press("Попробовать ещё");
                Check(BoardView.B.Moves.Count == 2 && BoardView.B.Moves.Last() == reply, "Повтор после вилки");
            }
            if (l.Kind == "fork") await ContinueFork(l);
            await Press("Самостоятельно");
            if (l.Id == "save")
            {
                await Shot("04-Lesson"); await Move(new(0, 0)); await Press("Показать ответ");
                Check(BoardView.B.Active(new(6, 4)) == 0, "save");
                await Press("Попробовать ещё");
            }
            if (l.Id == "loop") await Press("Дай подсказку");
            var solo = l.Solo ?? l;
            await PlayRoute(solo, false);
            await Move(Lesson.Point(solo.Sample));
            if (solo.Kind == "fork") await ContinueFork(solo);
            await Until(() => Button("Пройти ещё раз") != null, "finish " + l.Name);
            await Press("В меню");
            if (l.Id == "move")
            {
                await Press("Задачки");
                Check(Has("Решено 0 из 2") && Button("Контур") != null && Button("Спасение") == null, "REG-03");
                await Press("В меню"); Console.WriteLine("REG-03 PASS");
            }
            if (l == course[4])
            {
                await Press("Задачки");
                Check(Has("Решено 0 из 7") && Button(course[5].Name) != null, "REG-04");
                await Press("Дальше");
                Check(Button(course[5].Name + " • вариант 2") != null && Button(course[6].Name) == null, "REG-04 вариант");
                await Press("В меню"); Console.WriteLine("REG-04 PASS");
            }
            if (l.Id == "loop") await Shot("02-Menu");
            if (l.Chapter < 8 && course.Last(x => x.Chapter == l.Chapter) == l) await Press("›");
        }
        await Press("Мои награды"); await Shot("07-Awards");
        Check(Find<TextBlock>().Any(t => t.Text == "🏆"), "Rider cup missing");
        await Press("В меню");
        await Series(course);
        foreach (var level in Rival.All)
        {
            await Press("Тренировка"); await Press(level.Title); await Press("Начать тренировку"); await Move(new(8, 6));
            await Until(() => BoardView.B.Moves.Count == 2, "bot " + level);
            await Press("В меню");
        }
        await Press("Профили"); await Press("Изменить профили"); await Press("Комета");
        Find<TextBox>().Single().Text = "Северный-Ветерок"; await Press("Сохранить");
        await Until(() => Button("Северный-Ветерок") != null, "long name");
        await Shot("09-LongName");
        var db = new Store(file("data")).Load();
        Check(db.People[0].Total == 153 && db.People[1].Total == 0, "stars " + db.People[0].Total);
        Console.WriteLine("C01 all 52 WPF lessons, B01, B03, A08 PASS");
        window.Close();
        var store = new Store(file("data"));
        var loaded = store.Load();
        store.Change(loaded, f =>
        {
            var g = f.New(f.People[1].Id, f.People[0].Id, 16, 12);
            var b = g.Replay();
            foreach (var p in new P[] { new(6, 6), new(7, 6), new(7, 5), new(10, 6), new(8, 6), new(10, 7), new(4, 4), new(11, 7), new(7, 7) })
            {
                Check(b.Play(p), "review move"); f.Commit(g, b);
            }
            f.Commit(g, b, true);
        });
        window = new Shell { WindowStyle = WindowStyle.None, Width = 1440, Height = 900 };
        window.Show(); await Press("Ветер"); await Press("Продолжить  →"); await Press("Разбор партий");
        await Press("Ветер  1 : 0  Северный-Ветерок");
        await Until(() => Button("Захват 7  •  Ветер") != null, "analysis");
        await Shot("08-Review"); await Press("Захват 7  •  Ветер");
        await Press("Как было в партии"); await Press("Вернуть позицию");
        await Move(new(7, 7)); await Press("Сравнить с партией");
        await Until(() => Find<Paper>().Length == 1 && BoardView.B.Moves.Count == 7, "history");
        await Press("В меню"); await Press("Задачки");
        await Press("Ветер и Северный-Ветерок  •  ход 7");
        await Until(() => Find<Paper>().Length == 1, "task");
        Check(BoardView.B.Moves.Count == 6, "before move");
        window.Close();
        Console.WriteLine("B04 full UI review PASS");
    }
    static async Task ContinueFork(Lesson lesson)
    {
        await Until(() => BoardView.B.Moves.Count == 2 && BoardView.Click != null,
            lesson.Name + " — после ответа соперника поле должно принимать ход без подсказки");
        var b = BoardView.B;
        Check(b.Turn == lesson.Turn && Button("Посмотреть ответ") == null, lesson.Id);
        var q = Tactics.Win(b, b.Turn);
        Check(q != null, "Нет продолжения " + lesson.Id);
        await Move(q!.Value);
        await Until(() => BoardView.B.Score(b.Turn) > b.Score(b.Turn), "Захват " + lesson.Id);
    }
    static void Camera(Paper view)
    {
        var b = view.B; int n = b.Moves.Count;
        var center = new P(b.W / 2, b.H / 2);
        var pt = view.At(center); view.Zoom(pt, 1); Check(view.At(center) == pt, "zoom");
        view.Pan(new(102, -135)); Check(view.Hit(view.At(center)) == center, "pan");
        view.Jump(new(view.Width - 100, view.Height / 2)); double old = view.Step;
        view.Fit(); Check((view.Hit(view.At(center)) == null) == (view.Step < 12), "grid threshold");
        view.Back(); Check(view.Step == old, "return");
        view.Pan(new(99999, 99999)); Check(view.Hit(view.At(new(0, 0))) == new P(0, 0), "corner");
        view.Pan(new(-99999, -99999)); Check(view.Hit(view.At(new(b.W, b.H))) == new P(b.W, b.H), "bottom right corner");
        Check(b.Moves.Count == n && view.B == b && b.Score(1) == 0, "camera");
    }
    [STAThread]
    static int Main(string[] args)
    {

        var parent = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        temp = Directory.CreateDirectory(Path.Combine(parent, "Точки Проверка " + Guid.NewGuid().ToString("N"))).FullName;
        Directory.CreateDirectory(Path.Combine(root, "screens"));
        try
        {
            ZipFile.ExtractToDirectory(Path.Combine(root, "Tochki-win-x64.zip"), temp);
            Check(!Directory.Exists(file("data")) && File.Exists(file("e_sqlite3.dll")), "package");
            if(args.Length==2&&args[0]=="upgrade"){
                var old=file("Прежняя версия");
                ZipFile.ExtractToDirectory(args[1],old);
                External.Test(old,upgrade:1);
                var original=Path.Combine(old,"data","family.sqlite");
                byte[] source=File.ReadAllBytes(original);
                Directory.CreateDirectory(file("data"));File.Copy(original,file("data/family.sqlite"));
                External.Test(temp,upgrade:2);
                Check(source.SequenceEqual(File.ReadAllBytes(original)),"original changed");
                External.Test(old,upgrade:3);
                Console.WriteLine("Upgrade and rollback, SHA original "+Convert.ToHexString(SHA256.HashData(source)));
                return 0;
            }
            if(args.Contains("coach-exe")){External.Test(temp,coach:true);return 0;}
            if(args.Contains("alerts")){External.Test(temp,alerts:true);return 0;}
            if(args.Contains("synthetic")){Synthetic();return 0;}
            if(args.Contains("drill-exe")){External.Test(temp,drills:true);return 0;}
            if (args.Contains("portable")) { External.Test(temp, true); return 0; }
            if (args.Length == 2 && args[0] == "compat") { External.Test(temp, source: args[1]); return 0; }
            if (args.Contains("external")) { External.Test(temp); return 0; }
            AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", temp + Path.DirectorySeparatorChar);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Startup += async (_, _) =>
            {
                try { Console.WriteLine($"WPF PID {Environment.ProcessId}"); if(args.Contains("gallery"))await Gallery();else if(args.Contains("dialogs"))await Dialogs();else if(args.Contains("coach"))await CoachWindow();else if(args.Contains("drills"))await Drills();else if(args.Contains("training")) await Training(); else if(args.Contains("practice")) await Practice(); else await Exercise(); app.Shutdown(0); }
                catch (Exception e) { Console.WriteLine(e); app.Shutdown(1); }
            };
            return app.Run();
        }
        finally { if (Path.GetDirectoryName(temp) == parent && Path.GetFileName(temp).StartsWith("Точки Проверка ")) Directory.Delete(temp, true); }
    }
}










