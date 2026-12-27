using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
using Dots;
using Tochki;

partial class Run
{
    static bool Has(string text) => Find<TextBlock>().Any(x => x.Text == text);
    static async Task Practice()
    {
        window = new Shell();
        window.Show();
        await Press("Лиса");
        Find<TextBox>().Single().Text = "Луч";
        await Press("Создать профиль");
        await Press("Продолжить  →");
        await Press("Задачки");
        await Press("Ход");
        await Move(new(2, 3));
        await Until(() => Has("Решено"), "Результат задачи");
        await Press("К списку задач");
        Check(Has("✓ Решено") && Has("Решено 1 из 1") && Button("В школу") != null, "REG-10 отметка");
        await Shot("Tasks-Empty");
        await Press("В меню"); await Press("Задачки");
        Check(Has("✓ Решено"), "REG-01 отметка");
        await Press("Ход"); await Move(new(2, 3));
        await Press("Следующая задача"); await Move(new(2, 3));
        await Press("В меню"); await Press("Профили");
        await Press("Луч"); await Press("Новый игрок");
        Find<TextBox>().Single().Text = "Волна";
        await Press("Создать профиль"); await Press("Продолжить  →"); await Press("Задачки");
        Check(Has("Решено 0 из 1") && !Has("✓ Решено"), "REG-07 второй профиль");
        await Press("В меню"); await Press("Профили"); await Press("Волна"); await Press("Луч");
        await Press("Продолжить  →");
        List<WeakReference> oldFields = [];
        for (int i = 0; i < 5; i++)
        {
            await Press("Ход"); await Press("В меню");
            await Press("Тренировка"); await Press("1 · Начальный"); await Press("Начать тренировку");
            await Until(() => Find<Paper>().Length == 1, "training");
            // Ставим выход в очередь при завершении записи, до обработки ответа.
            void Leave(object sender, DependencyPropertyChangedEventArgs e)
            {
                if (!panel.IsEnabled) return;
                panel.IsEnabledChanged -= Leave;
                panel.Dispatcher.InvokeAsync(() =>
                {
                    var peer = new System.Windows.Automation.Peers.ButtonAutomationPeer(Button("В меню")!);
                    ((System.Windows.Automation.Provider.IInvokeProvider)peer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Invoke)!).Invoke();
                }, System.Windows.Threading.DispatcherPriority.Send);
            }
            panel.IsEnabledChanged += Leave;
            await Move(new(8, 6));
            await Until(() => Button("Задачки") != null, "exit");
            await Press("Задачки"); Check(Has("Решено 1 из 1"), "REG-07 первый профиль");
            await Press("Ход");
            oldFields.Add(new WeakReference(BoardView));
            await Press("В меню");
        }
        await Press("Разбор партий");
        Check(Find<TextBlock>().Count(x => x.Text.Contains("Ходов 1   •")) == 5, "REG-09 отмена бота");
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        Check(oldFields.All(w => !w.IsAlive), "REG-09 освобождение экранов");
        Console.WriteLine("REG-07,09,10 independent profiles, navigation, exhausted queue PASS");
        window.Close();
    }
    static async Task Series(Lesson[] lessons)
    {
        await Press("Задачки");
        Check(Has("Решено 0 из 99"), "REG-11 полный курс");
        await Shot("Tasks-Before");
        await Press("Ход");
        int count = 0;
        foreach (var lesson in lessons.SelectMany(l => l.Solo is null ? new[] { l } : new[] { l, l.Solo }))
        {
            if (count != 0) await Press("Следующая задача");
            Check(Has(lesson.Name), "REG-02 " + lesson.Name);
            await PlayRoute(lesson, false);
            await Move(Lesson.Point(lesson.Sample));
            if (lesson.Kind == "fork") await ContinueFork(lesson);
            await Until(() => Button("Следующая задача") != null, "REG-02 " + lesson.Id);
            Check(Has("Решено"), "REG-01");
            if (++count == 1) await Shot("Tasks-Result");
            if (count == 10) Console.WriteLine("REG-01,02 ten consecutive puzzles PASS");
        }
        await Press("К списку задач");
        Check(Has("Решено 99 из 99") && Has("✓ Решено"), "REG-02 полный список");
        await Shot("Tasks-After");
        var store = new Store(file("data"));
        var before = JsonSerializer.Serialize(store.Load());
        await Press("Контур"); await Move(new(3, 4));
        await Press("Попробовать ещё раз"); await Move(new(3, 4));
        await Press("К списку задач");
        Check(before == JsonSerializer.Serialize(store.Load()), "REG-08 повтор");
        await Press("В меню");
        Console.WriteLine($"REG-02 {count} puzzles and REG-08 repeat PASS");
    }
}
