using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using Itachi.Core;
using Itachi.Core.Wire;
using static Itachi.Control.Kit;

namespace Itachi.Control;

static class Program
{
    [STAThread] static void Main(string[] a) { using var one = new Mutex(true, @"Local\ItachiSettings-" + Peer.Name, out var mine); if (!mine) return; var app = new Application(); app.Run(new Window_(a.FirstOrDefault() ?? "AI")); }
}

/// <summary>Everything the owner can inspect or change. It runs only while open and holds nothing itself.</summary>
sealed partial class Window_ : Window
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int n);
    readonly PipeClient _core = new(); readonly StackPanel _page = new() { HorizontalAlignment = HorizontalAlignment.Left }; readonly StackPanel _nav = new(); readonly TextBlock _say = Text("", 15, Mist); readonly ScrollViewer _scroll; string _at = ""; int _turn;
    readonly (string Name, Func<Task> Draw)[] _pages; Dictionary<string, string> _set = [];

    public Window_(string first)
    {
        Title = "Ajustes de ITACHI"; Width = 1160; Height = 800; MinWidth = 860; MinHeight = 480; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Ground; FontFamily = Anek; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        _pages = [("Inicio", Start), ("Tú", You), ("AI", Ai), ("Sin conexión", Offline), ("Voz", Voice), ("Conexiones", Connections), ("Permisos", Permissions), ("Memoria", Memory_), ("Jornada", Day), ("Comportamiento", Behaviour), ("Historial", History), ("Uso", Usage), ("Acerca de", About)];
        foreach (var (n, _) in _pages) { var b = Do(n, () => Go(n), Faint, 18); b.Margin = new(0, 0, 0, 7); _nav.Children.Add(b); }
        _scroll = new() { Content = _page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }; _scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Thin); _scroll.SizeChanged += (_, e) => _page.Width = Math.Min(860, Math.Max(400, e.NewSize.Width - 40));
        var g = new Grid { Margin = new(48, 36, 32, 22) }; g.ColumnDefinitions.Add(new() { Width = new(168) }); g.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); g.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) }); g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.Children.Add(_nav); Grid.SetColumn(_scroll, 1); g.Children.Add(_scroll); Grid.SetRow(_say, 1); Grid.SetColumn(_say, 1); _say.Margin = new(0, 12, 0, 0); _say.MinHeight = 24; AutomationProperties.SetLiveSetting(_say, AutomationLiveSetting.Polite); g.Children.Add(_say); Content = g;
        Say = s => Dispatcher.Invoke(() => { _say.Text = s; }); SourceInitialized += (_, _) => { var h = new WindowInteropHelper(this).Handle; int on = 1, ground = 0x110F0D; DwmSetWindowAttribute(h, 20, ref on, 4); DwmSetWindowAttribute(h, 35, ref ground, 4); DwmSetWindowAttribute(h, 34, ref ground, 4); };
        Loaded += async (_, _) => { try { await _core.Connect(4000); await Go(_pages.Any(p => p.Name == first) ? first : "AI"); } catch (Exception e) when (e is TimeoutException or IOException) { _page.Children.Add(Text("ITACHI no está abierto. Ábrelo y vuelve a abrir esta ventana.", 20).Gap(t: 60)); } }; Closed += (_, _) => _core.Dispose();
    }

    async Task Go(string name)
    {
        var n = ++_turn; _at = name; foreach (var b in _nav.Children.OfType<Button>()) ((TextBlock)b.Content).Foreground = AutomationProperties.GetName(b) == name ? Ice : Faint;
        _set = (await Call("settings")).Deserialize<Dictionary<string, string>>() ?? []; if (n != _turn) return; _page.Children.Clear(); _say.Text = ""; _scroll.ScrollToTop(); await _pages.First(p => p.Name == name).Draw();
    }
    Task<JsonElement> Call(string m, object? a = null) => _core.Call(m, a ?? new { }, 600_000);
    Func<string, Task> Keep(string key) => async v => { await Call("settings.set", new { key, value = v }); _set[key] = v; Say?.Invoke("Guardado."); };
    string V(string k, string d) => _set.GetValueOrDefault(k) is { Length: > 0 } v ? v : d; bool On(string k) => V(k, "false") is "true" or "1" or "on";
    void Put(params UIElement[] e) { foreach (var x in e) _page.Children.Add(x); }
    static string When(JsonElement e, string n) => DateTimeOffset.TryParse(e.Str(n), out var t) ? t.LocalDateTime.Date == DateTime.Today ? t.LocalDateTime.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture) : t.LocalDateTime.ToString("d MMM", Itachi.Core.Mind.Spanish.Culture).TrimEnd('.') + ", " + t.LocalDateTime.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture) : "nunca";

    async Task Connections()
    {
        var list = await Call("connectors"); var google = list.EnumerateArray().Any(c => c.Str("id") is "gmail" or "calendar" && c.Str("state") is not "setup");
        foreach (var c in list.EnumerateArray())
        {
            var st = c.Str("state"); var (word, ink) = st switch { "connected" => ("Conectado", Good), "broken" => ("No funciona", Amber), "waiting" => ("Sin comprobar", Mist), "limited" => ("Limitado", Mist), "unsupported" => ("No disponible", Faint), _ => ("Sin conectar", Faint) };
            var does = string.Join("; ", c.GetProperty("abilities").EnumerateArray().Select(a => a.Str("what"))); Put(Row(c.Str("name")!, $"{(does.Length > 0 ? char.ToUpper(does[0]) + does[1..] + ". " : "")}{c.Str("detail")}{(c.Str("synced") != null ? $" Última revisión: {When(c, "synced")}." : "")}", Text(word, 16, ink)));
        }
        Put(Head("Google"), Text("Crea un cliente OAuth de escritorio en tu propio proyecto de Google Cloud y pega aquí su ID y su secreto. Toma unos diez minutos, una sola vez, y es gratis. Los datos se cifran para tu cuenta de Windows y no se vuelven a mostrar.", 15, Mist), Do("Abrir la guía", () => { Guide("INTEGRATIONS.md"); return Task.CompletedTask; }).Gap(t: 6));
        Put(Row("ID de cliente", "Presiona Enter para guardar.", Secret("google.client")), Row("Secreto de cliente", null, Secret("google.secret")), Row("Permitir borradores de respuesta en Gmail", "Agrega permiso para escribir borradores. ITACHI no tiene forma de enviar correos.", Switch("Permitir borradores de respuesta en Gmail", On("google.drafts"), Keep("google.drafts"))), Row("Llevar una hoja de patrocinios", "Una hoja de cálculo que crea ITACHI. No puede ver las demás.", Switch("Llevar una hoja de patrocinios", On("sheets.sponsorships"), Keep("sheets.sponsorships"))));
        Put(Do("Iniciar sesión en Google", async () => { Say?.Invoke("Termina de iniciar sesión en tu navegador."); await Call("google.signin"); await Go("Conexiones"); }).Gap(t: 14), Do("Cerrar sesión y retirar el permiso", async () => { await Call("google.signout"); await Go("Conexiones"); }, Mist).Gap(t: 4));
        Put(Head("GitHub"), Row("Token de GitHub", "Basta un token detallado con acceso de solo lectura.", Secret("github")));
        var code = new StackPanel(); Put(Head("Teléfono"), Text("La página de tu teléfono funciona en tu propia cuenta gratuita de Cloudflare, que solo guarda texto cifrado. Los pasos están en la guía.", 15, Mist), Row("Dirección de tu nodo", "Escríbela para crear claves nuevas y un código de vinculación. Un teléfono vinculado antes dejará de funcionar.", Field("Dirección de tu nodo", V("phone.url", ""), async u => { if (u.Length == 0) { await Call("phone.unpair"); await Go("Conexiones"); return; } var r = await Call("phone.pair", new { url = u }); ShowPairing(code, r); }, 340)), code);
        Put(Do("Comprobar todo ahora", async () => { Say?.Invoke("Comprobando."); await Call("connectors.sync"); await Go("Conexiones"); }).Gap(t: 22));
        Put(Head("Otros asistentes en esta PC"), Row("Permitir que usen ITACHI", "Claude Desktop o Claude Code podrán leer tu plan y tu memoria, y agregar tareas. Nada más. Lo que lean llega a su proveedor. Los pasos están en la guía.", Switch("Permitir que otros asistentes usen ITACHI", On("mcp"), Keep("mcp"))));
        var chats = await Call("chats"); Put(Head("Conversaciones anteriores"), Text(chats.GetArrayLength() == 0 ? "No se ha importado nada. Usa el archivo de exportación de ChatGPT, Claude o Google Takeout." : string.Join("   ", chats.EnumerateArray().Select(c => $"{c.Str("source")}: {c.Num("conversations")}")), 15, Mist), Do("Importar un archivo exportado", async () => { var d = new Microsoft.Win32.OpenFileDialog { Filter = "Exportaciones|*.zip;*.json" }; if (d.ShowDialog(this) != true) return; var r = await Call("chats.import", new { file = d.FileName }); await Go("Conexiones"); Say?.Invoke($"{r.Num("added")} agregadas, {r.Num("updated")} actualizadas."); }).Gap(t: 8));
    }
    /// <summary>The code is the key. It is drawn here, on this screen, and kept nowhere else.</summary>
    static void ShowPairing(StackPanel at, JsonElement r)
    {
        using var g = new QRCoder.QRCodeGenerator(); using var d = g.CreateQrCode(r.Str("link")!, QRCoder.QRCodeGenerator.ECCLevel.M); var png = new QRCoder.PngByteQRCode(d).GetGraphic(8); var i = new System.Windows.Media.Imaging.BitmapImage(); i.BeginInit(); i.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; i.StreamSource = new MemoryStream(png); i.EndInit();
        FrameworkElement Copy(string n, string v) => Row(n, v, Do("Copiar", () => { Clipboard.SetText(v); Say?.Invoke("Copiado."); return Task.CompletedTask; })); at.Children.Clear(); at.Children.Add(Text("Configura estos dos valores en el nodo y luego escanea el código con tu teléfono. No dejes que nadie más lo fotografíe.", 15, Mist).Gap(t: 12)); at.Children.Add(Copy("PC_HASH", r.Str("pcHash")!)); at.Children.Add(Copy("PHONE_HASH", r.Str("phoneHash")!)); at.Children.Add(new Image { Source = i, Width = 230, Height = 230, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 18, 0, 0) });
    }
    FrameworkElement Secret(string n, Func<Task>? then = null) => Field(n, "", async v => { await Call("secret.set", new { name = n, value = v }); Say?.Invoke("Guardado y cifrado."); if (then != null) await then(); }, 260, true);

    async Task Permissions()
    {
        Put(Row("Cuánto puedo hacer por mi cuenta", "Observador sugiere y nunca actúa. Equilibrado hace lo que se puede deshacer y pregunta por el resto. Autónomo también hace clic y escribe en las apps que hayas permitido.", Pick("Autonomía", [("observer", "Observador"), ("balanced", "Equilibrado"), ("autonomous", "Autónomo")], V("autonomy", "balanced"), Keep("autonomy"))));
        var caps = await Call("capabilities"); var grants = (await Call("grants")).EnumerateArray().ToList();
        foreach (var (risk, head, about) in new[] { ("reversible", "Se puede deshacer", ""), ("consequential", "Cambia algo fuera de ITACHI", ""), ("irreversible", "No se puede deshacer", "Estas acciones siempre preguntan, sin importar lo elegido arriba.") })
        {
            Put(Head(head)); if (about.Length > 0) Put(Text(about, 15, Mist)); foreach (var c in caps.EnumerateArray().Where(c => c.Str("risk") == risk && c.Bool("ownerOnly") != true))
            {
                var id = c.Str("id")!; var g = grants.FirstOrDefault(x => x.Str("capability") == id && x.Str("scope") == "*"); var now = g.ValueKind == JsonValueKind.Object ? g.Str("mode")! : "ask"; var what = c.Str("what")!; (string, string)[] of = risk == "irreversible" ? [("ask", "Preguntar"), ("nunca", "Nunca")] : [("ask", "Lo habitual"), ("always", "Siempre"), ("nunca", "Nunca")];
                Put(Row(char.ToUpper(what[0]) + what[1..], null, Pick(what, of, now, async v => { await Call("grants.set", new { capability = id, mode = v }); Say?.Invoke("Guardado."); })));
            }
        }
        var narrow = grants.Where(g => g.Str("scope") != "*").ToList(); if (narrow.Count > 0) { Put(Head("Permitido para una app o un sitio")); foreach (var g in narrow) Put(Row($"{g.Str("capability")}, {g.Str("scope")}", g.Str("mode"), Do("Quitar", async () => { await Call("grants.set", new { capability = g.Str("capability"), scope = g.Str("scope"), mode = "ask" }); await Go("Permisos"); }, Mist))); }
    }

    async Task Memory_()
    {
        var found = new StackPanel(); async Task Find(string q)
        {
            var r = await Call("memory", new { query = q }); found.Children.Clear(); if (r.GetArrayLength() == 0) found.Children.Add(Text(q.Length == 0 ? "Todavía no recuerdo nada. Dile a ITACHI “recuerda que…”." : "Sin coincidencias.", 17, Mist).Gap(t: 24)); string last = "";
            foreach (var f in r.EnumerateArray())
            {
                if (f.Str("entity") != last) { last = f.Str("entity")!; found.Children.Add(Head(char.ToUpper(last[0]) + last[1..])); } var id = f.Str("id")!; var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(Field(f.Str("key")!, f.Str("value")!, async v => { await Call("memory.correct", new { id, value = v }); await Find(q); }, 340)); row.Children.Add(Do("Olvidar", async () => { await Call("memory.forget", new { id }); await Find(q); }, Mist).Gap(18));
                found.Children.Add(Row(f.Str("key")!, $"{char.ToUpper(f.Str("certainty")![0])}{f.Str("certainty")![1..]}. {(f.Str("source") is "you told me" or "owner" ? "You told me" : "From " + f.Str("source"))}, {When(f, "updated")}", row));
            }
        }
        var box = (TextBox)Field("Buscar en la memoria", "", Find, 420); box.TextAlignment = TextAlignment.Left; box.HorizontalAlignment = HorizontalAlignment.Left; Put(Text("Busca lo que recuerdo, cámbialo o haz que lo olvide. Presiona Enter.", 15, Mist), box, found); await Find("");
    }

    async Task Voice()
    {
        var sound = await Call("audio"); var ai = await Call("ai"); var gemini = ai.Str("voice") == "gemini"; (string, string)[] Of(string n) => [("", "Lo que elija Windows"), .. sound.GetProperty(n).EnumerateArray().Select(d => (d.Str("id")!, d.Str("name")!))];
        FrameworkElement Device(string title, string list, string key) { var at = new StackPanel(); var all = Of(list); var now = V(key, ""); return Stack(Row(title, null, Side(Text(all.FirstOrDefault(d => d.Item1 == now) is { Item2: { } w } ? w : "No está conectado", 16, Mist), Do("Cambiar", () => { Offer(at, all, now, async v => { await Keep(key)(v); await Go("Voz"); Say?.Invoke("Guardado. Se usará la próxima vez que me hables."); }); return Task.CompletedTask; }))), at); }
        var s = await Call("status"); if (s.TryGetProperty("voice", out var v) && v.ValueKind == JsonValueKind.Object) Put(Row("Estoy hablando con", v.Str("fallback") ?? "Esto es lo que se usa de verdad en este momento.", Text(v.Str("provider") == "gemini-live" ? "Gemini Live" : "Esta PC", 16, Good)));
        if (!gemini) Put(Row("Clave de Gemini", "Me da la voz natural. Es gratis dentro de los límites de Google. Pégala y presiona Enter.", Side(Secret("gemini", () => Go("Voz")), Link("Obtener una clave", "https://aistudio.google.com/apikey"))));
        Put(Device("Micrófono", "microphones", "voice.microphone"), Device("Altavoces", "speakers", "voice.speakers"), Row("Uso audífonos", "Así siempre puedes interrumpirme hablando.", Switch("Uso audífonos", On("voice.headphones"), Keep("voice.headphones"))));
        Put(Row("Servicio de voz", "Gemini es la voz natural y necesita una clave. Sin ella, o sin internet, uso lo que hay en esta PC, que necesita la voz y el oído sin conexión.", Pick("Servicio de voz", [("gemini", "Primero Gemini"), ("local", "Solo esta PC")], V("voice.provider", "gemini"), Keep("voice.provider"))), Row("Llamarme por mi nombre", "Espera “Itachi” o “Jarvis” en esta PC. El micrófono queda abierto mientras esté activo. Con ruido se le escapan más llamados.", Switch("Llamarme por mi nombre", On("voice.wake"), Keep("voice.wake"))), Row("Decir las respuestas en voz alta", null, Pick("Decir las respuestas en voz alta", [("false", "Sí"), ("true", "No")], On("voice.silent") ? "true" : "false", Keep("voice.silent"))));
        Put(Row("Voz en español de esta PC", "Necesita la voz sin conexión.", Pick("Voz en español", [("29", "Alex"), ("28", "Dora")], V("voice.local.es", "29"), Keep("voice.local.es"))), Row("Voz en inglés de esta PC", "Necesita la voz sin conexión.", Pick("Voz en inglés", [("26", "George"), ("27", "Lewis"), ("24", "Daniel"), ("16", "Michael"), ("21", "Emma"), ("3", "Heart")], V("voice.local.en", "26"), Keep("voice.local.en"))), Row("Voz en hindi de esta PC", null, Pick("Voz en hindi", [("33", "Omega"), ("34", "Psi"), ("31", "Alpha"), ("32", "Beta")], V("voice.local.hi", "33"), Keep("voice.local.hi"))), Row("Voz de Gemini", "El nombre de una de las voces de Google.", Field("Voz de Gemini", V("voice.gemini", "Charon"), Keep("voice.gemini"), 160)));
        Put(Row("Velocidad de la voz de esta PC", "1 es lo normal.", Field("Velocidad", V("voice.speed", "1"), Keep("voice.speed"), 60)), Row("Esperar a que termines", "Segundos de silencio que cierran tu turno. Súbelo si te interrumpo.", Field("Espera", V("voice.pause", "0.55"), Keep("voice.pause"), 60)), Row("Seguir escuchando después de responder", "Segundos.", Field("Seguir escuchando", V("voice.followup", "8"), Keep("voice.followup"), 60)), Row("Palabras que debo conocer", "Nombres que suelo entender mal, separados por comas.", Field("Palabras que debo conocer", V("voice.words", ""), Keep("voice.words"), 340)), Row("Pronunciaciones", "Palabra=cómo suena, separadas por comas.", Field("Pronunciaciones", V("voice.say", ""), Keep("voice.say"), 340)), Head("Sonido"), Row("Voz", "De 0 a 1", Field("Volumen de la voz", V("volume.voice", "0.9"), Keep("volume.voice"), 80)), Row("Interfaz", null, Field("Volumen de la interfaz", V("volume.interface", "0.7"), Keep("volume.interface"), 80)), Row("Inicio", null, Field("Volumen del inicio", V("volume.startup", "0.8"), Keep("volume.startup"), 80)), Row("Silenciar todo", null, Switch("Silenciar todo", On("mute"), Keep("mute"))));
    }

    Task Day()
    {
        Put(Row("En casa desde", "Comienza tu tiempo personal.", Field("En casa desde", V("routine.home", "13:00"), Keep("routine.home"), 90)), Row("El trabajo empieza", "El resumen llega a esta hora, y un aviso diez minutos antes.", Field("El trabajo empieza", V("routine.start", "15:00"), Keep("routine.start"), 90)), Row("El trabajo termina", "No se planea nada después de esta hora.", Field("El trabajo termina", V("routine.end", "21:00"), Keep("routine.end"), 90)), Row("Publicar cada", "Días entre videos.", Field("Publicar cada", V("cadence.days", "3"), Keep("cadence.days"), 60)), Row("Temas para ideas", "Separados por comas.", Field("Temas", V("creator.topics", ""), Keep("creator.topics"), 340)));
        Put(Head("Disciplina"), Row("Cuando el entretenimiento invade el horario de trabajo", "Suave lo menciona una vez. Contextual habla solo si peligra una fecha límite. Estricta también puede pausar y minimizar las apps que indiques.", Pick("Disciplina", [("disabled", "No"), ("gentle", "Suave"), ("contextual", "Contextual"), ("enforced", "Estricta")], V("discipline", "gentle"), Keep("discipline"))), Row("Apps que puede pausar", "Solo se usa con Estricta. Nunca se cierra nada.", Field("Apps que puede pausar", V("discipline.apps", ""), Keep("discipline.apps"), 340))); return Task.CompletedTask;
    }

    async Task Behaviour()
    {
        Put(Row("Secuencia de inicio", null, Pick("Secuencia de inicio", [("full", "Completa"), ("off", "No")], V("startup.sequence", "full"), Keep("startup.sequence"))), Row("El ojo cuando pienso a fondo", "El Sharingan es rojo. El original es un diseño propio de ITACHI, en dorado.", Pick("El ojo cuando pienso a fondo", [("sharingan", "Sharingan"), ("original", "Original")], V("eye", "sharingan"), Keep("eye"))), Row("Menos movimiento", "Reemplaza el movimiento por fundidos. También se respeta el ajuste de Windows.", Switch("Menos movimiento", On("motion.reduced"), Keep("motion.reduced"))), Row("Iniciar con Windows", null, Switch("Iniciar con Windows", Startup.On, v => { Startup.Set(v == "true"); Say?.Invoke("Guardado."); return Task.CompletedTask; })));
        var list = await Call("workflows"); Put(Head("Tus rutinas")); if (list.GetArrayLength() == 0) Put(Text("Todavía no hay. Prueba “cuando diga hora de grabar, abre OBS y luego no molestar”.", 17, Mist).Gap(t: 12));
        foreach (var w in list.EnumerateArray()) { var n = w.Str("name")!; Put(Row(n, string.Join(", luego ", w.GetProperty("steps").EnumerateArray().Select(x => x.ToString())), Do("Olvidar", async () => { await Call("workflows.forget", new { name = n }); await Go("Comportamiento"); }))); }
    }

    async Task History()
    {
        var s = await Call("status"); Put(Text(s.Bool("historyIntact") == true ? "Aquí está cada acción, y el registro no ha sido alterado." : "Este registro fue alterado fuera de ITACHI.", 15, s.Bool("historyIntact") == true ? Mist : Amber)); var h = await Call("history", new { limit = 80 }); if (h.GetArrayLength() == 0) Put(Text("Todavía no hay acciones.", 17, Mist).Gap(t: 24));
        foreach (var e in h.EnumerateArray().GroupBy(e => e.Str("action")).Select(g => g.OrderByDescending(x => x.Num("seq")).First())) { var ph = e.Str("phase")!; Put(Row(e.Str("objective") is { Length: > 0 } o ? o : e.Str("capability")!, $"{When(e, "at")}, lo pidió {(e.Str("origin") switch { "owner" => "tú", "model" => "el modelo", "system" => "ITACHI", var x => x })}", Text(ph == "done-unverified" ? "Sin confirmar" : char.ToUpper(ph[0]) + ph[1..], 16, ph is "verified" ? Good : ph is "denied" or "failed" or "stopped" ? Amber : Mist))); }
    }

    async Task Usage()
    {
        Put(Text("Lo que se envió este mes. No puedo ver cuánto cobra un servicio; eso aparece en su propia página. El límite diario está en AI.", 15, Mist)); var u = await Call("usage"); if (u.GetArrayLength() == 0) Put(Text("No se ha usado nada este mes.", 17, Mist).Gap(t: 24));
        foreach (var x in u.EnumerateArray()) Put(Row(x.Str("provider")!, $"{x.Num("requests"):N0} solicitudes{(x.Num("unitsIn") > 0 ? $", {x.Num("unitsIn"):N0} de entrada y {x.Num("unitsOut"):N0} de salida" : "")}", Text(x.Str("provider") == "local" ? "En esta PC" : "En línea", 16, Mist)));
        var s = await Call("status"); Put(Head("En este momento"), Row("Memoria que usa el núcleo", null, Text($"{s.Num("memoryMb"):0} MB", 16, Mist)), Row("Modelo local", s.GetProperty("localModel").Str("suspended") is { } w ? $"En pausa porque {w}." : null, Text(s.GetProperty("localModel").Bool("running") == true ? "Cargado" : "Dormido", 16, Mist)));
    }
}

/// <summary>A shortcut in the owner's own Startup folder: visible in Task Manager, removable by hand.</summary>
static class Startup
{
    static string Link => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "ITACHI.lnk");
    public static bool On => File.Exists(Link);
    public static void Set(bool on)
    {
        if (!on) { File.Delete(Link); return; }
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!; var l = sh.CreateShortcut(Link); var look = Path.Combine(AppContext.BaseDirectory, "ItachiSpatial.exe"); if (!File.Exists(look)) look = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "v2", "ItachiSpatial.exe")); var now = File.Exists(look);
        l.TargetPath = now ? look : Path.Combine(AppContext.BaseDirectory, "Itachi.exe"); if (now) l.Arguments = "--quiet-start --rest"; l.WorkingDirectory = Path.GetDirectoryName((string)l.TargetPath); l.Save(); // at sign-in only the small eye appears, never the whole cockpit
    }
}
