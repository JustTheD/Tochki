namespace Tochki;

public partial class Shell
{
    void Library(bool puzzles, int page = 0)
    {
        Page(puzzles ? "Задачки" : "Разбор партий", Menu, "В меню", true);
        if (puzzles) { PuzzleList(page); return; }
        Label("Семейный архив", 92, 115, 1150, 80, 40);
        var entries = new List<(string name, string sub, Action go)>();
        foreach (var m in F.Games.Where(m => m.Red.Id == Me.Id || m.Blue.Id == Me.Id))
        {
            entries.Add(($"{m.Red.Name}  {m.R} : {m.B}  {m.BlueLabel()}", m.Result + "   •   Ходов " + m.Moves.Count + "   •   " + m.W + " × " + m.H,
                () => { if (m.Done || (m.Bot != -1 && m.Opponent() == null)) Replay(m.Id, m.Moves.Count); else Open(m.Id); }
            ));
        }
        int i = 0;
        foreach (var item in entries.Skip(page * 6).Take(6))
        {
            int y = 215 + 94 * i++;
            Card(90, y, 1260, 78); Label(item.name, 120, y, 595, 76, item.name.Length>40?18:23);
            Label(item.sub, 740, y, 545, 76, 21, Muted); Label("›", 1285, y, 50, 73, 36, Blue, true);
            Tap(item.name, 90, y, 1260, 78, item.go);
        }
        if (entries.Count == 0) Label("Здесь появятся твои партии. Начни игру вдвоём или тренировку.", 110, 345, 1220, 106, 28, Muted, true);
        if (page > 0) Btn("Назад", 95, 801, 200, 60, () => Library(puzzles, page - 1));
        if ((page + 1) * 6 < entries.Count) Btn("Дальше", 1145, 801, 200, 60, () => Library(puzzles, page + 1));
    }
    void PuzzleList(int page)
    {
        var items = vm.Puzzles();
        int remaining = items.Count(p => !p.Done);
        Label("Задачи из партий и школы", 92, 115, 760, 80, 40);
        Label($"Решено {items.Length - remaining} из {items.Length}", 945, 120, 400, 70, 26, Green, true);
        int y = 215;
        foreach (var item in items.Skip(page * 6).Take(6))
        {
            string name, source;
            if (item.Moment is { } t)
            {
                var g = F.Game(t.MatchId);
                name = $"{g.Red.Name} и {g.BlueLabel()}  •  ход {t.Index + 1}";
                source = "Из партии • " + (t.Good ? "Повтори захват" : t.Kind == "save" ? "Найди защиту" : "Попробуй взять точку");
            }
            else
            {
                var l = item.Lesson!;
                name = l.Name + (item.IsVariant ? " • вариант 2" : "");
                source = "Школа • глава " + l.Chapter;
            }
            Card(90, y, 1260, 78);
            Label(name, 120, y, 565, 76, 22);
            Label(source, 695, y, 423, 76, 20, Muted);
            Label(item.Done ? "✓ Решено" : "Новая", 1120, y, 145, 76, 20, item.Done ? Green : Blue, true);
            Label("›", 1285, y, 50, 73, 36, Blue, true);
            Tap(name, 90, y, 1260, 78, () => OpenPuzzle(item));
            y += 94;
        }
        if (page > 0) Btn("Назад", 95, 801, 200, 60, () => Library(true, page - 1));
        if ((page + 1) * 6 < items.Length) Btn("Дальше", 1145, 801, 200, 60, () => Library(true, page + 1));
        if (remaining == 0)
        {
            Label("Новых задач пока нет. Повтори решённые или пройди урок.", 300, 801, 600, 60, 19, Muted, true);
            Btn("В школу", 915, 801, 200, 60, () =>
            {
                vm.Chapter = vm.Course[vm.Current].Chapter;
                Learn(vm.Course[vm.Current]);
            });
        }
        else Label("Новые задачи открываются в школе и после разбора партий", 310, 800, 819, 62, 20, Muted, true);
    }
    void OpenPuzzle(Puzzle puzzle)
    {
        if (puzzle.Moment is { } t) Challenge(t);
        else Study(puzzle.Lesson!.Start(), puzzle.Lesson, puzzle);
    }
    void Replay(string id, int index)
    {
        var m = F.Game(id);
        Page(m.Done ? "Разбор партии" : "История ходов", Menu);
        var ct = life.Token;
        Card(45, 120, 920, 676);
        var view = Put(new Paper(new(m.W, m.H), 920, 676), 45, 120, 920, 676); Camera(view);
        Card(989, 120, 406, 742);
        Label(m.Red.Name, 1008, 138, 290, 50, 24, Red); var red = Label("", 1290, 138, 82, 50, 25, Red, true);
        Label(m.BlueLabel(), 1008, 192, 290, 50, m.BlueLabel().Length>20?17:24, Blue); var blue = Label("", 1290, 192, 82, 50, 25, Blue, true);
        var position = Label("", 1004, 253, 370, 54, 24, Ink, true);
        var input = Input("Номер хода", index.ToString(), 1116, 318, 135, 5);
        int generation = 0;
        async void Seek(int n)
        {
            var k = ++generation;
            index = Math.Clamp(n, 0, m.Moves.Count); input.Text = index.ToString();
            try
            {
                var b = await Task.Run(() => m.Replay(index, ct), ct);
                if (k != generation || ct.IsCancellationRequested) return;
                view.Show(b, false); red.Text = b.Score(1).ToString(); blue.Text = b.Score(2).ToString();
                position.Text = $"Ход {index} из {m.Moves.Count}  " + (index > 0 ? b.Moves[^1].ToString() : "");
            }
            catch (OperationCanceledException) { }
        }
        Btn("«", 1005, 318, 47, 58, () => Seek(0)); Btn("‹", 1059, 318, 47, 58, () => Seek(index - 1));
        Btn("›", 1261, 318, 47, 58, () => Seek(index + 1)); Btn("»", 1316, 318, 51, 58, () => Seek(m.Moves.Count));
        Btn("Перейти к ходу", 1006, 390, 363, 53, () => { if (int.TryParse(input.Text, out int n)) Seek(n); });
        Seek(index);
        var status = Label(m.Done ? "Соня ищет моменты…" : "Игра продолжается", 1005, 457, 374, 60, 20, Muted, true);
        if (!m.Done && m.Bot != -1 && m.Opponent() == null) { Btn("Все партии",1008,760,363,53,() => Library(false)); return; }
        if (!m.Done) { MainBtn("Вернуться к игре", 1008, 760, 363, () => Open(id)); return; }
        Btn("Все партии", 1008, 792, 363, 53, () => Library(false));
        var skill=Me.Skills.Values.LastOrDefault(e=>e.MatchId==id);
        if(skill!=null){
            var topic=Topic.All.First(t=>t.Id==skill.Topic);
            Btn("Навыки • "+Coach.Stats(Me,skill.Topic,skill.Reverse,true).Text,510,16,210,54,
                ()=>Skills(true,Array.IndexOf(Topic.All,topic)/7,topic,skill.Reverse),size:14);
        }
        Btn("Сравнить ходы",730,14,340,58,()=>Compare(m,index));
        async void Analyze()
        {
            try
            {
                var list = await Task.Run(() => Review.Find(m, ct), ct);
                if (ct.IsCancellationRequested) return;
                status.Text = list.Count == 0 ? "Можно посмотреть повтор" : "Выбери момент до хода";
                if (list.Any(t => !F.Tasks.Any(v => v.Key == t.Key)) && !await Save(f => f.Remember(list)))
                {
                    if (!ct.IsCancellationRequested) Btn("Повторить разбор", 1006, 518, 365, 53, () => Replay(id, index));
                    return;
                }
                if (ct.IsCancellationRequested) return;
                int i = 0;
                foreach (var t in list)
                {
                    var player = m.Side(t.Index % 2 + 1);
                    var label = (t.Good ? "★ " : t.Kind == "save" ? "Защита " : "Захват ") + (t.Index + 1) + "  •  " + player.Name;
                    Btn(label, 1006, 518 + 44 * i++, 365, 40, () => Challenge(t), Pale, t.Index % 2 == 0 ? Red : Blue, 19);
                }
            }
            catch (OperationCanceledException) { }
        }
        Analyze();
    }
}
