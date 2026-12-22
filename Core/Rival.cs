namespace Dots;

public sealed record Rival(int Id, int Number, string Name, string Phrase, string Change,
    int Radius, double Attack, double Defense, int Width, double Noise, int? Legacy = null)
{
    public string Title => $"{Number} · {Name}";
    public static IReadOnlyList<Rival> All { get; } = Array.AsReadOnly<Rival>([
        new(101,1,"Начальный","Ставлю точки рядом с другими.","Первый шаг. Часто выбираю ход наугад среди соседних точек.",0,0,0,24,6,0),
        new(102,2,"Искатель","Иногда замечаю, где можно взять точку.","Начинаю искать захват рядом с последним ходом.",2,.21,.05,24,5.3),
        new(103,3,"Следопыт","Ищу, где замкнуть контур.","Чаще замечаю захваты и смотрю чуть дальше.",3,.37,.14,26,4.6),
        new(104,4,"Защитник","Проверяю, не грозит ли мне захват.","Чаще закрываю последний выход и сравниваю захваты.",4,.50,.34,28,4),
        new(105,5,"Дозорный","Слежу за несколькими группами точек.","Проверяю больше ходов и чаще спасаю свои точки.",6,.64,.52,30,3.3),
        new(106,6,"Разведчик","Ищу опасность и вдали от последнего хода.","Чаще замечаю угрозы на другом краю поля.",10,.77,.70,32,2.6),
        new(107,7,"Тактик","Стараюсь не пропустить захват или угрозу.","Осматриваю всё поле, но иногда упускаю ход.",400,.90,.86,34,1.9),
        new(108,8,"Средний","Сперва ищу захват, затем защиту.","Проверяю угрозы без случайных пропусков.",400,1,1,24,1,1),
        new(109,9,"Стратег","Пробую создать угрозу на следующий ход.","Если нет срочных ходов, проверяю продолжения нескольких вариантов.",400,1,1,22,1),
        new(110,10,"Старший","Ищу двойные угрозы и проверяю ответы.","Сравниваю больше продолжений и проверяю, что будет после защиты.",400,1,1,72,1,2)
    ]);
    public static Rival? Resolve(int format, int id) => format switch
    {
        1 => All.FirstOrDefault(x => x.Legacy == id),
        2 => All.FirstOrDefault(x => x.Id == id),
        _ => null
    };

    // Резерв при исчерпании времени в живой игре. Только окрестности последних ходов.
    public static P? Nearby(Board b, CancellationToken ct)
    {
        return b.Moves.AsEnumerable().Reverse()
            .SelectMany(a => { ct.ThrowIfCancellationRequested(); return Board.Dir.Select(d => a + d); })
            .Where(b.Legal).Distinct().Take(24)
            .OrderByDescending(a => Board.Dir.Count(d => b.Active(a + d) != 0))
            .Select(a => (P?)a).FirstOrDefault() ?? b.LegalMoves().Select(p => (P?)p).FirstOrDefault();
    }

    public P? Choose(Board b, int seed, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (Legacy is int level) return Tactics.Bot(b, level, seed, ct);
        int c = b.Turn, other = 3 - c;
        Random random = new(seed);
        var last = b.Moves.LastOrDefault(new P(b.W / 2, b.H / 2));
        int Distance(P p) => Math.Max(Math.Abs(p.X - last.X), Math.Abs(p.Y - last.Y));
        // Пропуск относится к отдельному кандидату. Обе стороны проверяются на той же позиции.
        (P point, int gain) Scan(int side, double attention)
        {
            (P point, int gain) best = default;
            foreach (var p in Tactics.Candidates(b, side, ct).Take(256))
            {
                ct.ThrowIfCancellationRequested();
                double chance = Distance(p) <= Radius ? attention : attention * attention;
                if (random.NextDouble() >= chance) continue;
                int gain = Tactics.Gain(b, p, side);
                if (gain > best.gain) best = (p, gain);
                if (gain > 0 && (Number < 4 || side == other)) break;
            }
            return best;
        }
        var attack = Scan(c, Attack);
        if (Number == 9 && attack.gain == 0 && Tactics.Win(b, other, ct) is P urgent) return urgent;
        var block = Number == 9 ? default : Scan(other, Defense);
        if (Number is >= 4 and <= 7 && block.gain > attack.gain) return block.point;
        if (attack.gain > 0) return attack.point;
        if (block.gain > 0) return block.point;

        var options = b.Stones.Keys.SelectMany(p => Board.Dir.Select(d => p + d)).Where(b.Legal).Distinct()
            .OrderBy(p => { ct.ThrowIfCancellationRequested(); return random.NextDouble() + (Distance(p) > Radius ? .35 : 0); }).Take(Width);
        P? best = null;
        double high = double.NegativeInfinity;
        foreach (var p in options)
        {
            ct.ThrowIfCancellationRequested();
            double score = random.NextDouble() * Noise;
            foreach (var d in Board.Dir)
                score += b.Active(p + d) switch { 0 => 0, var s when s == c => .65, _ => 1 };
            if (Number == 9)
            {
                var copy = b.Copy(); copy.Play(p);
                if (copy.Active(p) == 0) score -= 20;
                else score += 6 * Tactics.Candidates(copy, c, ct).Take(96).Where(q =>
                {
                    ct.ThrowIfCancellationRequested(); return Tactics.Gain(copy, q, c) > 0;
                }).Take(2).Count();
            }
            if (score > high) { high = score; best = p; }
        }
        return best ?? b.LegalMoves().OrderBy(Distance).Cast<P?>().FirstOrDefault();
    }
}
