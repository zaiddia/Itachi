using System.Text.RegularExpressions;
using Itachi.Core;
using Itachi.Core.Guardian;
using Itachi.Core.Mind;
using Itachi.Hands;

namespace Itachi.Service;

/// <summary>Seeing the window the owner is working in, and scrolling, choosing and pressing in it on a plain sentence.</summary>
public sealed partial class Assistant
{
    static string Trim(string s, int n = 60) => s.Length <= n ? s : s[..(n - 1)].TrimEnd() + "…";
    static readonly Regex Nth = new(@"^(?:the |no\.? |number )?(?<n>first|1st|one|1|pehl[aie]|पहल[ाीे]|second|2nd|two|2|d(?:oo|u)sr[aie]|दूसर[ाीे]|third|3rd|three|3|teesr[aie]|तीसर[ाीे]|fourth|4th|four|4|chauth[aie]|चौथ[ाीे]|fifth|5th|five|5|last|aakhri|आखिरी)(?: (?:wal[aie]|वाल[ाीे]|video|vidio|result|link|one|वीडियो|विडियो|लिंक))*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static int Place(string s) { s = s.ToLowerInvariant(); bool A(params string[] p) => p.Any(x => s.StartsWith(x.Normalize())); return A("first", "1", "one", "peh", "पह") ? 0 : A("sec", "2", "two", "du", "doo", "दू") ? 1 : A("thi", "3", "thr", "tee", "ती") ? 2 : A("fo", "4", "cha", "चौ") ? 3 : A("fif", "5", "fiv") ? 4 : -1; }

    /// <summary>The titles a page offers, without its menus: what "the first video" counts through.</summary>
    static List<Target> Titles(Sight s) => [.. s.Things.Where(t => t.Kind == "link" && (t.Name.Length >= 15 || t.H > 60))];

    /// <summary>Finds what the owner described in the window they are working in, scrolling down for it if needed, and presses it.</summary>
    async Task<Reply?> Press(string label, string text, string g, CancellationToken c, double least = .68, int screens = 8, bool titles = false)
    {
        var f = Desk.Working(); if (f == null) return new(L(g, "No hay ninguna ventana abierta donde presionar algo.", "Koi window khuli nahi hai.", "कोई विंडो खुली नहीं है।"), null, g, Ok: false);
        k.Core("open", L(g, "Mirando la pantalla", "Screen dekh raha hoon", "स्क्रीन देख रहा हूँ")); Target? t = null; List<Target> others = []; var app = Desk.Name(f);
        if (Nth.Match(label) is { Success: true } m)
        {
            var l = Titles(await k.Hands.Look(f.Handle, c)); if (l.Count == 0) l = (await k.Hands.Look(f.Handle, c)).Things; var n = Place(m.Groups["n"].Value); if (n < 0) n = l.Count - 1; if (n >= 0 && n < l.Count) t = l[n];
        }
        else if (titles) { var s = await k.Hands.Look(f.Handle, c); (t, others) = HandsService.Choose(label, Titles(s), least); if (t == null && others.Count == 0 && screens > 0) (t, others, _) = await k.Hands.Hunt(label, f.Handle, screens, c); }
        else (t, others, _) = await k.Hands.Hunt(label, f.Handle, screens, c);
        if (t != null) return await Press(t, app, text, g, c);
        if (others.Count > 1)
        {
            Offer(others.Take(5).Select(o => new Choice(o.Name, x => Press(o, app, text, g, x))));
            return new(L(g, $"Veo {others.Count} que coinciden. ¿Cuál: el primero, el segundo…?", $"{others.Count} milte-julte dikh rahe hain. Pehla, doosra… kaunsa?", $"{others.Count} मिलते-जुलते दिख रहे हैं। पहला, दूसरा… कौन सा?"), new("notice", [new Core.Mind.Agenda([.. others.Take(5).Select((o, n) => new AgendaItem($"{n + 1}. {Trim(o.Name)}", o.Kind, ""))], "¿Cuál?")], null, 25), g, Ok: false);
        }
        return titles ? null : new(L(g, $"Revisé {app} y no veo “{label}”.", $"Maine {app} mein dekha, “{label}” nahi dikha.", $"मैंने {app} में देखा, “{label}” नहीं दिखा।"), null, g, Ok: false);
    }

    async Task<Reply> Press(Target t, string app, string text, string g, CancellationToken c)
    {
        // Their own order is the approval, unless what was found is weighty and only roughly what they said.
        var sure = !Onscreen.Risky(t.Name, t.Kind) || t.Score >= .9; k.Core("step", $"Presionando “{Trim(t.Name, 46)}”");
        return await Act("input.act", new { app, press = t.Name }, $"Presionar “{Trim(t.Name)}” en {app}", text, x => k.Hands.Press(t, x), g, sure ? Origin.Owner : Origin.Model, c: c);
    }

    async Task<Reply> Look(string g, CancellationToken c)
    {
        var f = Desk.Working(); if (f == null) return new(L(g, "No hay ninguna ventana abierta.", "Koi window khuli nahi hai.", "कोई विंडो खुली नहीं है।"), null, g, Ok: false); k.Core("open", "Mirando la pantalla"); var s = await k.Hands.Look(f.Handle, c, true); var app = Desk.Name(f);
        var l = Titles(s); if (l.Count < 3) l = s.Things; if (l.Count == 0) return new(L(g, $"{app} está al frente, pero no me muestra texto ni botones.", $"{app} saamne hai, par usme kuch padh nahi pa raha.", $"{app} सामने है, पर उसमें कुछ पढ़ नहीं पा रहा।"), null, g, Ok: false);
        Offer(l.Take(8).Select(t => new Choice(t.Name, x => Press(t, app, t.Name, g, x)))); var some = string.Join(", ", l.Take(3).Select(t => Trim(t.Name, 50)));
        return new(L(g, $"Estás en {app}. Veo {s.Things.Count} cosas, como {some}. Dime cuál presiono.", $"{app} khula hai. Mujhe {s.Things.Count} cheezein dikh rahi hain, jaise {some}. Kaunsa dabana hai?", $"{app} खुला है। मुझे {s.Things.Count} चीज़ें दिख रही हैं, जैसे {some}। कौन सा दबाना है?"),
            new("notice", [new Core.Mind.Agenda([.. l.Take(8).Select((t, n) => new AgendaItem($"{n + 1}. {Trim(t.Name)}", t.Kind, ""))], Trim(s.Title.Length > 0 ? s.Title : app, 50))], null, 30), g);
    }

    async Task<Reply> Scroll(Intent i, string text, string g, CancellationToken c)
    {
        var d = i["dir"]?.ToLowerInvariant() ?? "down"; var far = d is "top" or "bottom" || i["end"] != null; var down = d is "down" or "bottom" or "neeche" or "niche" or "नीचे"; var f = Desk.Working();
        if (f == null) return new(L(g, "No hay ninguna ventana para desplazar.", "Koi window nahi hai scroll karne ko.", "स्क्रॉल करने के लिए कोई विंडो नहीं है।"), null, g, Ok: false); var app = Desk.Name(f);
        if (i["until"] is { } want)
        {
            var (t, o, _) = await k.Hands.Hunt(want, f.Handle, 15, c); t ??= o.FirstOrDefault(); if (t == null) return new(L(g, $"Me desplacé todo lo que pude y no vi “{want}”.", $"Poora scroll kiya, “{want}” nahi dikha.", $"पूरा स्क्रॉल किया, “{want}” नहीं दिखा।"), null, g, Ok: false);
            await k.Hands.Show(t.Name, window: f.Handle, c: c); return new(L(g, $"Ahí está: {Trim(t.Name)}.", $"Yeh raha: {Trim(t.Name)}.", $"यह रहा: {Trim(t.Name)}।"), null, g);
        }
        if (i["keep"] != null) return Plain(await Act("view.scroll", new { app, keep = true }, $"Seguir desplazando {app}", text, x => Keep(down, f.Handle, x), g, c: c));
        return Plain(await Act("view.scroll", new { app, scroll = d }, $"Desplazar hacia {(down ? "abajo" : "arriba")} en {app}", text, x => far ? k.Hands.ScrollEnd(down, f.Handle, x) : k.Hands.Scroll(down, i["bit"] != null ? .3 : .75, f.Handle, x), g, c: c));
    }
    /// <summary>Scrolls on by itself at a readable pace until told to stop, the page ends, or the owner takes the mouse.</summary>
    async Task<Outcome> Keep(bool down, nint h, CancellationToken c)
    {
        for (int n = 0; n < 60; n++) { var o = await k.Hands.Scroll(down, .6, h, c); if (!o.Ok) return n > 0 ? new(true, "Ese es el final de la página.", true) : o; for (int i = 0; i < 12; i++) { await Task.Delay(250, c); if (Eyes.Idle < .3) return new(true, "Tomaste el control, así que dejé de desplazarme.", true); } }
        return new(true, "Me desplacé unos minutos y me detuve.", true);
    }

    // ------------------------------------------------------------------ the Mangekyo state

    DateTimeOffset _eyed;
    /// <summary>On while the owner wants it. Questions are then thought through deeply, so the eye shows something true.</summary>
    public bool Mangekyo { get; private set; }
    public static string Clip => Path.Combine(Paths.Data, "voice", "mangekyo.wav");
    /// <summary>The owner chose ITACHI's original eye, so nothing here calls it a Sharingan.</summary>
    bool Own => k.Settings.Get("eye") == "original";
    /// <returns>True when the owner's own recording will be heard, so nothing else needs to be said.</returns>
    public bool Eye(bool on)
    {
        var again = on == Mangekyo && k.Clock.Now - _eyed < TimeSpan.FromSeconds(6); _eyed = k.Clock.Now; Mangekyo = on; var clip = !Own && File.Exists(Clip);
        if (!again) { k.Pipe.Broadcast("sharingan", new { on, clip = on && clip ? Clip : null, gain = k.Settings.Number("volume.voice", .9) }); k.Events.Publish("sharingan", new { on }, Origin.Owner, "owner"); } return on && clip && k.Pipe.Clients > 0 && !k.Settings.Flag("mute");
    }
    Reply Eye(Intent i, string g) { var on = i["on"] == "1"; var heard = Eye(on); return new(on ? heard ? "" : Own ? L(g, "Enfoque profundo.", "Enfoque profundo.", "डीप फ़ोकस।") : L(g, "Mangekyō Sharingan.", "Mangekyo Sharingan.", "मांगेक्यो शारिंगन।") : L(g, "De vuelta a la normalidad.", "Normal mode.", "सामान्य मोड।"), null, g, "sharingan"); }
}
