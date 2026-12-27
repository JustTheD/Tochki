namespace Tochki;

public partial class Shell
{
    void Learn(Lesson lesson) => Study(lesson.Start(), lesson, null);
    async void Challenge(Moment t)
    {
        Page("Разбор партии", Menu);
        var ct = life.Token;
        try
        {
            var b = await Task.Run(() => F.Game(t.MatchId).Replay(t.Index, ct), ct);
            if (!ct.IsCancellationRequested) Study(b, null, Puzzle.FromMoment(t, Me));
        }
        catch (OperationCanceledException) { }
    }
    void Study(Board initial, Lesson? lesson, Puzzle? puzzle)
    {
        var task = puzzle?.Moment;
        bool practice = puzzle != null;
        var playerId = Me.Id;
        int num = lesson == null ? 0 : Array.FindIndex(vm.Course, l => l.Id == lesson.Id) + 1;
        string kind = lesson?.Kind ?? task!.Kind;
        int goal = lesson?.Count ?? 1;
        P sample = lesson != null ? Lesson.Point(lesson.Sample) : task!.Solution;
        P? target = lesson?.Target is { } coords ? Lesson.Point(coords) : task?.Target;
        string ask = lesson?.Ask ?? "review." + kind;
        string explain = lesson?.Show ?? (kind == "take" ? "review.close" : "review.block");
        Page(task != null ? "Разбор • ход " + (task.Index + 1) : practice ? "Задачки • глава " + lesson!.Chapter : "Школа точек / Урок " + num, Menu, "В меню", true);
        var ct = life.Token;
        int[]? trade = lesson?.Reply;
        Label(lesson?.Name ?? (task!.Good ? "Найди удачный ход" : "Попробуй другой ход"), 55, 112, 640, 85, 40);
        var progress = Label("", 685, 120, 280, 72, 21, Muted, true);
        Card(49, 208, 909, 640); var view = Put(new Paper(initial, 909, 640) { Calm = F.Calm }, 49, 208, 909, 640);
        Card(995, 208, 398, 640);
        Face(8, 1090, 118, 204); Label("Сова Соня", 1000, 329, 386, 56, 28, Ink, true);
        Box(1013, 397, 362, 193, "#EDF4FF", 20);
        var caption = Label("", 1032, 400, 323, 183, 22, Ink, false, null, true);
        Btn("Повторить фразу", 1004, 599, 213, 51, () => Sound.Repeat(Volume(true)), White, Blue, 19);
        var pause = Btn("Ⅱ", 1217, 599, 65, 51, () => { }, Pale);
        AutomationProperties.SetName(pause, "Пауза");
        pause.Click += (_, _) => { Sound.Pause(); pause.Content = Sound.Paused ? "▶" : "Ⅱ"; };
        bool mutedLocal = F.Volume == 0;
        var mute = Btn(mutedLocal ? "Вкл" : "Звук", 1290, 599, 87, 51, () => { }, Pale, Blue, 18);
        mute.Click += (_, _) =>
        {
            mutedLocal = !mutedLocal; muted = mutedLocal; mute.Content = mutedLocal ? "Вкл" : "Звук";
            Sound.Repeat(muted ? 0 : Volume());
        };
        double Volume(bool request=false) => muted ? 0 : (F.Volume > 0 ? F.Volume : .8)*Me.Audio.Volume(false,request,true);
        muted = mutedLocal;
        var actions = Put(new Canvas(), 1006, 665, 377, 175);
        var note = Label("", 60, 850, 895, 47, 19, Muted, true);
        Button? actualButton = null;
        int stage = practice ? 2 : 0, errors = 0, hints = 0; bool helped = false;
        Board active = initial; P answer = sample; bool follow = false;
        Lesson? route = lesson;
        int pair = 0;
        bool Building() => pair < (route?.Pairs ?? 0);
        string StepPrompt() => kind == "save" ? "ladder.defend" : "ladder.attack";
        void Say(string key, Action? finished = null)
        {
            pause.Content = "Ⅱ"; caption.Text = Sound.Index.TryGetValue(key, out var clip) ? clip.Text : "Реплика недоступна";
            if (!Sound.Play(key, Volume(), finished)) note.Text = "Звук недоступен • читай текст Сони";
        }
        void Clear()
        {
            if (actualButton != null) { screen.Children.Remove(actualButton); actualButton = null; }
            view.Click = null; actions.Children.Clear(); view.Mark = null; view.InvalidateVisual();
            progress.Text = practice ? (puzzle!.IsVariant ? "Вариант 2" : "Задача") : $"Задание {stage + 1} из 3";
        }
        void Primary(string name, Action a) => MainBtn(name, 8, 7, 360, a, actions);
        void Secondary(string name, Action a) => Btn(name, 8, 86, 360, 61, a, White, Blue, 21, actions);
        void Introduction()
        {
            var steps = lesson?.Sequence ?? [];
            if (steps.Length == 0)
            {
                if (lesson?.Intro is { } intro) { Say(intro); Primary("Посмотреть ход", Demo); }
                else Demo();
                return;
            }
            var b = lesson!.BeforeDemo();
            int i = 0;
            void Advance()
            {
                Clear();
                if (i == steps.Length) { view.Show(initial, false); Demo(); return; }
                var s = steps[i++];
                var p = Lesson.Point(s.At);
                note.Text = $"Ступеньки   •   ход {i} из {steps.Length}";
                var after = b.Copy(); after.Play(p); b = after; view.Show(b);
                Say(s.Voice);
                Primary("Дальше по шагам", Advance);
                Secondary("К последнему ходу", () => { view.Show(initial, false); Demo(); });
            }
            Advance();
        }
        void Demo()
        {
            Clear(); view.Mark = sample; note.Text = "Показ • смотри на узел в кольце";
            Say(explain, () =>
            {
                if (ct.IsCancellationRequested) return;
                var result = Tactics.Try(initial, sample, kind, goal);
                view.Mark = null; view.Show(result.After);
                Primary(lesson!.Pairs > 0 ? "Сыграть по шагам" : "Повторить ход", () => { stage = 1; Reset(); });
                Secondary("Показать ещё раз", () => { view.Show(initial, false); Introduction(); });
                if (trade != null)
                {
                    actions.Children.Clear();
                    Primary("Ответ соперника", () =>
                    {
                        var response = result.After.Copy(); response.Play(Lesson.Point(trade)); view.Show(response);
                        note.Text = $"Красные  {response.Score(1)}   •   Синие  {response.Score(2)}";
                        Say("trade"); actions.Children.Clear(); Primary("Повторить ход", () => { stage = 1; Reset(); });
                    });
                }
            });
        }
        void Reset()
        {
            pair = 0;
            active = Building() ? route!.BeforeDemo() : initial;
            answer = Building() ? route!.NextStep(active) : sample; follow = false; hints = 0;
            view.Show(active, false); Prompt();
        }
        void Prompt()
        {
            Clear(); view.Mark = stage == 1 ? answer : follow || Building() ? null : target;
            note.Text = (stage == 1 ? "Повтори ход Сони" : "Твой ход") + (active.Turn == 1 ? "  •  красные" : "  •  синие");
            if (task != null) note.Text += "  •  " + F.Game(task.MatchId).Side(initial.Turn).Name;
            if (route is { Pairs: > 0 })
            {
                note.Text = $"{(stage == 1 ? "Ходи по кольцу" : "Ты играешь за синих")}   •   Ход {pair + 1} из {route.Pairs + 1}";
                actualButton = Btn("С начала", 56, 850, 185, 45, Reset, White, Blue, 19);
            }
            Say(Building() ? StepPrompt() : follow ? "fork.next" : ask);
            view.Click = p => TryMove(p);
            if (task != null)
            {
                actualButton = Btn("Как было в партии", 56, 850, 265, 45, () =>
                {
                    Clear();
                    var g = F.Game(task.MatchId);
                    var actual = initial.Copy(); actual.Play(g.Moves[task.Index]); view.Show(actual);
                    Say(task.Good ? "review.good" : task.Kind == "take" ? "review.choice" : "review.actual");
                    note.Text = "Ход в партии  " + g.Moves[task.Index];
                    Primary("Вернуть позицию", Reset);
                    if (task.Kind == "save" && task.Index + 1 < g.Moves.Count)
                        Secondary("Показать ответ", () =>
                        {
                            var lost = actual.Copy(); lost.Play(g.Moves[task.Index + 1]); view.Show(lost);
                            Say("review.loss"); note.Text = "Ответ в партии  " + g.Moves[task.Index + 1];
                        });
                });
            }
            Primary("Дай подсказку", () =>
            {
                if (stage == 2) helped = true;
                if (Building())
                {
                    view.Mark = answer; view.InvalidateVisual(); Say(route!.Sequence![pair * 2].Voice);
                }
                else if (++hints > 1 || follow)
                {
                    view.Mark = answer; view.InvalidateVisual(); Say(follow ? "fork.next" : explain);
                }
                else { Say((stage == 2 && !practice ? lesson?.Solo?.Hint : null) ?? lesson?.Hint ?? "review.hint." + kind); view.Mark = target; view.InvalidateVisual(); }
            });
            Secondary(Building() ? "Показать этот ход" : "Показать решение", () =>
            {
                if (stage == 2) helped = true;
                TryMove(answer, true);
            });
        }
        async void TryMove(P p, bool reveal = false)
        {
            Clear(); Sound.Stop(); note.Text = "Проверяем ход…";
            Attempt result;
            try { result = await Task.Run(() => Building() ? route!.TryStep(active, pair, p, ct) :
                Tactics.Try(active, p, follow ? "take" : kind, follow ? 1 : goal, ct), ct); }
            catch (OperationCanceledException) { return; }
            if (ct.IsCancellationRequested) return;
            view.Show(result.After); note.Text = "Красные  " + result.After.Score(1) + "    •    Синие  " + result.After.Score(2);
            if (!result.Success)
            {
                if (stage == 2) errors++;
                void Retry()
                {
                    Primary("Попробовать ещё", () => { view.Show(active, false); Prompt(); });
                    Secondary("Вернуть и подсказать", () =>
                    {
                        if (stage == 2) helped = true;
                        view.Show(active, false); Prompt(); view.Mark = answer; view.InvalidateVisual(); Say(Building() ? StepPrompt() : follow ? "fork.next" : explain);
                    });
                }
                Say(result.After.Active(p) == 0 ? "err.house" : Building() ? (kind == "save" ? "ladder.blocked" : "ladder.miss") :
                    follow ? "fork.fail" : lesson?.Error ?? (kind == "take" ? "review.no" : "review.miss"));
                if (result.Reply is P q)
                {
                    view.Mark = q; view.InvalidateVisual();
                    var reply = result.After.Copy(); reply.Play(q);
                    Primary("Показать ответ", () =>
                    {
                        view.Mark = null; view.Show(reply); actions.Children.Clear();
                        note.Text = "Ответ соперника  " + q + "    •    " + reply.Score(1) + " : " + reply.Score(2); Retry();
                    });
                    Secondary("Попробовать ещё", () => { view.Show(active, false); Prompt(); });
                }
                else Retry();
                return;
            }
            if (Building())
            {
                note.Text = "Ход красных";
                if (!F.Calm) await Task.Delay(420);
                if (ct.IsCancellationRequested) return;
                active = result.After.Copy(); active.Play(result.Reply!.Value);
                pair++; hints = 0;
                answer = Building() ? route!.NextStep(active) : sample;
                view.Show(active); Prompt();
                return;
            }
            if (!follow && kind == "fork")
            {
                active = result.After.Copy(); active.Play(result.Reply!.Value); answer = result.Next!.Value; follow = true;
                view.Show(active);
                Prompt();
                return;
            }
            if (route?.Reply is { } counter && result.After.Legal(Lesson.Point(counter)))
            {
                var response = result.After.Copy();
                if (response.Play(Lesson.Point(counter)) && response.Score(1) > result.After.Score(1))
                {
                    note.Text = "Ход красных";
                    if (!F.Calm) await Task.Delay(420);
                    if (ct.IsCancellationRequested) return;
                    view.Show(response);
                    note.Text = $"Размен   •   Красные  {response.Score(1)}   •   Синие  {response.Score(2)}";
                }
            }
            if (stage == 1)
            {
                Say(follow ? "fork.win" : "try"); Primary("Самостоятельно", () =>
                {
                    stage = 2;
                    if (lesson?.Solo is { } solo)
                    {
                        route = solo;
                        initial = solo.Start(); sample = Lesson.Point(solo.Sample);
                        target = solo.Target == null ? null : Lesson.Point(solo.Target);
                        ask = solo.Ask; explain = solo.Show;
                    }
                    Reset();
                }); return;
            }
            int stars = helped ? 1 : errors > 0 ? 2 : 3;
            async void Finish()
            {
                actions.Children.Clear();
                if (!await Save(f =>
                {
                    if (puzzle != null) puzzle.Complete(f, playerId);
                    else f.Who(playerId).Complete(lesson!, stars);
                })) { Primary("Повторить сохранение", Finish); return; }
                if (ct.IsCancellationRequested) return;
                if (puzzle != null)
                {
                    Say(task != null ? kind == "save" ? "review.protect" : explain :
                        reveal ? explain : follow ? "fork.win" : "ok");
                    progress.Text = "Решено";
                    progress.Foreground = C(Green);
                    var items = vm.Puzzles();
                    var next = items.FirstOrDefault(x => !x.Done);
                    if (next == null)
                    {
                        note.Text = "Новых задач пока нет. Можно повторить решённые.";
                        int index = Array.FindIndex(items, x => x.Key == puzzle.Key);
                        next = items[(index + 1) % items.Length];
                    }
                    var following = next;
                    Btn("Следующая задача", 8, 0, 360, 52, () => OpenPuzzle(following), Blue, White, 22, actions);
                    Btn("Попробовать ещё раз", 8, 59, 360, 51, () => OpenPuzzle(puzzle), Pale, Blue, 20, actions);
                    Btn("К списку задач", 8, 117, 360, 50, () => Library(true), White, Blue, 20, actions);
                    if (task != null)
                    {
                        Canvas.SetLeft((Border)note.Parent, 330);
                        ((Border)note.Parent).Width = 625;
                        Btn("Сравнить с партией", 55, 850, 260, 45, () => Replay(task.MatchId, task.Index + 1), Pale, Blue, 19);
                    }
                    return;
                }
                Say(reveal ? explain : follow ? "fork.win" : num == 52 ? "award.cup" : "ok");
                if(!muted)PlayEffect(num==52?"cup":"star");
                progress.Text = new string('★', stars) + "  •  " + stars + " из 3";
                progress.Foreground = C(Gold);
                Primary(num == 52 ? "Мои награды" : "Следующий урок", () =>
                {
                    if (num == 52) Awards();
                    else { vm.Chapter = vm.Course[num].Chapter; Learn(vm.Course[num]); }
                });
                Secondary("Пройти ещё раз", () => Learn(lesson!));
            }
            Finish();
        }
        if (task != null)
        {
            view.Notice = s => note.Text = s;
            if (target is P q)
            {
                while (view.Step < 31) view.Zoom(view.At(q), 1);
                view.Pan(new Point(view.Width / 2, view.Height / 2) - view.At(q));
            }
        }
        if (stage == 0) Introduction(); else Reset();
    }
    bool muted;
}

