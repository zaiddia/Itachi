using Itachi.Core.Store;

namespace Itachi.Core.Planning;

public sealed record Span(DateTimeOffset Start, DateTimeOffset End) { public double Minutes => (End - Start).TotalMinutes; }
public sealed record Routine(TimeOnly Home, TimeOnly Start, TimeOnly End)
{
    public static Routine From(Settings s) => new(s.Time("routine.home", "13:00"), s.Time("routine.start", "15:00"), s.Time("routine.end", "21:00"));
    public bool Personal(DateTimeOffset t) { var c = TimeOnly.FromDateTime(t.LocalDateTime); return c >= Home && c < Start; }
    public bool Working(DateTimeOffset t) { var c = TimeOnly.FromDateTime(t.LocalDateTime); return c >= Start && c < End; }
}

/// <summary>The owner's real working time: routine hours minus calendar commitments. All scheduling arithmetic happens here.</summary>
public sealed class WorkTime(Routine routine, IReadOnlyList<Span> busy)
{
    static DateTimeOffset At(DateTime day, TimeOnly t) { var d = day.Date + t.ToTimeSpan(); return new(d, TimeZoneInfo.Local.GetUtcOffset(d)); }

    public IEnumerable<Span> Day(DateTime day)
    {
        var end = routine.End > routine.Start ? At(day, routine.End) : At(day.AddDays(1), routine.End);
        var cur = At(day, routine.Start);
        foreach (var b in busy.Where(b => b.End > cur && b.Start < end).OrderBy(b => b.Start))
        {
            if (b.Start > cur) yield return new(cur, b.Start);
            if (b.End > cur) cur = b.End;
        }
        if (cur < end) yield return new(cur, end);
    }

    public IEnumerable<Span> From(DateTimeOffset t)
    {
        for (int i = 0; i < 120; i++)
            foreach (var s in Day(t.LocalDateTime.Date.AddDays(i)))
                if (s.End > t) yield return s.Start >= t ? s : new(t, s.End);
    }

    public double Between(DateTimeOffset a, DateTimeOffset b) => b <= a ? 0 : From(a).TakeWhile(s => s.Start < b).Sum(s => ((s.End < b ? s.End : b) - s.Start).TotalMinutes);

    /// <summary>The latest moment work can start and still finish by <paramref name="by"/>.</summary>
    public DateTimeOffset Back(DateTimeOffset by, double minutes)
    {
        for (int i = 0; i < 120; i++)
            foreach (var s in Day(by.LocalDateTime.Date.AddDays(-i)).Reverse())
            {
                if (s.Start >= by) continue;
                var end = s.End < by ? s.End : by;
                var have = (end - s.Start).TotalMinutes;
                if (have >= minutes) return end.AddMinutes(-minutes);
                minutes -= have;
            }
        return by.AddDays(-120);
    }
}

public sealed record Block(string Task, string Title, DateTimeOffset Start, DateTimeOffset End);
public sealed record Outlook(WorkTask Task, DateTimeOffset Finish, DateTimeOffset? MustFinish, DateTimeOffset? MustStart, double? SlackMinutes, string[] BlockedBy)
{
    public bool Late => SlackMinutes < 0;
}
public sealed record Plan(DateTimeOffset At, List<Block> Blocks, List<Outlook> Outlooks, double OpenMinutes)
{
    /// <summary>Ready tasks whose project misses a date if nothing more gets done today, most urgent first.</summary>
    public List<Outlook> NeedsToday { get; init; } = [];
    public IEnumerable<Block> On(DateTime day) => Blocks.Where(b => b.Start.LocalDateTime.Date == day.Date);
    public Outlook? For(string id) => Outlooks.FirstOrDefault(o => o.Task.Id == id);
}

/// <summary>
/// Deterministic, dependency-aware scheduling. No language model decides what is due: it is arithmetic over tasks,
/// learned durations and free time, so the same facts always give the same answer and every answer can be explained.
/// </summary>
public static class Planner
{
    const double Overhead = 1.15;       // switching, breaks, small surprises
    const int ReplyHours = 24;          // a brand rarely answers sooner
    static double Minutes(WorkTask t) => Math.Max(5, t.Estimate * Overhead);

    public static Plan Make(DateTimeOffset now, IReadOnlyList<WorkTask> tasks, IReadOnlyList<(string Task, string Needs)> deps, WorkTime time)
    {
        var plan = Pass(now, tasks, deps, time);
        var midnight = now.LocalDateTime.Date.AddDays(1);
        var idle = Pass(new(midnight, TimeZoneInfo.Local.GetUtcOffset(midnight)), tasks, deps, time);
        // A task matters today if doing nothing until tomorrow makes it, or anything in its project, late.
        var lost = idle.Outlooks.Where(o => o.Late).SelectMany(o => new[] { o.Task.Id, o.Task.Project }).OfType<string>().ToHashSet();
        return plan with { NeedsToday = [.. plan.Outlooks.Where(o => o.Task.Actor == Actor.Owner && o.Task.Status != Status.Waiting && o.BlockedBy.Length == 0 && (lost.Contains(o.Task.Id) || o.Task.Project is { } p && lost.Contains(p)))] };
    }

    static Plan Pass(DateTimeOffset now, IReadOnlyList<WorkTask> tasks, IReadOnlyList<(string Task, string Needs)> deps, WorkTime time)
    {
        var open = tasks.Where(t => t.Open).ToDictionary(t => t.Id);
        var needs = deps.Where(d => open.ContainsKey(d.Task) && open.ContainsKey(d.Needs)).ToLookup(d => d.Task, d => d.Needs);
        var feeds = deps.Where(d => open.ContainsKey(d.Task) && open.ContainsKey(d.Needs)).ToLookup(d => d.Needs, d => d.Task);

        // Backward: the latest each task may finish and start so that nothing after it slips.
        var mustEnd = new Dictionary<string, DateTimeOffset?>(); var mustStart = new Dictionary<string, DateTimeOffset?>();
        DateTimeOffset? Latest(string id)
        {
            if (mustEnd.TryGetValue(id, out var known)) return known;
            var t = open[id]; var e = t.Due;
            foreach (var f in feeds[id]) { Latest(f); if (mustStart[f] is { } s && (e == null || s < e)) e = s; }
            mustEnd[id] = e;
            mustStart[id] = e is not { } end ? null : t.Actor switch { Actor.Owner => time.Back(end, Minutes(t)), Actor.Other => end.AddHours(-ReplyHours), _ => end.AddMinutes(-Minutes(t)) };
            return e;
        }
        foreach (var id in open.Keys) Latest(id);

        // Forward: one owner, one thing at a time, most urgent ready task first.
        var finish = new Dictionary<string, DateTimeOffset>(); var blocks = new List<Block>();
        var left = open.Values.ToList(); var cursor = now;
        while (left.Count > 0)
        {
            var ready = left.Where(t => needs[t.Id].All(finish.ContainsKey)).ToList();
            if (ready.Count == 0) break; // cycles are refused on entry; this only guards hand-edited data
            DateTimeOffset Free(WorkTask t) => needs[t.Id].Select(n => finish[n]).Append(now).Max();
            foreach (var t in ready.Where(t => t.Actor != Actor.Owner || t.Status == Status.Waiting).ToList())
            {
                finish[t.Id] = t.Actor == Actor.Other || t.Status == Status.Waiting ? Free(t).AddHours(ReplyHours) : Free(t).AddMinutes(Minutes(t));
                left.Remove(t); ready.Remove(t);
            }
            if (ready.Count == 0) continue;
            var soon = ready.Where(t => Free(t) <= cursor).ToList();
            if (soon.Count == 0) { cursor = ready.Min(Free); continue; }
            var pick = soon.OrderByDescending(t => t.Status == Status.Doing).ThenBy(t => mustStart[t.Id] ?? DateTimeOffset.MaxValue).ThenByDescending(t => t.Weight).ThenBy(t => t.Created).First();
            var todo = Minutes(pick);
            foreach (var s in time.From(cursor))
            {
                var take = Math.Min(todo, s.Minutes);
                if (take < 1) continue;
                blocks.Add(new(pick.Id, pick.Title, s.Start, s.Start.AddMinutes(take)));
                todo -= take; cursor = s.Start.AddMinutes(take);
                if (todo < 1) break;
            }
            finish[pick.Id] = cursor;
            left.Remove(pick);
        }

        var looks = open.Values.Select(t =>
        {
            var f = finish.GetValueOrDefault(t.Id, now.AddYears(1));
            double? slack = mustEnd[t.Id] is { } e ? f <= e ? time.Between(f, e) : -Math.Max(1, t.Actor == Actor.Owner ? time.Between(e, f) : (f - e).TotalMinutes) : null;
            return new Outlook(t, f, mustEnd[t.Id], mustStart[t.Id], slack, [.. needs[t.Id]]);
        }).OrderBy(o => o.MustStart ?? DateTimeOffset.MaxValue).ToList();
        return new(now, blocks, looks, open.Values.Where(t => t.Actor == Actor.Owner).Sum(Minutes));
    }

    /// <summary>“What happens if I delay this?” Runs the same planner on a changed copy; nothing is saved.</summary>
    public static List<(WorkTask Task, DateTimeOffset Was, DateTimeOffset Now, bool BecomesLate)> Compare(Plan before, Plan after) =>
        [.. after.Outlooks.Select(a => (a, b: before.For(a.Task.Id))).Where(x => x.b != null && (x.a.Finish - x.b.Finish).TotalMinutes > 15 || x.b is { Late: false } && x.a.Late)
            .Select(x => (x.a.Task, x.b!.Finish, x.a.Finish, !x.b.Late && x.a.Late))];
}

public enum Severity { Info, Attention, Urgent }

/// <summary>The seven answers every warning owes the owner.</summary>
public sealed record Issue(string Key, Severity Severity, string What, string Why, DateTimeOffset? Critical, string[] Affected, string Recommend, string? ICan, string? YouMust);

public sealed record Surroundings(double? FreeGb = null, IReadOnlyList<(string Id, string Detail)>? BrokenConnectors = null);

public sealed class Predictor(Memory memory)
{
    static string When(DateTimeOffset t, DateTimeOffset now) => Phrase.Day(t, now);

    public List<Issue> Look(Plan plan, List<Deal> deals, List<Payment> payments, Surroundings around)
    {
        var now = plan.At; var found = new List<Issue>();

        // One issue per late chain, described by its end point and the step that has to move.
        foreach (var chain in plan.Outlooks.Where(o => o.Late && o.Task.Due != null))
        {
            var project = memory.ById(chain.Task.Project)?.Name;
            var upstream = plan.Outlooks.Where(o => o.Task.Project != null && o.Task.Project == chain.Task.Project).ToList();
            var next = upstream.Where(o => o.BlockedBy.Length == 0).OrderBy(o => o.MustStart).FirstOrDefault() ?? chain;
            var flexible = plan.Outlooks.Where(o => o.Task.Project != chain.Task.Project && !o.Task.Hard && o.Task.Actor == Actor.Owner && o.Finish < chain.Finish).OrderBy(o => o.Task.Weight).FirstOrDefault();
            var over = TimeSpan.FromMinutes(-chain.SlackMinutes!.Value);
            found.Add(new($"late:{chain.Task.Id}", chain.Task.Hard || (chain.Task.Due - now) < TimeSpan.FromDays(2) ? Severity.Urgent : Severity.Attention,
                $"{project ?? chain.Task.Title} va camino a no cumplir su fecha, {When(chain.Task.Due!.Value, now)}.",
                $"Queda trabajo por {Phrase.Length(upstream.Where(o => o.Task.Actor == Actor.Owner).Sum(o => o.Task.Estimate) is var m and > 0 ? m : chain.Task.Estimate)} y se pasa por {Phrase.Length(over.TotalMinutes)} de tiempo de trabajo.",
                next.MustStart, [.. upstream.Where(o => o.Late).Select(o => o.Task.Title)],
                flexible != null ? $"Mueve “{flexible.Task.Title}” para después y empieza con “{next.Task.Title}”." : $"Empieza “{next.Task.Title}” ahora, o pide una fecha posterior.",
                flexible != null ? "Puedo reacomodar el trabajo flexible." : chain.Task.Hard ? "Puedo redactar una nota para pedir más tiempo." : "Puedo mover la fecha.", next.Task.Actor == Actor.Owner ? next.Task.Title : null));
        }

        // Tight but still possible: warn while it is cheap to fix.
        foreach (var o in plan.Outlooks.Where(o => !o.Late && o.Task.Due is { } d && d - now < TimeSpan.FromDays(3) && o.SlackMinutes < 90 && o.Task.Actor == Actor.Owner))
            found.Add(new($"tight:{o.Task.Id}", Severity.Attention, $"A {memory.ById(o.Task.Project)?.Name ?? o.Task.Title} casi no le queda margen {Phrase.Before(o.Task.Due!.Value, now)}.", $"Solo quedan {Phrase.Length(o.SlackMinutes!.Value)} de margen.", o.MustStart, [o.Task.Title], "Deja el día de hoy libre para eso.", "Puedo proteger ese tiempo.", null));

        foreach (var o in plan.Outlooks.Where(o => o.Task.Stage == "thumbnail" && o.MustFinish is { } e && e - now < TimeSpan.FromHours(30)))
            found.Add(new($"thumb:{o.Task.Id}", Severity.Attention, $"{memory.ById(o.Task.Project)?.Name ?? "La próxima publicación"} todavía no tiene miniatura.", "Es lo último que quieres hacer con prisa.", o.MustStart, [o.Task.Title], "Hazla antes de la exportación final.", "Puedo reunir ideas de referencia.", "Elegir el diseño"));

        foreach (var o in plan.Outlooks.Where(o => (o.Task.Stage == "approval" || o.Task.Status == Status.Waiting) && now - o.Task.Updated > TimeSpan.FromDays(2) && o.BlockedBy.Length == 0))
            found.Add(new($"waiting:{o.Task.Id}", Severity.Attention, $"Sigue en espera{(o.Task.WaitingOn is { } w ? " de " + w : "")}: {o.Task.Title}.", $"Sin movimiento desde hace {(int)(now - o.Task.Updated).TotalDays} días.", o.MustFinish, [o.Task.Title], "Envía un recordatorio breve.", "Puedo redactarlo.", "Aprobar el envío"));

        foreach (var d in deals)
        {
            var brand = memory.ById(d.Brand)?.Name ?? "Un patrocinador";
            if (d.LastInbound is { } i && (d.LastOutbound == null || d.LastOutbound < i) && now - i > TimeSpan.FromHours(20))
                found.Add(new($"reply:{d.Id}:{i.ToUnixTimeSeconds()}", now - i > TimeSpan.FromDays(3) ? Severity.Urgent : Severity.Attention, $"{brand} espera tu respuesta.", $"Su último mensaje llegó {Phrase.Ago(i, now)}.", null, [], "Responde hoy.", "Puedo redactar una respuesta.", "Aprobar el envío"));
            if (d.Certainty != Certainty.Confirmed)
                found.Add(new($"confirm:{d.Id}:{d.Deadline?.ToUnixTimeSeconds()}", Severity.Info, $"Las condiciones de {brand} no están confirmadas.", "Las leí en un mensaje, así que las trato como una propuesta.", d.Deadline, [], "Revisa los entregables y la fecha.", null, "Confirmarlas o corregirlas"));
            if (d.Certainty == Certainty.Confirmed && d.Deadline is { } dl && d.Project == null)
                found.Add(new($"unplanned:{d.Id}", Severity.Attention, $"{brand} tiene fecha límite, pero todavía no tiene video.", $"Vence {When(dl, now)}.", dl.AddDays(-5), [], "Elige el video para esto.", "Puedo armar el plan de producción.", "Elegir el concepto"));
        }

        foreach (var p in payments.Where(p => p.Due < now))
            found.Add(new($"pay:{p.Id}", now - p.Due > TimeSpan.FromDays(14) ? Severity.Urgent : Severity.Attention, $"{memory.ById(deals.FirstOrDefault(d => d.Id == p.Deal)?.Brand)?.Name ?? "Un patrocinador"} no ha pagado {Phrase.Money(p.Amount, p.Currency)}.", $"Venció {Phrase.Ago(p.Due!.Value, now)}, y no tengo prueba del pago.", null, [], "Envía un recordatorio de pago.", "Puedo redactarlo.", "Aprobar el envío, o avisarme que ya llegó"));

        if (around.FreeGb is < 25 and var gb)
            found.Add(new("disk", gb < 10 ? Severity.Urgent : Severity.Attention, $"Solo quedan {gb:0} GB libres en tu disco de trabajo.", "Un render puede fallar a la mitad si no hay espacio para sus archivos.", null, [], "Limpia carpetas de renders viejos antes de la próxima exportación.", "Puedo listar las carpetas más grandes.", "Elegir qué borrar"));
        foreach (var (id, detail) in around.BrokenConnectors ?? [])
            found.Add(new($"connector:{id}", Severity.Attention, $"{id} dejó de sincronizarse.", detail, null, [], "Vuelve a conectarlo.", null, "Iniciar sesión de nuevo"));

        return [.. found.OrderByDescending(f => f.Severity).ThenBy(f => f.Critical ?? DateTimeOffset.MaxValue)];
    }
}

/// <summary>Small human phrasings shared by speech and screen.</summary>
public static class Phrase
{
    static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
    /// <summary>The hour inside a sentence: "las 5 PM", "la 1 PM".</summary>
    public static string Hour(DateTimeOffset t) => (t.LocalDateTime.Hour % 12 == 1 ? "la " : "las ") + Clock(t);
    /// <summary>"Son las 5 PM", "Es la 1 PM".</summary>
    public static string Now(DateTimeOffset t) => (t.LocalDateTime.Hour % 12 == 1 ? "Es " : "Son ") + Hour(t);
    /// <summary>"antes de mañana", "antes del viernes".</summary>
    public static string Before(DateTimeOffset t, DateTimeOffset now) => Day(t, now) is var d && d.StartsWith("el ") ? "antes del " + d[3..] : "antes de " + d;
    public static string Clock(DateTimeOffset t) => t.LocalDateTime.Minute == 0 ? t.LocalDateTime.ToString("h tt", C) : t.LocalDateTime.ToString("h:mm tt", C);
    public static string Day(DateTimeOffset t, DateTimeOffset now)
    {
        var days = (t.LocalDateTime.Date - now.LocalDateTime.Date).Days;
        return days switch { 0 => "hoy", 1 => "mañana", -1 => "ayer", > 1 and < 7 => "el " + t.LocalDateTime.ToString("dddd", Itachi.Core.Mind.Spanish.Culture), _ => "el " + t.LocalDateTime.ToString("d 'de' MMMM", Itachi.Core.Mind.Spanish.Culture) };
    }
    public static string Length(double minutes)
    {
        var m = (int)Math.Round(Math.Max(1, minutes));
        if (m < 60) return m == 1 ? "un minuto" : $"{m} minutos";
        var h = Math.Round(m / 30.0) / 2;
        return h == 1 ? "una hora" : h == 1.5 ? "una hora y media" : h % 1 == 0 ? $"{h:0} horas" : $"{Math.Floor(h):0} horas y media";
    }
    public static string Ago(DateTimeOffset t, DateTimeOffset now) { var d = now - t; return d.TotalHours < 1 ? "hace un momento" : d.TotalHours < 1.5 ? "hace una hora" : d.TotalHours < 20 ? $"hace {d.TotalHours:0} horas" : d.TotalDays < 1.8 ? "ayer" : $"hace {d.TotalDays:0} días"; }
    public static string Money(double a, string? c) => (c?.ToUpperInvariant()) switch { "INR" => "₹" + a.ToString("N0", new System.Globalization.CultureInfo("en-IN")), "USD" => "$" + a.ToString("N0", C), "EUR" => "€" + a.ToString("N0", C), "GBP" => "£" + a.ToString("N0", C), _ => $"{a.ToString("N0", C)} {c}" };
    public static string List(IEnumerable<string> items) { var a = items.ToArray(); return a.Length switch { 0 => "", 1 => a[0], 2 => $"{a[0]}{And(a[1])}{a[1]}", _ => string.Join(", ", a[..^1]) + And(a[^1]) + a[^1] }; }
    /// <summary>"y" becomes "e" before the same sound: "audio e imagen".</summary>
    static string And(string next) => System.Text.RegularExpressions.Regex.IsMatch(next, @"^\W*h?[iíIÍ](?![aeoáéó])") ? " e " : " y ";
}
