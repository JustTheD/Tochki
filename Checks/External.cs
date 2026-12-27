using System.Windows.Automation;
using System.Diagnostics;
using System.IO;
using Dots;
using System.Security.Principal;
using System.Text.Json;
static class External
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr hwnd, int message, int key, int flags);
    public static void Test(string folder, bool regression = false, string? source = null,bool drills=false,bool alerts=false,bool coach=false,int upgrade=0)
    {
        if (new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) throw new Exception("Test requires normal account");
        var exe = Path.Combine(folder, "Tochki.exe");
        var db = Path.Combine(folder, "data", "family.sqlite");
        var info = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() };
        info.Environment["PATH"] = Environment.SystemDirectory;
        info.Environment["DOTNET_ROOT"] = Path.Combine(folder, "no-sdk");
        info.Environment["HTTP_PROXY"] = info.Environment["HTTPS_PROXY"] = info.Environment["ALL_PROXY"] = "http://127.0.0.1:1";
        info.Environment["NO_PROXY"] = "";
        Process process = null!;
        void Launch()
        {
            process = Process.Start(info)!;
            process.WaitForInputIdle(6000);
            Console.WriteLine($"Portable PID {process.Id}");
        }
        void End()
        {
            if (!process.HasExited) { process.Kill(); process.WaitForExit(); }
            process.Dispose();
        }
        AutomationElement Get(string name, bool loose = false, bool invoke = false,bool slider=false)
        {
            var timer = Stopwatch.StartNew();
            var pid = new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id);
            List<string> found = [];
            while (timer.ElapsedMilliseconds < 6500)
            {
                Thread.Sleep(70); found.Clear();
                if (process.HasExited) throw new Exception("Early exit " + process.ExitCode);
                foreach (AutomationElement win in AutomationElement.RootElement.FindAll(TreeScope.Children, pid))
                {
                    try
                    {
                        foreach (AutomationElement el in win.FindAll(TreeScope.Subtree, Condition.TrueCondition))
                        {
                            string s = el.Current.Name;
                            found.Add(s);
                            if ((loose ? s.Contains(name) : s == name) && el.Current.IsEnabled && (!slider||el.Current.ControlType==ControlType.Slider) && (!invoke || el.TryGetCurrentPattern(InvokePattern.Pattern, out _))) return el;
                        }
                    }
                    catch (ElementNotAvailableException) { }
                }
            }
            throw new Exception(name + " missing / " + string.Join(" | ", found));
        }
        void Click(string n, bool loose = false)
        {
            var el = Get(n, loose, true);
            ((InvokePattern)el.GetCurrentPattern(InvokePattern.Pattern)).Invoke(); Thread.Sleep(130);
        }
        void Create(string name)
        {
            var input = (ValuePattern)Get("Имя игрока").GetCurrentPattern(ValuePattern.Pattern);
            input.SetValue(name); Click("Создать профиль");
        }
        void Confirm(string title, bool yes = true)
        {
            Get(title);
            Click(yes ? "Завершить" : "Играть дальше");
        }
        void PlayAt(int dx, int dy)
        {
            var field = Get("Игровое поле");
            field.SetFocus();Thread.Sleep(75);
            if(dx==0&&dy==0){((InvokePattern)field.GetCurrentPattern(InvokePattern.Pattern)).Invoke();return;}
            process.Refresh();
            void Press(int key)
            {
                if (!PostMessage(process.MainWindowHandle, 0x100, key, 1) ||
                    !PostMessage(process.MainWindowHandle, 0x101, key, unchecked((int)0xc0000001))) throw new Exception("keyboard");
            }
            for (int i = 0; i < Math.Abs(dx); i++) Press(dx < 0 ? 37 : 39);
            for (int i = 0; i < Math.Abs(dy); i++) Press(dy < 0 ? 38 : 40);
            Press(13);
        }
        void EnterProfile()
        {
            Click("Луч"); Click("Продолжить  →"); Click("Задачки");
        }
        void Progress()
        {
            Launch(); Create("Луч"); Click("Продолжить  →"); Click("Задачки");
            Get("Решено 0 из 1"); Click("Ход");
            PlayAt(-1, 0);
            Get("Здорово! Ты нашёл решение!");
            var clip = Path.Combine(folder, "voice", "ok.wav");
            bool InUse()
            {
                try { using var f = File.Open(clip, FileMode.Open, FileAccess.Read, FileShare.None); return false; }
                catch (IOException e) when ((e.HResult & 65535) == 32) { return true; }
            }
            if (!InUse() || !SpinWait.SpinUntil(() => !InUse(), 4500)) throw new Exception("ok.wav playback");
            Click("Повторить фразу");
            if (!InUse()) throw new Exception("ok.wav repeat");
            Console.WriteLine("REG-15 OK subtitle, lock, release and repeat ok.wav");
            Click("К списку задач"); Get("Решено 1 из 1"); Get("✓ Решено");
            Click("В меню"); Click("Тренировка"); Get("8 · Средний"); Get("10 · Старший"); Click("1 · Начальный"); Click("Начать тренировку");
            Get("Ход 1"); PlayAt(0, 0); Get("Ход 3");
            PlayAt(1, 1); Get("Ход 5");
            PlayAt(2, 0); Get("Ход 7");
            PlayAt(1, -1); Get("Ход 9");
            Click("Завершить партию"); Confirm("Красные");
            Get("Победитель"); Get("Луч"); Click("Разбор партии"); Get("★ 7", true);
            Click("В меню"); Click("Мои награды"); Get("Первый захват", false, true);
            Click("В меню"); Click("Разбор партий"); Click("Луч  1 : 0  1 · Начальный"); Get("★ 7", true);
            Click("В меню"); Click("Задачки"); Get("Решено 1 из 2");
            Click("ход 7", true); Get("Как было в партии"); PlayAt(1, -1);
            Click("К списку задач"); Get("Решено 2 из 2");
            Console.WriteLine("REG-05,06 bot 1:0, review twice, badge, history, solved OK");
            End(); Launch(); EnterProfile(); Get("Решено 2 из 2"); Get("ход 7", true); Get("✓ Решено");
            Click("В меню"); Click("Разбор партий"); Get("Луч  1 : 0  1 · Начальный");
            Console.WriteLine("REG-12 restart OK");
            Click("В меню");
            foreach (var level in Rival.All)
            {
                Click("Тренировка");
                if(level.Number==1) Get("1 · Начальный",false,true);
                Click(level.Title); Click("Начать тренировку");
                string title = "Тренировка  •  " + level.Title+(level.Number>=8?" / Классика":"");
                Get(title); Get("Ход 1"); PlayAt(0,0); Get("Ход 3");
                Click("Завершить партию"); Confirm("Красные"); Click("Реванш"); Get(title); Get("Ход 1");
                PlayAt(0,0); Get("Ход 3"); Click("В меню");
                Console.WriteLine("Portable rematch OK " + level.Title);
                if(level.Number==5)
                {
                    End(); Launch(); Click("Луч"); Click("Продолжить  →"); Click("Тренировка");
                    Get("Продолжить • "+level.Title);
                    if(Get(level.Title,false,true).Current.ItemStatus!="Выбрано") throw new Exception("last selection");
                    Click("Продолжить • "+level.Title); Get(title); Get("Ход 3"); Click("В меню");
                }
            }
            Click("Тренировка"); Click("Поле · 16 × 12"); Click("Большое"); Click("Выбрать");
            Get("Поле · 80 × 60"); Click("Начать тренировку"); Get("80 × 60",true);
            Click("Завершить партию"); Confirm("Красные"); Get("Ничья"); Click("Реванш"); Get("Ход 1");
            var saved = new Store(Path.Combine(folder,"data")).Load();
            if(saved.Games.Take(2).Any(g=>g.W!=80 || g.H!=60)) throw new Exception("size lost");
            Console.WriteLine("EXE 80x60 training and rematch OK");
        }
        void Alerts(){
            var store=new Store(Path.Combine(folder,"data"));
            var data=store.Load();
            store.Change(data,f=>{
                foreach(bool enabled in new[]{true,false}){
                    var name=enabled?"Звезда":"Кедр";
                    var owner=new Player(name,name,1){TrainingId=108};
                    f.People.Add(owner);owner.Warnings[108]=enabled;
                    var m=f.New(name,"bot",16,12,rival:Rival.All[7]);
                    var b=m.Replay();
                    foreach(var q in new P[]{new(4,4),new(3,4),new(6,3),new(4,3),new(7,4),new(6,4),new(6,5)}){
                        b.Play(q);f.Commit(m,b);
                    }
                    var reply=Rival.All[7].Choose(b,24)!.Value;
                    b.Play(reply);
                    if(Danger.Find(b)?.CanSave!=true)throw new Exception("fixture "+reply);
                }
            });
            bool InUse(){
                foreach(var path in Directory.GetFiles(Path.Combine(folder,"voice"),"v14.threat.*.wav")){
                    try{using var f=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None);}
                    catch(IOException){Console.WriteLine("Alert WAV "+Path.GetFileName(path));return true;}
                }
                return false;
            }
            Launch();
            Click("Звезда");Click("Продолжить  →");Click("Тренировка");Click("Продолжить • 8 · Средний / Классика");
            Get("Угроза захвата",true);
            if(!InUse())throw new Exception("missing alert");
            Click("В меню");if(InUse())throw new Exception("menu audio");
            Click("Профили");Click("Звезда");Click("Кедр");Click("Продолжить  →");Click("Тренировка");
            Click("Продолжить • 8 · Средний / Классика");Get("Ход 9");Thread.Sleep(400);
            if(InUse())throw new Exception("warning disabled");
            var state=store.Load();
            if(!state.Games[0].Moves.SequenceEqual(state.Games[1].Moves))throw new Exception("different moves");
            Console.WriteLine("V04 same 8 moves, alert on/off, exit OK");
        }
        void CoachRun(){
            var store=new Store(Path.Combine(folder,"data"));
            var data=store.Load();
            store.Change(data,Run.SeedCoach);
            var fixture=store.Load().Games.Single();
            Launch();Click("Искра");Click("Продолжить  →");Click("Тренировка");Click("Мои ошибки");Click("Мои навыки");
            Get("Пока нет данных");Click("Потренировать");
            for(int i=0;i<3;i++){
                Get("Твой ход");
                var d=store.Load().Who("a").Training!.Queue[i].Build();
                PlayAt(d.Sample.X-d.Start.W/2,d.Sample.Y-d.Start.H/2);
                Get("Цель достигнута",true);Click("Следующая позиция");
            }
            Get("Серия завершена");Click("Мои навыки");Get("Мало попыток • 3");
            Click("Другой совет");Click("Отключить советы");Click("Разбор партий");
            Click("Искра  1 : 0",true);Get("★ 13",true);Click("Сравнить ходы");
            Get("Изменение разницы  -1");Get("Изменение разницы  0");
            Click("А  •  В партии");Click("Показать ответ");Get("Красные 1   Синие 2",true);
            Click("Б  •  Другой ход");Click("Показать ответ");Get("Красные 0   Синие 0",true);
            Click("Попробовать самому");PlayAt(2,1);Get("Разница изменилась на 0",true);
            Click("К партии");Get("Ход 13 из 13",true);
            if(JsonSerializer.Serialize(fixture)!=JsonSerializer.Serialize(store.Load().Game(fixture.Id)))throw new Exception("changed match");
            Console.WriteLine("S03 B06 3/3 comparison -1/0, original unchanged");
            Click("В меню");
            foreach(var r in Rival.All.Skip(7)){
                Click("Тренировка");Click(r.Title);Click("Выбрать стратегию");Click("Начать тренировку");
                Get("Тренировка  •  "+r.Title+" / Стратегия");
                PlayAt(0,0);Get("Ход 3");
                Click("Звук");Click($"Включить предупреждения для уровня {r.Number}");
                Click("Предупреждать об угрозе");Click("Назад");Get("Ход 3");
                Click("Завершить партию");Confirm("Красные");Click("Реванш");Get("Ход 1");
                Get("Тренировка  •  "+r.Title+" / Стратегия");Click("В меню");
                Console.WriteLine("Strategy and rematch "+r.Number);
            }
            Click("Тренировка");Click("Мои навыки");Get("Включить советы");Click("Потренировать");Get("Твой ход");
            End();Launch();Click("Искра");Click("Продолжить  →");Click("Тренировка");Get("Выбрать классику");
            Click("Мои навыки");Click("Продолжить серию");Get("Твой ход");
            var f=store.Load();
            if(f.Who("a").Skills.Count!=3||f.Who("b").Skills.Count!=0||f.Who("a").Tips||f.Who("a").Strategic.Count!=3)throw new Exception("storage");
            Console.WriteLine("Restart, style and isolation OK");
        }
        void Drills(){
            Launch();Create("Луч");Click("Продолжить  →");Click("Тренировка");Click("Звук");
            bool Locked(string group){
                foreach(string path in Directory.GetFiles(Path.Combine(folder,"voice"),group+"*.wav")){
                    try{using var f=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None);}
                    catch(IOException){Console.WriteLine("Playing "+Path.GetFileName(path));return true;}
                }
                return false;
            }
            Click("Послушать другой вариант");Thread.Sleep(170);if(!Locked("v14.threat.single"))throw new Exception("robot");
            Click("Сменить голос");Thread.Sleep(350);if(!Locked("v14.success")||Locked("v14.threat.single"))throw new Exception("sonya");
            Click("Тишина");Click("Послушать другой вариант");if(Locked("v14.threat"))throw new Exception("mute");
            Click("По запросу");Click("С тренером");Click("По делу");
            void SetVolume(string title,double value){
                ((RangeValuePattern)Get(title,slider:true).GetCurrentPattern(RangeValuePattern.Pattern)).SetValue(value);
                Thread.Sleep(520);
            }
            SetVolume("Речь",.6);SetVolume("Эффекты",.3);
            Click("Послушать другой вариант");
            foreach(string effect in new[]{"pen","bot","line","shade","alert","win","star","cup"}){
                string path=Path.Combine(folder,"effects",effect+".wav");
                var el=Get("Пример эффекта",false,true);
                ((InvokePattern)el.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Thread.Sleep(55);
                bool played=SpinWait.SpinUntil(()=>{
                    try{using var f=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None);return false;}
                    catch(IOException){return true;}
                },1800);
                if(!played)throw new Exception(effect);
                Console.WriteLine("Playing "+effect);Thread.Sleep(530);
            }
            Click("Отключить всё");Click("Послушать другой вариант");if(Locked("v14.threat"))throw new Exception("silence");
            Click("Звуковые эффекты");Click("По делу");Click("Послушать другой вариант");Click("Назад");
            Thread.Sleep(300);if(Locked("v14.threat"))throw new Exception("late voice");
            Click("В меню");Click("Профили");Click("Луч");Click("Новый игрок");Create("Капля");
            Click("Продолжить  →");Click("Тренировка");Click("Звук");
            if(((RangeValuePattern)Get("Речь",slider:true).GetCurrentPattern(RangeValuePattern.Pattern)).Current.Value!=1)
                throw new Exception("cross-profile speech");
            Click("Отключить всё");End();Launch();Click("Луч");Click("Продолжить  →");Click("Тренировка");Click("Звук");
            foreach(var (title,value) in new[]{("Речь",.6),("Эффекты",.3)})
                if(Math.Abs(((RangeValuePattern)Get(title,slider:true).GetCurrentPattern(RangeValuePattern.Pattern)).Current.Value-value)>.01)
                    throw new Exception("volume "+title);
            Click("Назад");Click("8 · Средний");Click("Приёмы");
            Series Current(){
                using var con=new Microsoft.Data.Sqlite.SqliteConnection("Pooling=false;Mode=ReadOnly;Data Source="+db);
                con.Open();using var cmd=con.CreateCommand();cmd.CommandText="select json from library where id=1";
                return JsonSerializer.Deserialize<Family>((string)cmd.ExecuteScalar()!)!.People[0].Training!;
            }
            void Solve(){
                Get("Твой ход");var s=Current();
                var setup=s.Queue[s.Scores.Count];
                var d=setup.Build();
                Console.WriteLine($"UI {setup.Key} seed {setup.Seed} level {s.Level}");
                for(int i=0;i<8;i++){
                    var b=d.Replay(s.Moves);var p=d.Suggest(b);
                    if(d.Task=="threat"&&s.Moves.Count==0)p=b.LegalMoves().First(q=>q!=p&&d.Judge(b,q)==Outcome.Success);
                    PlayAt(p.X-b.W/2,p.Y-b.H/2);
                    Thread.Sleep(210);
                    var timer=Stopwatch.StartNew();
                    do{Thread.Sleep(85);s=Current();}
                    while(timer.ElapsedMilliseconds<6000&&(s.Moves.Count==b.Moves.Count||s.State=="reply"||s.State=="wrong"));
                    if(s.State=="done"){Get("Цель достигнута",true);return;}
                    if(s.State=="declined"){Click("Другая позиция");Solve();return;}
                    if(s.State!="play")throw new Exception(s.State+" "+p);
                    Thread.Sleep(230);Get("Твой ход");
                }
                throw new Exception("episode limit");
            }
            foreach(var topic in Topic.All){
                if(topic.Id is "escape" or "trap")Click("›");
                if(topic.Id=="trap"){Click("Сменить соперника");Click("1 · Начальный");Click("Приёмы");}
                Click(topic.Name);
                foreach(bool rev in new[]{false,true}){
                    if(rev)Click("Сменить • "+topic.Reverse);
                    if(topic.Id=="capture"&&!rev)Click("5 позиций  ›");
                    Click("Начать серию  →");
                    if(topic.Id=="capture"&&!rev){
                        Get("Твой ход");PlayAt(-9,-5);Click("Ещё раз");Click("Дай подсказку");
                        for(int j=0;j<10;j++){Solve();Click("Следующая позиция");}
                        Get("Серия завершена");Click("К приёмам");Click("10 позиций  ›");Click("3 позиции  ›");
                    }else{Solve();Click("К выбору");}
                }
                Click("Сменить • "+topic.Main);
            }
            Console.WriteLine("P04 all topics and ten in series OK");
        }
        void Compatibility(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(db)!);
            var bytes = File.ReadAllBytes(path); File.WriteAllBytes(db, bytes);
            var store = new Store(Path.GetDirectoryName(db)!);
            var original = store.Load();
            var snapshot = JsonSerializer.Serialize(original);
            var p = original.People.First(x => original.Tasks.Any(t => t.PlayerId == x.Id));
            var task = original.Tasks.First(t => t.PlayerId == p.Id);
            Launch(); Click(p.Name); Click("Продолжить  →"); Click("Задачки");
            Get("ход " + (task.Index + 1), true); Click("Ход"); PlayAt(-1, 0); Click("К списку задач");
            Get("✓ Решено"); End();
            var read = store.Load();
            if (!read.Who(p.Id).Events.Contains("practice/move")) throw new Exception("result missing");
            if (!p.Events.Contains("practice/move")) read.Who(p.Id).Events.Remove("practice/move");
            if (!p.Events.Contains("move/move")) read.Who(p.Id).Events.Remove("move/move");
            if (snapshot != JsonSerializer.Serialize(read)) throw new Exception("existing data changed");
            if (!bytes.SequenceEqual(File.ReadAllBytes(path))) throw new Exception("source busy");
            var active = read.Games.FirstOrDefault(g => !g.Done && g.Opponent() != null && g.Turn == 1);
            if (active != null)
            {
                Launch(); Click(read.Who(active.Red.Id).Name); Click("Продолжить  →"); Click("Разбор партий");
                Click($"{active.Red.Name}  {active.R} : {active.B}  {active.BlueLabel()}");
                Get("Тренировка  •  " + active.BlueLabel()); Get("Ход " + (active.Moves.Count+1));
                var before = active.Replay();
                var point = before.LegalMoves().MinBy(q => Math.Abs(q.X-before.W/2)+Math.Abs(q.Y-before.H/2));
                PlayAt(point.X-before.W/2,point.Y-before.H/2);
                Get("Ход " + (active.Moves.Count+3)); End();
                var resumed=store.Load().Game(active.Id);
                if (!resumed.Moves.Take(active.Moves.Count).SequenceEqual(active.Moves) ||
                    resumed.Moves.Count!=active.Moves.Count+2 || resumed.Opponent()!=active.Opponent() ||
                    !bytes.SequenceEqual(File.ReadAllBytes(path))) throw new Exception("old training mismatch");
                Console.WriteLine($"Legacy portable {active.Bot} => {active.BlueLabel()}, preserved prefix and source");
            }
            Console.WriteLine($"REG-13 existing copy OK profiles {read.People.Count}, games {read.Games.Count}, tasks {read.Tasks.Count}");
        }
        try
        {
            if(upgrade>0){
                string version=FileVersionInfo.GetVersionInfo(exe).FileVersion!;
                Console.WriteLine("Version "+version);
                if (upgrade == 2 ? !version.StartsWith("1.8.0.") :
                    !(version.StartsWith("1.4.0") || version.StartsWith("1.6.0") || version.StartsWith("1.7.0.") || version.StartsWith("1.7.1."))) throw new Exception(version);
                Launch();
                if(upgrade==1)Create("Огонёк");else Click("Огонёк");
                Click("Продолжить  →");Click("Тренировка");
                if(upgrade==1){
                    Click("8 · Средний");Click("Начать тренировку");PlayAt(0,0);Get("Ход 3");
                }else{
                    Click("Продолжить • 8 · Средний",true);Get("Ход 3");
                    if(upgrade==2){
                        Get("Тренировка  •  8 · Средний / Классика");
                        PlayAt(-2,-2);Get("Ход 5");
                    }
                }
                End();return;
            }
            if(coach){CoachRun();return;}
            if(alerts){Alerts();return;}
            if(drills){Drills();return;}
            if (source != null) { Compatibility(source); return; }
            if (regression) { Progress(); return; }
            Launch(); Create("Искра");
            Click("Изменить профили"); Click("Искра"); Click("Повелитель лавы"); Click("Сохранить");
            Get("Изменить профили"); End();
            Launch(); Click("Изменить профили"); Click("Искра"); Click("Сохранить");
            Get("Изменить профили");
            if (new Store(Path.Combine(folder, "data")).Load().People.Single().Face != 14)
                throw new Exception("Rider lost on restart");
            Console.WriteLine("A07 portable rider restart OK");
            Click("Искра"); Click("Новый игрок"); Click("Лиса"); Create("Кристалл");
            Click("Играть вдвоём  →"); Click("Учебное"); Click("Начать партию");
            Click("Игровое поле"); Get("Ход 2"); End();
            Console.WriteLine("External start, first move, abrupt exit OK");
            Launch(); Click("Искра"); Click("Кристалл"); Click("Играть вдвоём  →"); Click("Продолжить • ход 2");
            Get("Ход 2"); Click("Завершить партию"); Confirm("Красные", false); Get("Ход 2");
            Click("Завершить партию"); Confirm("Красные"); Confirm("Синие");
            Get("Ничья"); Click("Реванш"); Get("Ход 1"); Click("В меню"); Get("Главное меню"); End();
            Console.WriteLine("Restart, cancel, draw, rematch OK");
            var store = new Store(Path.Combine(folder, "data"));
            var family = store.Load();
            var f = store.Change(family, x =>
            {
                var m = x.Games[0]; var b = m.Replay();
                foreach (var p in new P[] { new(2, 3), new(3, 3), new(3, 2), new(6, 5), new(4, 3), new(6, 6), new(0, 0), new(5, 5), new(3, 4) })
                {
                    if (!b.Play(p)) throw new Exception(); x.Commit(m, b);
                }
            });
            Launch(); Click("Искра"); Click("Кристалл"); Click("Играть вдвоём  →"); Click("Продолжить • ход 10");
            Click("Завершить партию"); Confirm("Красные"); Confirm("Синие"); Get("Победитель"); Get("Искра"); Click("Разбор партии");
            Click("Захват 7", true); Click("Показать решение"); Click("Сравнить с партией"); Get("Ход 7 из 9", true); Click("»"); Get("Ход 9 из 9", true); End();
            var after = store.Load();
            if (after.Games[0].Id != f.Games[0].Id || !after.Games[0].Moves.SequenceEqual(f.Games[0].Moves) || after.Tasks.Count != 3 || after.Games[0].R != 1 || !after.Games[0].Done) throw new Exception("review mutated game");
            Launch(); Click("Искра"); Click("Продолжить  →"); Click("Задачки"); Get("ход 7", true); End();
            Console.WriteLine("Win, replay, review, personal task after restart OK");
            var bytes = File.ReadAllBytes(db);
            File.SetAttributes(db, FileAttributes.ReadOnly);
            Launch(); Get("Не удалось открыть данные", true); Click("Закрыть игру"); if (!process.WaitForExit(3000)) throw new Exception("Close failed");
            File.SetAttributes(db, FileAttributes.Normal);
            if (!File.ReadAllBytes(db).SequenceEqual(bytes)) throw new Exception("read-only DB changed");
            Console.WriteLine("Read-only database preserved OK");
        }
        finally
        {
            if (process != null) { try { End(); } catch (InvalidOperationException) { } }
            if (File.Exists(db)) File.SetAttributes(db, FileAttributes.Normal);
        }
    }
}




