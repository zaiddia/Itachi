using Itachi.Core.Planning;
using Itachi.Core.Store;

namespace Itachi.Core.Mind;

public sealed record Brief(string Greeting, string Spoken, Scene Scene, bool Serious);

/// <summary>
/// Writes briefings from state. Every clause is there because a fact put it there; with nothing to say it says so.
/// Humour is rationed: never when something is urgent, at most once a day, and no line twice in a row.
/// </summary>
public sealed class Briefer(Settings settings, Db db, IClock clock)
{
    string Sir => settings.Get("address", "señor");
    string Pick(string slot, params string[] options)
    {
        var last = db.Scalar("SELECT count FROM spoken WHERE key=$k", new { k = "line." + slot }) as long? ?? -1;
        var next = (last + 1) % options.Length;
        db.Exec("INSERT INTO spoken(key,at,count) VALUES($k,0,$next) ON CONFLICT(key) DO UPDATE SET count=$next", new { k = "line." + slot, next });
        return options[next];
    }

    public string Hello(DateTimeOffset now) => now.LocalDateTime.Hour switch { < 5 => "¿Aún despierto?", < 12 => "Buenos días", < 17 => "Buenas tardes", _ => "Buenas noches" };
    bool MayJoke(bool serious) => !serious && settings.Flag("humour", true) && (db.Scalar("SELECT at FROM spoken WHERE key='joke'") as long? ?? 0) < clock.Now.AddHours(-20).ToUnixTimeMilliseconds();
    string Joke(params string[] o) { db.Exec("INSERT INTO spoken(key,at,count) VALUES('joke',$now,1) ON CONFLICT(key) DO UPDATE SET at=$now", new { now = clock.Now }); return Pick("joke", o); }

    public Brief Start(Plan plan, List<Issue> issues, string? cloudNote, DateTimeOffset? lastSeen)
    {
        var now = clock.Now; var top = issues.Where(i => i.Severity != Severity.Info).ToList(); var serious = top.Any(i => i.Severity == Severity.Urgent);
        var hello = $"{Hello(now)}, {Sir}.";
        var said = new List<string> { hello };
        var today = plan.On(now.LocalDateTime.Date).GroupBy(b => b.Task).Select(g => plan.For(g.Key)!).ToList();
        if (cloudNote != null) said.Add(cloudNote);
        if (top.Count > 0) said.Add($"{(top.Count == 1 ? "Una cosa necesita" : $"{Count(top.Count)} cosas necesitan")} tu atención. {top[0].What} {top[0].Recommend}");
        if (today.Count > 0) said.Add(top.Count > 0 ? $"Después de eso: {Quote(today[0].Task.Title)}{(today.Count > 1 ? $", y luego {Phrase.List(today.Skip(1).Take(1).Select(t => Quote(t.Task.Title)))}" : "")}." : $"El día está bastante claro: {Phrase.List(today.Take(2).Select(t => Quote(t.Task.Title)))}.");
        else if (top.Count == 0) said.Add(plan.Outlooks.Count == 0 ? "Mi lista está vacía por ahora. Cuéntame en qué trabajas y yo le sigo la pista." : "Hoy no hay nada obligatorio.");
        if (top.Count == 0 && today.Count > 0 && MayJoke(serious)) said.Add(Joke("Un día sospechosamente manejable.", "Lo revisé dos veces. De verdad es así de razonable.", "Yo lo disfrutaría mientras dure."));
        return new(hello, string.Join(" ", said), Mission(plan, issues, hello), serious);
    }

    public Scene Mission(Plan plan, List<Issue> issues, string? hello = null)
    {
        var now = clock.Now; var r = Routine.From(settings); var day = now.LocalDateTime.Date;
        var parts = new List<Part> { new Headline(hello ?? $"{Hello(now)}.", now.LocalDateTime.ToString("dddd d 'de' MMMM", Spanish.Culture)) };
        var blocks = plan.On(day).ToList();
        var items = new List<AgendaItem>();
        foreach (var i in issues.Where(i => i.Severity != Severity.Info).Take(2)) items.Add(new(i.What, i.Critical is { } c && c > now ? (c.LocalDateTime.Date == day ? "antes de " + Phrase.Hour(c) : Phrase.Before(c, now)) : "ahora", i.Recommend, "warn"));
        foreach (var b in blocks.GroupBy(b => b.Task).Take(4 - items.Count)) items.Add(new(b.First().Title, Phrase.Clock(b.Min(x => x.Start)), Note(plan.For(b.Key), now)));
        if (items.Count > 0) parts.Add(new Agenda([.. items]));
        else parts.Add(new Notice(plan.Outlooks.Count == 0 ? "Todavía no hay proyectos. Di “nuevo video” y un título para empezar." : "Hoy no hay nada obligatorio.", "quiet"));
        if (blocks.Count > 0)
        {
            var from = blocks.Min(b => b.Start); var to = blocks.Max(b => b.End); var end = new DateTimeOffset(day + r.End.ToTimeSpan(), now.Offset);
            parts.Add(new Timeline(from < now ? from : now, to > end ? to : end, [.. blocks.Take(8).Select(b => new Mark(b.Start, b.End, b.Title))]));
        }
        return new("mission", [.. parts], Seconds: 24);
    }

    static string? Note(Outlook? o, DateTimeOffset now) => o == null ? null : o.Late ? "Con retraso" : o.MustFinish is { } d && d - now < TimeSpan.FromDays(6) ? $"Se necesita para {Phrase.Day(d, now)}" : $"Cerca de {Phrase.Length(o.Task.Estimate)}";
    static string Quote(string s) => char.ToLowerInvariant(s[0]) + s[1..];
    static string Count(int n) => n switch { 2 => "Dos", 3 => "Tres", 4 => "Cuatro", _ => n.ToString() };

    public string Nudge(Intervention i)
    {
        var now = clock.Now; var t = Quote(i.Task.Task.Title); var time = Phrase.Now(now); var later = char.ToLowerInvariant(time[0]) + time[1..]; var serious = i.Task.Task.Hard && i.Task.Late;
        var effect = i.Task.Late ? "Ya le está quitando tiempo a su fecha límite." : i.Task.MustFinish is { } d ? $"Si lo dejas, se retrasa lo que vence {Phrase.Day(d, now)}." : "";
        return i.Push switch
        {
            Push.Remind => MayJoke(serious) ? Joke($"{time}, {Sir}. Admiro tu dedicación a esto, pero todavía te falta {t}. {effect}", $"{time}, {Sir}. El próximo episodio puede esperar. Tu plan de {t}, no tanto. {effect}", $"Una observación amable, {Sir}: {later}, y querías {t}. {effect}") : $"{Sir.ToUpperInvariant()[0] + Sir[1..]}, {later}. Todavía te falta {t}. {effect}".Trim(),
            Push.Intervene => $"{time}. Estoy preparando lo que necesitas para {t}. Di “diez minutos” si quieres un poco más.",
            _ => $"{time}, así que pauso esto y abro tu trabajo, como acordamos. Di “deshaz” y lo regreso.",
        };
    }

    public Brief Evening(Plan plan, List<WorkTask> doneToday)
    {
        var now = clock.Now; var tomorrow = plan.On(now.LocalDateTime.Date.AddDays(1)).GroupBy(b => b.Task).Select(g => g.First().Title).ToList();
        var late = plan.Outlooks.Where(o => o.Late).ToList();
        var said = doneToday.Count switch
        {
            0 => "Hoy no se marcó nada como hecho.",
            1 => $"Terminaste {Quote(doneToday[0].Title)}.",
            _ => $"Hoy terminaste {doneToday.Count} cosas, entre ellas {Quote(doneToday[0].Title)}.",
        };
        if (tomorrow.Count > 0) said += $" Mañana empieza con {Quote(tomorrow[0])}.";
        if (late.Count > 0) said += $" {late[0].Task.Title} todavía necesita una decisión.";
        else if (doneToday.Count > 2 && MayJoke(false)) said += " " + Joke($"Eficiencia notable la de hoy, {Sir}.", "No tengo nada de qué quejarme. Es inquietante.");
        var parts = new List<Part> { new Headline("Eso es todo por hoy.", said) };
        if (tomorrow.Count > 0) parts.Add(new Agenda([.. tomorrow.Take(4).Select(t => new AgendaItem(t, null, null))], "Mañana"));
        return new("", said, new("mission", [.. parts], Seconds: 14), late.Count > 0);
    }
}
