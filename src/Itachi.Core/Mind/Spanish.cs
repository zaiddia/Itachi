using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Itachi.Core.Mind;

/// <summary>
/// Español latinoamericano. Turns what is said in Spanish into the command ITACHI already understands, so both languages
/// share one set of rules and one set of actions. "Tú", "vos" and "usted" all work, with or without accents.
/// Names, titles and searches are copied from the original sentence untouched; only the command around them changes.
/// </summary>
public static partial class Spanish
{
    /// <summary>For the names of days and months.</summary>
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-MX");

    const RegexOptions O = RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant;

    /// <summary>The same text without accents, letter for letter, so positions stay equal. ñ becomes n too, because many keyboards have none.</summary>
    public static string Fold(string s)
    {
        var b = new StringBuilder(s.Length); foreach (var c in s) b.Append(c switch { 'á' or 'à' => 'a', 'é' or 'è' => 'e', 'í' or 'ì' => 'i', 'ó' or 'ò' => 'o', 'ú' or 'ù' or 'ü' => 'u', 'Á' => 'A', 'É' => 'E', 'Í' => 'I', 'Ó' => 'O', 'Ú' or 'Ü' => 'U', 'ñ' => 'n', 'Ñ' => 'N', _ => c }); return b.ToString();
    }

    // ------------------------------------------------------------ numbers

    const string Num = @"(?:\d+|treinta y cinco|cuarenta y cinco|cincuenta y cinco|un[ao]?|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce|quince|veinte|veinticinco|treinta|cuarenta|cincuenta|sesenta|noventa)";
    static readonly Dictionary<string, int> Numbers = new() { ["un"] = 1, ["uno"] = 1, ["una"] = 1, ["dos"] = 2, ["tres"] = 3, ["cuatro"] = 4, ["cinco"] = 5, ["seis"] = 6, ["siete"] = 7, ["ocho"] = 8, ["nueve"] = 9, ["diez"] = 10, ["once"] = 11, ["doce"] = 12, ["quince"] = 15, ["veinte"] = 20, ["veinticinco"] = 25, ["treinta"] = 30, ["treinta y cinco"] = 35, ["cuarenta"] = 40, ["cuarenta y cinco"] = 45, ["cincuenta"] = 50, ["cincuenta y cinco"] = 55, ["sesenta"] = 60, ["noventa"] = 90 };
    static int N(string s) => int.TryParse(s, out var n) ? n : Numbers.GetValueOrDefault(Fold(s).ToLowerInvariant(), 1);
    static string Unit(string s) => Fold(s).ToLowerInvariant() is var u && u.StartsWith("se") && u[2] == 'g' ? "seconds" : u.StartsWith("mi") ? "minutes" : u.StartsWith('h') ? "hours" : u.StartsWith('d') ? "days" : "weeks";

    // ------------------------------------------------------------ dates and times

    const string Units = "segundos?|segs?|minutos?|mins?|horas?|hrs?|dias?|semanas?";
    static readonly Regex Half = new($@"(?<!\w)(?<in>en |dentro de )?media hora(?!\w)", O), Quarter = new(@"(?<!\w)(?<in>en |dentro de )?(?<n>un|tres) cuartos? de hora(?!\w)", O);
    static readonly Regex Span = new($@"(?<!\w)(?<in>en |dentro de |de aqui a )?(?<n>{Num})[ -]?(?<u>{Units})(?<half> y media)?(?: y (?<n2>{Num}) (?<u2>minutos?|mins?|segundos?|segs?))?(?!\w)", O);
    static readonly Regex Clock = new($@"(?<!\w)(?:(?<a>a|para|desde|hacia|antes de|hasta) las? (?<h>\d{{1,2}}|una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce)(?!\w)(?!:\d$)(?::(?<m>\d\d)| y (?<w>media|cuarto|{Num})(?! (?:minutos|horas|dias))| menos (?<l>cuarto|{Num}))?(?: en punto)?(?: ?(?:hrs?|horas))?(?: ?(?:de|por|en) la (?<p>manana|tarde|noche|madrugada)| (?<p>del mediodia)| ?(?<p>a\.? ?m\.?|p\.? ?m\.?)(?!\w))?|(?<h2>\d{{1,2}})(?::(?<m2>\d\d))? (?:de la (?<p2>manana|tarde|noche|madrugada)|(?<p2>[ap]\. ?m\.))|(?:a|al) (?<noon>mediodia|(?:la )?media ?noche))", O);
    static readonly Regex Dated = new(@"(?<!\w)(?:(?:el|para el|del?) )?(?:dia )?(?<d>\d{1,2}|primero) de (?<m>enero|febrero|marzo|abril|mayo|junio|julio|agosto|sep?tiembre|octubre|noviembre|diciembre)(?: del? (?<y>20\d\d))?(?!\w)", O);
    static readonly Regex Slashed = new(@"(?<!\w)el (?<d>\d{1,2})/(?<m>\d{1,2})(?:/(?<y>20\d\d))?(?![\w/])", O), Month_ = new(@"(?<!\w)(?:en|dentro de) (?<n>un|una|dos|tres|cuatro|cinco|seis|\d+) mes(?:es)?(?!\w)", O);
    static readonly Regex Weekday = new(@"(?<!\w)(?:(?:el|este|para el|el proximo|proximo) )*(?<d>lunes|martes|miercoles|jueves|viernes|sabado|domingo)(?: (?:que viene|proximo))?(?: (?:en|por) la (?:manana|tarde|noche))?(?!\w)", O);
    static readonly Regex After = new(@"(?<!\w)pasado manana(?: (?:en|por) la (?:manana|tarde|noche))?(?!\w)", O), Tomorrow = new(@"(?<!\w)(?<!\bla )(?<!\besta )manana(?: (?:en|por|a) la (?:manana|tarde|noche))?(?: mismo)?(?!\w)", O), Tonight = new(@"(?<!\w)esta noche(?!\w)", O), Today = new(@"(?<!\w)(?:hoy(?: mismo)?|esta (?:manana|tarde))(?!\w)", O);
    static readonly string[] Months = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"], Days = ["domingo", "lunes", "martes", "miercoles", "jueves", "viernes", "sabado"];

    /// <summary>Replaces matches found in the accent-free text inside the text itself.</summary>
    static string Swap(string s, Regex rx, Func<Match, string?> to)
    {
        var f = Fold(s); if (!rx.IsMatch(f)) return s; var b = new StringBuilder(); var at = 0;
        foreach (Match m in rx.Matches(f)) { b.Append(s, at, m.Index - at).Append(to(m) ?? s.Substring(m.Index, m.Length)); at = m.Index + m.Length; } return b.Append(s, at, s.Length - at).ToString();
    }

    /// <summary>
    /// Dates and clock times inside a sentence, written the way <see cref="When"/> reads them. An hour without "de la tarde"
    /// means the next time the clock shows it, or, on another day, the one inside a normal day: "mañana a las 7" is the morning.
    /// </summary>
    public static string Times(string text, DateTimeOffset now, bool waking = false)
    {
        var s = text.Normalize(); if (!Maybe(s)) return text; var today = now.LocalDateTime;
        s = Swap(s, Dated, m => { var d = m.Groups["d"].Value is var x && int.TryParse(x, out var n) ? n : 1; var mo = Array.FindIndex(Months, q => q[..3] == m.Groups["m"].Value.ToLowerInvariant()[..3]) + 1; return Iso(today, d, mo, m.Groups["y"].Success ? int.Parse(m.Groups["y"].Value) : null); });
        s = Swap(s, Slashed, m => int.Parse(m.Groups["m"].Value) is >= 1 and <= 12 and var mo ? Iso(today, int.Parse(m.Groups["d"].Value), mo, m.Groups["y"].Success ? int.Parse(m.Groups["y"].Value) : null) : null);
        s = Swap(s, Month_, m => today.AddMonths(N(m.Groups["n"].Value)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        s = Swap(s, After, _ => "day after tomorrow");
        s = Swap(s, Weekday, m => ((DayOfWeek)Array.IndexOf(Days, m.Groups["d"].Value.ToLowerInvariant())).ToString().ToLowerInvariant());
        var night = Tonight.IsMatch(Fold(s)); var other = Regex.IsMatch(s, @"tomorrow|day\b|20\d\d-\d\d-\d\d", RegexOptions.IgnoreCase) || Tomorrow.IsMatch(Fold(Swap(s, Clock, _ => "")));
        s = Swap(s, Clock, m => At(m, today, other, night, waking));
        s = Swap(s, Tomorrow, _ => "tomorrow"); s = Swap(s, Tonight, _ => "today"); s = Swap(s, Today, _ => "today");
        return Lengths(s, false);
    }
    static bool Maybe(string s) => s.Any(char.IsDigit) || Regex.IsMatch(Fold(s), @"(?<!\w)(?:hoy|manana|noche|tarde|lunes|martes|miercoles|jueves|viernes|sabado|domingo|las?|en|dentro|mediodia|media|de)(?!\w)", O);
    static string? Iso(DateTime today, int d, int mo, int? y) { var year = y ?? today.Year; if (d < 1 || d > DateTime.DaysInMonth(year, mo)) return null; var x = new DateTime(year, mo, d); if (y == null && x < today.Date.AddDays(-30)) x = x.AddYears(1); return x.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    static string? At(Match m, DateTime now, bool other, bool night, bool waking)
    {
        if (m.Groups["noon"].Success) return m.Groups["noon"].Value.Contains("noche", StringComparison.OrdinalIgnoreCase) ? "at 12 am" : "at 12 pm";
        var h = N(m.Groups["h"].Success ? m.Groups["h"].Value : m.Groups["h2"].Value); var min = 0; if (h > 24) return null;
        if (m.Groups["m"].Success) min = int.Parse(m.Groups["m"].Value); else if (m.Groups["m2"].Success) min = int.Parse(m.Groups["m2"].Value); else if (m.Groups["w"].Success) min = Part(m.Groups["w"].Value); else if (m.Groups["l"].Success) { min = 60 - Part(m.Groups["l"].Value); h = h == 1 ? 12 : h - 1; } if (min > 59) return null;
        var p = (m.Groups["p"].Success ? m.Groups["p"].Value : m.Groups["p2"].Value).ToLowerInvariant(); bool pm;
        if (h >= 13) { pm = h < 24; h -= 12; } else if (h == 0) { h = 12; pm = false; }
        else if (p.Length > 0) { pm = p.StartsWith("tarde") || p.StartsWith("del") || p.StartsWith('p') || p == "noche" && h is not 12; }
        else if (night) pm = h is >= 6 and not 12; else if (waking) pm = h == 12; else if (other) pm = h is 12 or < 7;
        else { var t = now.Date.AddHours(h % 12).AddMinutes(min); while (t <= now) t = t.AddHours(12); pm = t.Hour >= 12; }
        return $"at {h}{(min > 0 ? $":{min:00}" : "")} {(pm ? "pm" : "am")}";
        static int Part(string w) => w.ToLowerInvariant() switch { "media" => 30, "cuarto" => 15, var x => N(x) };
    }
    /// <summary>"en 20 minutos", "dentro de una hora y media". With <paramref name="bare"/> also a length without "en", as in a timer.</summary>
    public static string Lengths(string text, bool bare)
    {
        var s = Swap(text.Normalize(), Half, m => m.Groups["in"].Success ? "in 30 minutes" : bare ? "30 minutes" : null);
        s = Swap(s, Quarter, m => m.Groups["in"].Success || bare ? (m.Groups["in"].Success ? "in " : "") + (m.Groups["n"].Value.ToLowerInvariant() == "un" ? "15 minutes" : "45 minutes") : null);
        return Swap(s, Span, m =>
        {
            if (!m.Groups["in"].Success && !bare) return null; var u = Unit(m.Groups["u"].Value); var n = N(m.Groups["n"].Value); var b = (m.Groups["in"].Success ? "in " : "") + $"{n} {u}"; if (u is "days" or "weeks") return b + (m.Groups["half"].Success ? " y media" : "");
            if (m.Groups["half"].Success) b += " and a half"; if (m.Groups["n2"].Success) b += $" and {N(m.Groups["n2"].Value)} {Unit(m.Groups["u2"].Value)}"; return b;
        });
    }

    // ------------------------------------------------------------ commands

    // One verb in every form a person here uses it: abre, abrí, abra, abrir, ábreme, abrime.
    const string Abre = @"(?:abre|abri|abra|abrir|lanza|lanzar|inicia|iniciar|ejecuta|ejecutar|arranca)(?:me|nos)?", Cierra = @"(?:cierra|cerra|cierre|cerrar)(?:me|la|lo)?", Pon = @"(?:pon|pone|ponga|poner|coloca|coloque)(?:me|le)?", Muestra = @"(?:muestra|mostra|muestre|mostrar|ensena|ensene|dame|dime|ver)(?:me)?", Toca = @"(?:reproduce|reproduci|reproduzca|reproducir|pon|pone|ponga|poner|toca)(?:me)?",
        Busca = @"(?:busca|buscar|busque|encuentra|encontra|localiza|donde esta|donde quedo)(?:me)?", Quita = @"(?:quita|quitar|quite|elimina|eliminar|borra|borrar|remueve|corta|cortar|recorta)(?:me|le)?", Crea = @"(?:crea|crear|cree|haz|hace|haga|genera|generar|agrega|agregar|agregue|anade|anadir|pon|pone|ponga|anota|apunta|programa|inicia)(?:me|le)?", Presiona = @"(?:presiona|presionar|presione|oprime|oprimi|pulsa|pulsar|aprieta|apreta)",
        El = @"(?:el |la |los |las |lo |mi |mis |tu |tus |un |una )?", PC = @"(?:la |el |mi |esta |este )?(?:pc|compu|computadora|computador|ordenador|laptop|portatil|equipo|sistema|maquina)", Cancion = "cancion|tema|pista|musica|rola", Archivo = "archivo|documento|pdf|foto|imagen|carpeta|hoja de calculo|excel|word|presentacion", Hoy = @"(?: (?:de |para )?(?:hoy|ahora|ahorita|el dia))?";

    /// <summary>Pattern, then the same wish in the words the rules know. ${x} copies a piece of the sentence; ${x:kind} translates it first.</summary>
    static readonly (Regex Rx, string To)[] Rules = new (string, string)[]
    {
        // stopping, going on, answering
        (@"(?:ya )?(?:para|parate|pare|detente|detenete|detengase|alto|basta|stop)(?: ya)?", "stop"), (@"(?:para|deten|cancela|cancelar|aborta) todo", "stop everything"), (@"(?:reanuda|vuelve a trabajar|volve a trabajar|puedes continuar|ya puedes seguir)", "resume"),
        (@"(?:continua|continuar|sigue|segui|seguir|prosigue|termina(?:lo)?)(?: con (?:eso|lo que estabas haciendo|la tarea|el resto|lo anterior))?", "continue"), (@"(?:deshaz|deshace|deshacer|deshazlo|revierte|revertir)(?: eso| lo ultimo| el ultimo cambio)?", "undo"),
        (@"(?:(?:si|ok|okay|claro|bueno|listo)[, ]+)*(?:apruebo|aprobado|aprobar|apruebalo|adelante|hazlo|hacelo|hagalo|dale|permitido|permitelo|autorizo|autorizado|(?:tienes|tenes|tiene) (?:mi )?permiso|te doy permiso|de acuerdo)", "approve"), (@"(?:no[, ]+)?(?:no lo hagas|no lo haga|cancela(?:lo)?(?: eso)?|rechaza(?:lo|r|do)?|mejor no|no quiero)", "decline"),
        (@"(?:deja de escuchar|dejar de escuchar|no escuches|duermete|dormite|ve a dormir|eso es todo|es todo|nada mas|eso seria todo)", "that's all"), (@"(?:ocultate|escondete|vete|quitate|gracias|muchas gracias|mil gracias)", "thanks"),
        // quiet modes, breaks
        (@"(?:ya )?(?:puedes|podes) hablar(?: de nuevo| otra vez)?|vuelve a hablar|(?:desactiva|quita|apaga|sal del?|salir del?) (?:el )?modo (?:silencio|silencioso|no molestar|privacidad|privado|grabacion|reunion|juego|gaming|concentracion)", "you can talk"),
        (@"(?:estoy|voy a estar) grabando", "i'm recording"), (@"(?:callate|silencio|guarda silencio|no hables|quedate callad[oa]|haz silencio)(?: (?:por|durante) (?<f>.+))?", "be quiet${f:for}"), (@"(?:no molestar|no me molestes)(?: (?:por|durante) (?<f>.+))?", "do not disturb${f:for}"),
        (@"(?:activa |activar |pon(?:te)?(?: en)? |entra en |enciende )?(?:el )?modo (?<m>silencio|silencioso|no molestar|privacidad|privado|grabacion|reunion|juego|gaming)(?: (?:por|durante) (?<f>.+))?", "${m:quiet} mode${f:for}"),
        ($@"(?:quiero |necesito |voy a )?(?:tomar(?:me)? |toma |hacer |dame )?un (?:descanso|break|receso)(?: de (?<n>{Num}) minutos?)?", "take a ${n:minute}break"), ($@"(?<n>{Num}) minutos?(?: mas)?", "${n:num} more minutes"),
        (@"(?:activa |usa |pon |cambia a |cambia al )?(?:el )?modo (?:de )?(?<p>eco|economico|ahorro(?: de energia)?|equilibrado|balanceado|rendimiento|alto rendimiento)", "${p:profile} mode"),
        // questions about the day and the work
        (@"(?:que hora (?:es|son|tienes)|que horas son|(?:dime |dame )?la hora|hora|que (?:dia|fecha) es(?: hoy)?|a (?:que|cuanto) estamos(?: hoy)?|fecha)", "what time is it"),
        ($@"que (?:debo|deberia|tengo que|tengo para|hay que|hago|me toca|puedo) ?(?:hacer|trabajar|terminar)?(?: primero)?{Hoy}|que tengo(?: pendiente| que hacer| en la agenda)?{Hoy}|(?:cual es |{Muestra} )?(?:mi |el |la )?(?:plan|agenda|prioridad(?:es)?|horario)(?: del? dia)?{Hoy}|(?:cuales son |{Muestra} )?(?:mis |las )?(?:tareas|pendientes|prioridades)(?: pendientes)?{Hoy}|(?:ponme al dia|resumen del dia|como viene (?:el|mi) dia)", "what should i do today"),
        (@"que video (?:hago|debo hacer|deberia hacer|grabo|sigue|toca|me toca)(?: ahora| primero| despues| hoy)?|cual es (?:el|mi) (?:proximo|siguiente) video", "what video should i do next"), (@"que (?:me |nos )?(?:esta |tiene )?(?:bloqueando|bloquea|frenando|frena|deteniendo|detiene|trabado|trabada|atascado|atascada)", "what is blocking me"),
        (@"(?:hay|tengo|que|ves) (?:algun |algunos |alguna )?(?:problemas?|riesgos?|inconvenientes?)(?: hay| tengo)?|que necesita mi atencion", "any problems"), (@"(?:que|cuales) (?:patrocinador(?:es)?|marcas?) (?:esperan?|necesitan?|estan? esperando).*|a (?:quien|quienes) (?:debo|tengo que|le debo|les debo) (?:responder|contestar|responderle|contestarle)(?: hoy)?", "who should i reply"),
        (@"(?:puedo|podria|podre) (?:aceptar|tomar|hacer|encargarme de) (?<r>.+)|(?:tengo|me da|me alcanza(?: el)?) tiempo (?:para|de) (?<r>.+)", "can i accept ${r}"), (@"que pasa(?:ria)? si (?:retraso|atraso|pospongo|muevo|aplazo|dejo|paso) (?<t>.+)", "what happens if i delay ${t}"),
        (@"cuanto (?:trabajo|tiempo|me) (?:me )?(?:queda|falta|falta por hacer|queda por hacer)(?: hoy)?", "how much work is left"), (@"que (?:tareas )?(?:puedes|podes) hacer (?:tu|vos|por mi|tu sol[oa]|vos sol[oa]|sol[oa])|que tareas (?:puedes|podes) hacer", "which tasks can you handle"),
        (@"(?:dame |sugiere |sugerime |quiero |necesito |busca )?(?:unas |algunas )?ideas (?:para|de)(?: mis?| un| nuevos?)? (?:videos?|contenido).*", "video ideas"),
        // projects, tasks, memory
        (@"(?:crea |inicia |empieza |planea |planifica |agrega |haz )?(?:un )?(?:nuevo video|video nuevo)(?<s> patrocinado)?(?:[ :,]+(?:llamado|titulado|que se llame|sobre|acerca de))?[ :,]+(?<t>.+)", "new ${s:sponsored}video ${t}"),
        (@"(?:recuerda|recorda|recuerde|ten en cuenta|tene en cuenta|no olvides|anota|apunta|memoriza|guarda)(?: que|:)[ :,]*(?<f>.+)", "remember that ${f}"), (@"(?:corrige|corregi|correccion|en realidad|de hecho|me equivoque)[ :,]+(?<f>.+)", "actually, ${f}"),
        (@"que (?:sabes|recuerdas|te acuerdas|tienes guardado) (?:de|del|sobre|acerca de) (?<t>.+)|te acuerdas (?:de|del) (?<t>.+)", "what do you know about ${t}"),
        ($@"{Crea} (?:una |la )?(?:nueva )?(?:tarea|pendiente)(?: nueva)?[ :,]+(?:de |llamada |(?:para |que )(?=\w+[aei]r(?!\w)))?(?<t>.+)|{Crea} (?<t>.+?) (?:a|en) (?:mi lista|mis tareas|mis pendientes|la lista)|(?:nueva tarea|tarea nueva|tarea|pendiente)[ :,]+(?<t>.+)", "add task ${t}"),
        (@"(?:ya )?(?:termine|complete|acabe|finalice|listo con)(?: con| de| la tarea(?: de)?)? (?<t>.+)|(?:marca|marcar) (?<t>.+?) como (?:hech[oa]|terminad[oa]|completad[oa]|list[oa])|(?<t>.+?) (?:ya )?(?:esta|quedo) (?:ya )?(?:list[oa]|terminad[oa]|completad[oa]|hech[oa])", "i finished ${t}"), (@"(?:estoy |ya estoy )?(?:empezando|comenzando|trabajando|voy a empezar|empiezo|arranco)(?: ahora)?(?: con| a| en)? (?<t>.+)", "i'm working on ${t}"),
        ($@"(?:{Muestra} |como van |estado de )?(?:mis |los |las )?(?:patrocinios|patrocinadores|colaboraciones|acuerdos)", "sponsorships"), ($@"(?:{Muestra} |como van |hay )?(?:mis |los |las )?(?:pagos|facturas|cobros)(?: pendientes| vencid[oa]s| por cobrar)?|quien me debe(?: dinero| plata)?", "payments"),
        // routines
        (@"(?:cuando|si) (?:yo )?(?:te )?diga (?<n>[^,:]+?)[,:] *(?<s>.+)", "when i say ${n}, ${s:steps}"), (@"(?:olvida|borra|elimina|quita) (?:la |mi )?rutina (?:de )?(?<n>.+)", "forget ${n} routine"), (@"(?:ejecuta|corre|inicia|haz|activa) (?:la |mi )?rutina (?:de )?(?<n>.+)", "run ${n} routine"), ($@"(?:{Muestra} |cuales son |que )?(?:mis |las )?rutinas(?: tengo| guardadas)?", "show my routines"),
        // timers and reminders
        ($@"(?:{Muestra} |que |cuales |hay |tengo )?(?:son )?(?:mis |los |las )?(?:temporizador(?:es)?|recordatorios?|alarmas?|timers?)(?: activ[oa]s?| pendientes?| puest[oa]s?| tengo| hay)*", "show my reminders"), (@"cuanto (?:tiempo )?(?:le )?(?:queda|falta) (?:al|en el|para el|a la|para la) (?:temporizador|timer|alarma|cronometro)", "how long is left on the timer"),
        (@"(?:cancela|cancelar|quita|borra|elimina|apaga|deten|para) (?<a>tod[oa]s (?:los |las |mis )?)?(?:el |la |los |las |mi |mis )?(?:ultim[oa] )?(?<k>temporizador(?:es)?|timers?|cronometro|recordatorios?|alarmas?)", "cancel ${a:all}${k:alarm}"),
        ($@"(?:{Crea} )?(?:un |una |el |la )?(?<k>temporizador|timer|cronometro|cuenta regresiva|alarma)(?: de| para| por| a| en)? (?<r>.+)", "set a ${k:alarm} for ${r}"), (@"(?:despierta|desperta|levanta)(?:me)? (?<r>.+)", "wake me up at ${r}"),
        ($@"(?:recuerda|recorda|recuerde|recordar|avisa|avise)(?:me)? (?<r>.+)|(?:haz|hace)me acordar (?<r>.+)|{Crea} (?:un )?recordatorio(?: para| de| que diga)? (?<r>.+)", "remind me ${r:remind}"),
        (@"(?:tengo que|debo|hay que|necesito (?=\w+[aei]r(?:me|lo|la|le|se)?(?!\w))|me falta) (?<t>.+)", "i have to ${t}"),
        // sound
        (@"(?:el volumen |la musica |el sonido )?(?:esta|suena) (?:muy|demasiado) (?:alt[oa]|fuerte|duro)", "it's too loud"), (@"(?:el volumen |la musica |el sonido )?(?:esta|suena) (?:muy|demasiado) (?:baj[oa]|bajit[oa]|despacio)|no se (?:oye|escucha)(?: bien| nada)?", "it's too quiet"),
        (@"(?:(?:pon|pone|deja|sube|subi|baja|cambia|ajusta)(?:le|lo)? )?(?:el |al )?(?:volumen|sonido|audio) (?:al?|en) (?<n>\d{1,3})(?: ?%| por ?ciento)?", "set the volume to ${n}"), (@"(?:(?:pon|pone|sube|subi) )?(?:el |a |al )?(?:todo )?volumen(?: al)? (?:maximo|a tope)|a todo volumen", "set the volume to 100"),
        (@"(?:sube|subi|suba|subir|aumenta|aumentar)(?:le|lo)?(?: (?:el|la|al|a la|un poco al?) (?:volumen|sonido|audio|musica))(?: un poco(?: mas)?| mas)?(?: (?:en |un )?(?<n>\d{1,2})(?: ?%| por ?ciento)?)?|subele(?: un poco)?|mas (?:alto|fuerte|duro)", "increase the volume${n:by}"), (@"(?:baja|baje|bajar|reduce|disminuye)(?:le|lo)?(?: (?:el|la|al|a la|un poco al?) (?:volumen|sonido|audio|musica))(?: un poco(?: mas)?| mas)?(?: (?:en |un )?(?<n>\d{1,2})(?: ?%| por ?ciento)?)?|bajale(?: un poco)?|mas (?:bajo|bajito)", "decrease the volume${n:by}"),
        (@"(?:silencia|mutea|silenciar)(?: (?:el |la )?(?:sonido|volumen|audio|computadora|pc))?|(?:quita|apaga) el (?:sonido|volumen|audio)", "mute the sound"), (@"(?:activa|enciende|prende|devuelve|regresa) (?:el )?(?:sonido|audio|volumen)|desmutea|quita el silencio", "unmute the sound"), (@"(?:cual es el |a cuanto esta el |en cuanto esta el |como esta el )?volumen(?: actual)?", "volume"),
        // playing
        ($@"(?:pausa|pausar|pausalo|pausala|pon(?:le|lo)? (?:en )?pausa|pon en pausa)(?: (?:el|la|a la|al) (?:video|{Cancion}))?(?: un (?:momento|segundo|rato))?|(?:deten|para|pare) (?:el |la )?(?:video|reproduccion|{Cancion})", "pause"), ($@"(?:reproduce|reproducir|reproduci|play|dale play|quita la pausa|dale)(?: (?:el|la|a la|al) (?:video|{Cancion}))|(?:reproduce|reproducir|dale play|quita la pausa|play)|(?:reanuda|continua|sigue)(?: con)? (?:el|la) (?:video|reproduccion|{Cancion})", "play it"),
        ($@"(?:pon |pasa a |salta a |pasa |ve a )?(?:la |el )?(?:siguiente|proxima) (?:{Cancion})|(?:pon |pasa a |cambia )(?:la |el |de )?(?:siguiente video|{Cancion})|siguiente|(?:salta|saltar|omite)(?: esta| esto| este| la| el)?(?: (?:video|{Cancion}))?", "next song"), ($@"(?:pon |regresa a |vuelve a |repite )?(?:la |el )?(?:{Cancion}) anterior", "previous song"),
        ($@"(?:adelanta|avanza|salta|adelantar)(?:lo|le|la)? (?:unos )?(?<n>{Num}) (?<u>{Units})", "skip forward ${n:num} ${u:unit}"), ($@"(?:retrocede|atrasa|regresa|devuelve|rebobina|vuelve)(?:lo|le|la)? (?:unos )?(?<n>{Num}) (?<u>{Units})(?: atras)?", "rewind ${n:num} ${u:unit}"),
        (@"mi canal (?:favorito|preferido)(?: de youtube)? es (?<c>.+)", "my favourite channel is ${c}"),
        ($@"(?:abre youtube y (?:luego )?)?(?:{Toca}|{Muestra}|{Abre}|quiero ver) (?:el |los |un )?(?:ultimo|nuevo|mas nuevo|mas reciente)s? (?:video|episodio|short)s?(?: nuevo| mas reciente| que subio)?(?: del canal(?: de)?| de| del) (?<c>.+?)(?: en youtube)?|(?:abre youtube y (?:luego )?)?(?:{Toca}|{Muestra}|{Abre}|quiero ver) (?:el )?video mas (?:reciente|nuevo) (?:del canal(?: de)?|de|del) (?<c>.+?)(?: en youtube)?", "play the latest video from ${c:channel}"),
        ($@"abre youtube y (?:{Toca}|busca) (?<q>.+)|(?:{Toca}|busca y reproduce|quiero (?:ver|escuchar|oir)) (?<q>.+?) en youtube|en youtube (?:{Toca}) (?<q>.+)", "play ${q} on youtube"),
        // the screen in front
        (@"(?:que (?:ves|hay|estas viendo|aparece|dice)(?: en (?:la |mi )?pantalla)|que ves|que estas viendo|(?:mira|lee|describe|revisa)(?:me)? (?:la |mi |esta )?(?:pantalla|pagina|ventana)|(?:puedes|podes) ver mi pantalla)", "what's on my screen"),
        ($@"{Abre} (?:una |la )?(?:nueva pestana|pestana(?: nueva)?)|nueva pestana|pestana nueva", "new tab"), ($@"{Cierra} (?:la |esta |esa )?pestana(?: actual)?", "close this tab"), (@"(?:ve a |pasa a |cambia a )?(?:la )?(?:siguiente|proxima) pestana", "next tab"), (@"(?:ve a |regresa a |vuelve a )?(?:la )?pestana anterior", "previous tab"), (@"(?:reabre|abre de nuevo|recupera|vuelve a abrir) (?:la )?(?:ultima )?pestana(?: cerrada)?", "reopen last tab"),
        (@"(?:regresa|volve|vuelve|ve|ir|anda) ?(?:atras|para atras|a la pagina anterior)|regresa|atras", "go back"), (@"(?:ve|ir|avanza) (?:adelante|hacia adelante|a la pagina siguiente)", "go forward"), (@"(?:copia|copiar|copialo)(?: esto| eso)?", "copy"), (@"(?:pega|pegar|pegalo)(?: esto| eso)?", "paste"), (@"selecciona(?:r)? todo|seleccionalo todo", "select all"), (@"(?:guarda|guardar|guardalo)(?: esto| el archivo| los cambios)?", "save"),
        (@"(?:recarga|recargar|actualiza|refresca)(?: (?:la |esta )?(?:pagina|pestana))", "refresh the page"), (@"(?:acerca|haz zoom|aumenta el zoom|mas zoom)", "zoom in"), (@"(?:aleja|quita zoom|reduce el zoom|menos zoom)", "zoom out"), (@"(?:sal|salir|sali|quita) (?:de )?(?:la )?pantalla completa", "exit full screen"), (@"(?:pon(?:lo)?(?: en| a)? |ponla en )?(?:la )?pantalla completa", "full screen"),
        ($@"(?:{Presiona}|dale a?|toca) (?:la tecla |a |las teclas )?(?<k>(?:(?:ctrl|control|shift|mayus|alt)(?: ?\+ ?| mas | y | ))+(?:[a-z0-9]|enter|tab|f\d)|enter|intro|escape|esc|tab|tabulador|espacio|barra espaciadora|borrar|suprimir|retroceso|inicio|fin|f\d|flecha (?:arriba|abajo|izquierda|derecha))", "press ${k:key}"),
        (@"(?:sigue|segui) (?:bajando|desplazando)|(?:baja|desplaza(?:te)?) (?:sol[oa]|automaticamente)|(?:scroll|desplazamiento) automatico", "keep scrolling"), (@"(?:baja|ve|desplazate|scroll|anda)(?: hasta)? (?:el final|al final|abajo del todo|hasta abajo|al fondo)(?: de la pagina)?|hasta abajo", "scroll to the bottom"), (@"(?:sube|subi|ve|desplazate|scroll|regresa)(?: hasta)? (?:el inicio|al inicio|al principio|hasta arriba|arriba del todo|al comienzo)(?: de la pagina)?|hasta arriba", "scroll to the top"),
        (@"(?:baja|desplazate|scroll) hasta (?:que (?:veas|aparezca|encuentres) |encontrar |ver )?(?<u>.+)", "scroll until ${u}"), (@"(?:baja|desplaza(?:te)?|desliza(?:te)?|haz scroll|hace scroll|scroll|scrollea)(?: (?:la pagina|hacia abajo|para abajo|abajo|un poco|mas|un poco mas))*", "scroll down"), (@"(?:sube|subi|(?:desplaza(?:te)?|desliza(?:te)?|haz scroll|scroll|scrollea) (?:hacia arriba|para arriba|arriba))(?: (?:la pagina|hacia arriba|para arriba|arriba|un poco|mas|un poco mas))*", "scroll up"),
        (@"(?:toma|saca|haz|captura|tomar|sacar)(?:le|me)? (?:una |un |la )?(?:captura(?: de (?:la )?pantalla)?|screenshot|pantallazo|foto (?:de|a) la pantalla|pantalla)|captura de pantalla|pantallazo", "take a screenshot"),
        // ITACHI's own windows, then other people's
        (@"(?:abre |abri |ve a |muestra(?:me)? |mostrame )?(?:la |los |las |tu |tus )?(?:configuracion|ajustes|preferencias|opciones)(?: de itachi| tuya)?", "open settings"),
        ($@"{Cierra} todo|(?:{Cierra}|quita|limpia|oculta) (?:todo|todas las ventanas|todos los paneles|la pantalla)", "close everything"), ($@"{Cierra}(?: (?:esta |la |esa )(?:ventana|panel)| esto| eso)?|(?:oculta|quita) (?:esto|esta ventana|este panel)", "close this window"),
        ($@"(?:{Cierra}|oculta|quita) (?:el |la |los )?(?:panel(?: de(?:l)?)? |ventana(?: de(?:l)?)? )(?<k>sistema|hoy|conocimiento|investigacion|tareas?|respuesta|controles)", "close ${k:panel} panel"), ($@"(?:{Muestra}|{Abre}) (?:el |la |los )?(?:panel (?:de |del )?)(?<k>sistema|controles)", "open ${k:panel} panel"),
        ($@"(?:{Muestra} |ve al |ir al )(?:el )?escritorio|minimiza(?:r)? (?:todo|todas las ventanas)", "show the desktop"), (@"(?:minimiza|minimizar|minimice)(?:la|lo)?(?: esto| (?:esta|la) ventana)?", "minimize this window"), (@"(?:maximiza|maximizar|maximice|agranda)(?:la|lo)?(?: esto| (?:esta|la) ventana)?", "maximize this window"), (@"(?:restaura|restaurar)(?:la|lo)?(?: esto| (?:esta|la) ventana)?", "restore this window"),
        ($@"(?:minimiza|minimizar|minimice) (?:la ventana de )?{El}(?<a>.+)", "minimize ${a}"), ($@"(?:maximiza|maximizar|maximice|agranda) (?:la ventana de )?{El}(?<a>.+)", "maximize ${a}"), ($@"(?:restaura|restaurar) (?:la ventana de )?{El}(?<a>.+)", "restore ${a}"),
        ($@"(?:{Pon}|mueve|mover|move|manda|pasa) (?:la ventana de )?{El}(?<a>.+?) (?:a|hacia|en) la (?<d>izquierda|derecha)(?: de la pantalla)?", "put ${a} on the ${d:side}"), (@"(?:trae|traer|pon) (?<a>.+?) al frente", "bring ${a} to the front"), (@"(?:cambia|cambiar|vuelve|volve|pasa) a (?:la ventana de )?(?<a>.+)", "switch to ${a}"),
        // the PC itself
        (@"cancela(?:r)? el (?:apagado|reinicio)|no (?:apagues|reinicies)(?: " + PC + ")?", "cancel the shutdown"), ($@"(?:apaga|apagar|apague) {PC}", "shut down the pc"), ($@"(?:reinicia|reiniciar|reinicie) {PC}", "restart the pc"), ($@"(?:suspende|suspender|duerme|hiberna|pon a dormir) (?:a )?{PC}", "put the pc to sleep"), ($@"(?:bloquea|bloquear|bloquee) (?:{PC}|(?:la )?pantalla)", "lock the pc"), (@"(?:cierra|cerra|cerrar) (?:la |mi )?sesion(?: de windows)?", "sign out of windows"),
        // files
        (@"(?:prepara|preparame|prepare|abre|alista) (?:mi |el )?(?:espacio|area|entorno)(?: de)? (?:trabajo|edicion|grabacion)|(?:abre|prepara) (?:mi |el )?proyecto(?: actual)?", "prepare my workspace"), (@"(?:abre|abri) (?:mi |el )?(?:ultimo proyecto|proyecto anterior)", "open my last project"),
        (@"(?:configura|define|guarda|establece|recuerda) (?:mi |el )?(?:espacio|area|entorno) (?:de |para )(?:la |el |los )?(?<s>ideas?|investigacion|guion|grabacion|edicion|miniaturas?|seo|publicacion|programacion|aprobacion|analisis|general|trabajo(?: general)?)[ :,]*(?:con |a |como )?[ :]*(?<a>.+)", "set ${s:stage} workspace: ${a}"),
        ($@"{Quita} (?:los |las )?(?:silencios?|pausas)(?: (?:de|del|en|a) .+)?", "remove the silence"), ($@"(?:{Crea}|escribe) (?:los )?subtitulos.*|transcribe.*", "make subtitles"),
        (@"(?:busca|buscar|encuentra)(?:me)? (?:la |mi )?(?:ultima )?grabacion(?<w>.*)", "find my latest recording${w:day}"),
        ($@"{Abre} (?:la |el |mi )?(?:ultim[oa] )(?<t>grabacion|captura(?: de pantalla)?|descarga|archivo descargado|foto|imagen|clip)(?<w> de (?:ayer|hoy))?", "open my latest ${t:thing}"), ($@"{Abre} (?:la |el |mi )?(?<t>grabacion|captura(?: de pantalla)?|clip) de (?<w>ayer|hoy)|la (?<t>grabacion|captura(?: de pantalla)?) de (?<w>ayer|hoy)", "open the ${t:thing} from ${w:day}"),
        ($@"{Abre} (?:la |mi )?(?:carpeta )(?:de |del )?(?:mis |los |las )?(?<f>descargas|documentos|escritorio|capturas(?: de pantalla)?|grabaciones|imagenes|fotos|videos|musica)|{Abre} (?:las |los |mis |el )?(?<f>descargas|documentos|escritorio|grabaciones|capturas(?: de pantalla)?)", "open the ${f:folder} folder"),
        ($@"{Abre} {El}(?:{Archivo})(?: (?:llamad[oa]|que se llama|de|del|con))? (?<n>.+)", "open the file called ${n}"), ($@"{Busca} {El}(?:{Archivo})(?: (?:llamad[oa]|que se llama|de|del|con))? (?<n>.+)", "find the file called ${n}"),
        ($@"(?:{Abre}|{Toca}|{Muestra}|elige|escoge|quiero|prueba)? ?(?:el|la) (?<n>primer[oa]?|segund[oa]|tercer[oa]?|cuart[oa]|quint[oa]|ultim[oa]|otr[oa]|siguiente|anterior)(?: (?:video|archivo|resultado|opcion|uno|grabacion))?", "open the ${n:order} one"), ($@"(?:{Abre}|elige|escoge|opcion)(?: el| la)?(?: numero| opcion)? (?<n>[1-5]|uno|dos|tres|cuatro|cinco)", "open number ${n:num}"), (@"(?:abrelo|abrela|abrilo|reproducelo|ponlo|muestramelo|abre (?:eso|ese|esa))", "open it"),
        ($@"(?:{Abre}|{Toca}|dale clic (?:al|a)) (?:el |la |ese |esa )?(?<k>video|clip|enlace|link) (?:de(?:l)?|que dice|sobre|donde|llamado|titulado) (?<q>.+)", "play the ${q} ${k:kind}"),
        (@"donde (?:esta|queda) (?:el |la )(?<k>boton|opcion|menu|pestana|icono|ajuste|campo)(?: de| del| para)? (?<l>.+)", "where is the ${l} button"), (@"(?:haz|hace|dale|da|hacer) (?:doble )?(?:clic|click|clik)(?: en| a| sobre)?(?:l)? (?:el |la |los )?(?:boton |opcion |pestana |enlace )?(?:de |del )?(?<l>.+)", "click ${l}"), ($@"(?:{Presiona}|selecciona|cliquea|clickea) (?:el |la |en |a )?(?:boton |opcion |pestana |enlace )?(?:de |del )?(?<l>.+)", "click ${l}"),
        (@"(?:teclea|tipea|escribe el texto|escribe literalmente|escribe:|escribi:)[ :]*(?<t>.+)", "type ${t}"),
        // the world outside
        ($@"(?:como (?:esta|estara|va a estar)|que tal(?: esta)?|cual es|{Muestra}|que) ?(?:el )?(?:clima|tiempo(?= (?:hoy|manana|en|para|hace)|$)|pronostico)(?: del (?:tiempo|clima))?(?: hace| hara)?(?<d>(?: (?:de |para )?(?:hoy|manana|ahora|afuera))*)(?: (?:en|de|para) (?<p>.+?))?(?: (?:hoy|manana|ahora))?|(?:clima|pronostico)(?<d>(?: (?:de |para )?(?:hoy|manana))*)(?: (?:en|de|para) (?<p>.+?))?(?: (?:hoy|manana))?", "weather${p:in}"),
        (@"(?:va a llover|llovera|esta lloviendo|llueve|hace (?:frio|calor|sol)|hara (?:frio|calor|sol)|va a hacer (?:frio|calor|sol))(?: (?:hoy|manana|ahora|afuera))*(?: en (?<p>.+?))?(?: hoy| manana)?", "weather${p:in}"), (@"(?:vivo en|mi ciudad es|estoy en la ciudad de|cambia mi ciudad a) (?<p>.+)", "i live in ${p}"),
        (@"(?:sincroniza|sincronizar)(?: todo| mis cuentas)?|(?:revisa|checa|chequea|mira) (?:mi |el |la )?(?:correo|mail|email|calendario|bandeja(?: de entrada)?)", "sync"),
        (@"(?:como estas|como te va|como andas|que tal|estado(?: del sistema)?|estas ahi|estas (?:en linea|funcionando|activo)|todo bien)", "status"), (@"(?:ayuda|que (?:puedes|podes|sabes) hacer|comandos|como funcionas|que haces)", "help"),
        (@"(?:busca|buscar|busque|googlea)(?:me)? (?:en (?<w>google|youtube|internet|la web) )(?<q>.+)|(?:busca|buscar|busque|googlea)(?:me)? (?!mis? )(?<q>.+?)(?: en (?<w>google|youtube|internet|la web))?", "search ${w:where} for ${q}"),
        // explained with pictures, then the plain question
        (@"(?:puedes |podes |quiero que me )?(?:explica|explique|expliques|muestra|mostra|ensena|cuenta|dame|habla)(?:me)?(?: (?:informacion|info|datos|detalles))?(?: (?:sobre|de|del|acerca de|que es|que son|como funcionan?))? ?(?:el |la |los |las |un |una )?(?<t>.+?) (?:de (?:forma|manera|modo) visual|visualmente|en (?:estilo|modo|formato|forma) visual|con (?:imagenes|fotos|dibujos))", "explain ${t} visually"),
        (@"(?:sabes )?(?:quien(?:es)? (?:es|fue|era|son|fueron)|que (?:es|son|fue|era|eran|significa)|explica(?:me)? que (?:es|son)|dime (?:que|quien) (?:es|fue|son)|(?:hablame|cuentame|contame|informacion|info) (?:de|del|sobre|acerca de)|explica(?:me)?|define) (?:un |una |el |la |los |las |a )?(?<t>.+)", "what is ${t}"),
        // whatever is left of opening and closing means a program or a site
        ($@"(?:{Abre}|entra a|ve a|visita|navega a|ir a) (?:la |el )?(?:pagina |sitio |web )?(?:de |web )?(?<s>(?:https?://)?[\w-]+(?:\.[\w-]+)+(?:/\S*)?)", "open ${s}"), ($@"(?:{Cierra}|mata|termina el programa) (?:la ventana de |la app (?:de )?|la aplicacion (?:de )?|el programa ){{0,1}}{El}(?<a>.+)", "close ${a}"), ($@"(?:{Abre}|entra a|ve a) (?:la app (?:de )?|la aplicacion (?:de )?|el programa |el juego )?{El}(?<a>.+)", "open ${a}"),
        ($@"{Toca} (?<q>.{{3,}})", "play ${q}"),
    }.Select(r => (new Regex($@"^(?:{r.Item1})$", O & ~RegexOptions.Compiled), r.Item2)).ToArray(); // not compiled: that would cost seconds at start-up to save microseconds later

    static readonly Regex Polite = new(@"^(?:por favor|porfa(?:vor)?|oye|bueno|hola|mira|che|entonces|ahora|quise decir|queria decir|me referia a|me refiero a|digo|(?:me )?(?:puedes|podes|podrias|puede|podria)|quiero que(?: me)?|necesito que(?: me)?)[ ,]+(?=\S)", O), Trailing = new(@"[ ,]+(?:por favor|porfa(?:vor)?|gracias|ya mismo|ahora mismo|ahorita|de una)$", O);
    static readonly Regex Known = new(@"^(?:hablar|continuar|ver mi|hacer)", O);

    // One request is read several times on its way: as a command, as several, as a question. The work is done once.
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _seen = new();
    /// <summary>The sentence as the English command it asks for, or unchanged when it is none.</summary>
    public static string Canon(string said)
    {
        if (_seen.TryGetValue(said, out var known)) return known; var c = Work(said); if (_seen.Count > 100) _seen.Clear(); if (!c.StartsWith("remind me")) _seen[said] = c; return c;
    }
    static string Work(string said)
    {
        var s = said.Normalize().Trim().TrimStart('¿', '¡', ' '); while (s.Length > 0 && s[^1] is '?' or '!' or '.' or ' ' or ',') s = s[..^1]; if (s.Length is 0 or > 220) return said;
        s = Swap(s, Focus, _ => "deep focus mode"); if (Math_(s) is { } sum) return sum; if (Try(s) is { } first) return first;
        // "¿Puedes abrir Chrome, por favor?" is "abrir Chrome".
        for (var was = ""; was != s;) { was = s; var f = Fold(s); if (Polite.Match(f) is { Success: true } p && !Known.IsMatch(f[p.Length..])) s = s[p.Length..]; f = Fold(s); if (Trailing.Match(f) is { Success: true } t && t.Index > 0) s = s[..t.Index]; if (was != s && Try(s) is { } hit) return hit; }
        return s.StartsWith("deep focus") || s.Contains("deep focus mode") ? s : said;
    }
    static readonly Regex Focus = new(@"(?<!\w)(?:modo (?:de )?)?enfoque profundo(?!\w)", O);

    static string? Try(string s)
    {
        var f = Fold(s); foreach (var (rx, to) in Rules) if (rx.Match(f) is { Success: true } m) return Regex.Replace(to, @"\$\{(\w+)(?::(\w+))?\}", x => { var g = m.Groups[x.Groups[1].Value]; return Put(g.Success ? s.Substring(g.Index, g.Length).Trim() : "", x.Groups[2].Value); }).Trim(); return null;
    }

    /// <summary>A piece of the sentence, translated when it is a word of the command and copied when it is a name.</summary>
    static string Put(string v, string kind)
    {
        var f = Fold(v).ToLowerInvariant(); bool Has(string x) => f.StartsWith(x);
        switch (kind)
        {
            case "": return v;
            case "num": return N(v).ToString(); case "minute": return v.Length == 0 ? "" : $"{N(v)} minute "; case "unit": return Unit(v); case "by": return v.Length == 0 ? "" : " by " + v; case "for": return v.Length == 0 ? "" : " for " + Lengths(v, true); case "in": return v.Length == 0 ? "" : " in " + v; case "sponsored": return v.Length == 0 ? "" : "sponsored "; case "all": return v.Length == 0 ? "" : "all ";
            case "quiet": return Has("sil") ? "quiet" : Has("no") ? "do not disturb" : Has("pri") ? "privacy" : Has("gra") ? "recording" : Has("reu") ? "meeting" : "gaming";
            case "profile": return Has("eq") || Has("ba") ? "balanced" : Has("ren") || Has("alto") ? "performance" : "eco";
            case "alarm": return Has("ala") ? "alarm" : Has("rec") ? f.EndsWith('s') ? "reminders" : "reminder" : "timer";
            case "side": return Has("izq") ? "left" : "right";
            case "stage": return Has("inv") ? "research" : Has("gui") ? "script" : Has("gra") ? "recording" : Has("edi") ? "editing" : Has("min") ? "thumbnail" : Has("tra") ? "work" : Has("ide") ? "idea" : Has("pub") ? "published" : Has("pro") ? "scheduled" : Has("apr") ? "approval" : Has("ana") ? "analysis" : f;
            case "panel": return Has("sis") ? "system" : Has("hoy") ? "today" : Has("con") && f.Contains("cim") ? "knowledge" : Has("inv") ? "research" : Has("tar") ? "task" : Has("res") ? "answer" : "controls";
            case "thing": return Has("gra") ? "recording" : Has("cap") ? "screenshot" : Has("desc") || Has("arch") ? "download" : Has("clip") ? "clip" : "photo";
            case "folder": return Has("desc") ? "downloads" : Has("doc") ? "documents" : Has("esc") ? "desktop" : Has("cap") ? "screenshots" : Has("gra") ? "recordings" : Has("im") || Has("fo") ? "pictures" : Has("mu") ? "music" : "videos";
            case "day": return f.Contains("ayer") ? kindDay("yesterday") : f.Contains("hoy") ? kindDay("today") : ""; string kindDay(string d) => v.Length > 5 ? " " + d : d;
            case "order": return Has("pri") ? "first" : Has("seg") ? "second" : Has("ter") ? "third" : Has("cua") ? "fourth" : Has("qui") ? "fifth" : Has("ult") ? "last" : Has("otr") ? "other" : Has("sig") ? "next" : "previous";
            case "kind": return Has("enl") || Has("lin") ? "link" : Has("cl") ? "clip" : "video";
            case "where": return Has("you") ? "youtube" : "google";
            case "channel": return Regex.IsMatch(f, @"^(?:mi )?canal (?:favorito|preferido)$") || Regex.IsMatch(f, @"^mi canal$") ? "my favourite channel" : v;
            case "key": return Regex.Replace(f, @" ?\+ ?| mas | y ", " ").Replace("mayus", "shift").Replace("intro", "enter").Replace("tabulador", "tab").Replace("barra espaciadora", "space").Replace("espacio", "space").Replace("suprimir", "delete").Replace("borrar", "backspace").Replace("retroceso", "backspace").Replace("inicio", "home").Replace("flecha ", "").Replace("arriba", "up").Replace("abajo", "down").Replace("izquierda", "left").Replace("derecha", "right").Replace("fin", "end");
            case "steps": return Swap(v, new Regex(@"\s*,?\s+(?:y luego|luego|y despues|despues|y)\s+", O), _ => ", ");
            // Only the time decides whether this is an alarm or a thing to do, so it is written in a form the rules see.
            case "remind": { var t = Lengths(Times(v, DateTimeOffset.Now), false); return Regex.IsMatch(t, @"(?<!\w)(?:in \d+ (?:sec|min|hour)|at \d{1,2}(?::\d\d)? [ap]m)|\d ?[ap]m\b", RegexOptions.IgnoreCase) ? t : "to " + Regex.Replace(v, @"^(?:que |de |a )", "", RegexOptions.IgnoreCase); }
        }
        return v;
    }

    // ------------------------------------------------------------ sums

    static readonly Regex Asks = new(@"^(?:cuanto (?:es|son|da|seria|hace)|calcula(?:me)?|cual es (?:el resultado de|el|la)|resuelve|que (?:es|da))\s+(?=.*\d)", O);
    static string? Math_(string s)
    {
        if (!s.Any(char.IsDigit)) return null; var f = Fold(s).ToLowerInvariant(); var asked = Asks.IsMatch(f); f = Asks.Replace(f, ""); var t = f;
        t = Regex.Replace(t, @"(?<=\d)\s*(?:%|por ?ciento)\s*(?:de|del)\s*(?=[\d(])", "% of "); t = Regex.Replace(t, @"^el (?=\d)", ""); t = Regex.Replace(t, @"raiz cuadrada de\s*", "square root of "); t = Regex.Replace(t, @"\bal cuadrado\b", "squared"); t = Regex.Replace(t, @"\bal cubo\b", "cubed"); t = Regex.Replace(t, @"\belevado a(?: la)?\b", "to the power of");
        t = Regex.Replace(t, @"\b(?:multiplicado )?por\b", "times"); t = Regex.Replace(t, @"\b(?:dividido )?entre\b|\bdividido(?: por)?\b", "divided by"); t = t.Replace("divided by times", "divided by"); t = Regex.Replace(t, @"\bmas\b", "plus"); t = Regex.Replace(t, @"\bmenos\b", "minus");
        // Whatever still holds another word was not a sum.
        var bare = Regex.Replace(t, @"% of|square root of|squared|cubed|to the power of|times|divided by|plus|minus|(?<=\d)\s*x\s*(?=\d)", ""); if (bare.Any(char.IsLetter) || t == f && !asked) return null; return (asked ? "what is " : "") + t;
    }

    // ------------------------------------------------------------ words that come from the program

    static readonly Dictionary<string, string> Said = new(StringComparer.OrdinalIgnoreCase)
    {
        ["idea"] = "la idea", ["research"] = "investigación", ["script"] = "guion", ["recording"] = "grabación", ["editing"] = "edición", ["thumbnail"] = "miniatura", ["approval"] = "aprobación", ["scheduled"] = "programación", ["published"] = "publicación", ["analysis"] = "análisis", ["general"] = "trabajo general",
        ["screenshot"] = "captura de pantalla", ["download"] = "descarga", ["downloaded file"] = "descarga", ["photo"] = "foto", ["picture"] = "imagen", ["footage"] = "grabación", ["clip"] = "clip", ["video"] = "video", ["link"] = "enlace",
        ["downloads"] = "Descargas", ["documents"] = "Documentos", ["desktop"] = "Escritorio", ["screenshots"] = "Capturas", ["recordings"] = "Grabaciones", ["pictures"] = "Imágenes", ["videos"] = "Videos", ["music"] = "Música", ["left"] = "izquierda", ["right"] = "derecha",
        ["offer"] = "oferta", ["negotiating"] = "en negociación", ["agreed"] = "acordado", ["revision"] = "con cambios pendientes", ["approved"] = "aprobado", ["payment"] = "en pago", ["proposed"] = "propuesto", ["confirmed"] = "confirmado", ["expected"] = "esperado", ["invoiced"] = "facturado", ["overdue"] = "vencido", ["received"] = "recibido", ["paid"] = "pagado", ["observer"] = "observador", ["balanced"] = "equilibrado", ["autonomous"] = "autónomo",
    };
    /// <summary>The Spanish for a word the program uses inside, or the word itself.</summary>
    public static string Word(string s) => Said.GetValueOrDefault(s, s);
}
