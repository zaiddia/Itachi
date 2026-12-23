using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Itachi.Core;
using static Itachi.Control.Kit;

namespace Itachi.Control;

/// <summary>The pages that make a new copy of ITACHI usable: the first steps, the AI it thinks with, and what can run on this PC.</summary>
sealed partial class Window_
{
    static void Web(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
    static Button Link(string word, string url) => Do(word, () => { Web(url); return Task.CompletedTask; });
    /// <summary>The written guide that came with this copy.</summary>
    static void Guide(string name) { for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) { var f = Path.Combine(d.FullName, "docs", name); if (File.Exists(f)) { Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { f }, UseShellExecute = false })?.Dispose(); return; } } Say?.Invoke("La guía no está junto a esta copia. Está en la carpeta docs del código fuente."); }
    static StackPanel Side(params UIElement[] e) { var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; foreach (var x in e) { if (p.Children.Count > 0 && x is FrameworkElement f) f.Margin = new(20, 0, 0, 0); if (x is FrameworkElement m) m.VerticalAlignment = VerticalAlignment.Center; p.Children.Add(x); } return p; }
    static string Gb(double n) => n >= 1e9 ? $"{n / 1e9:0.0} GB" : $"{n / 1e6:0} MB";

    // ------------------------------------------------------------------ first steps

    async Task Start()
    {
        var ai = await Call("ai"); var ready = ai.Bool("ready") == true; var voice = ai.Str("voice") == "gemini";
        Put(Text("Hola. Tres pasos cortos y estoy listo.", 19, Mist));
        Put(Head("1.  Algo con qué pensar"));
        if (ready) Put(Row("Listo", ai.Bool("on") == true ? $"Pienso con {ai.GetProperty("providers").EnumerateArray().First(p => p.Str("id") == ai.Str("chosen")).Str("name")}." : "Pienso en esta PC.", Do("Cambiar", () => Go("AI"))));
        else Put(Row("Lo más rápido: una clave gratuita de Gemini", "Inicia sesión con una cuenta de Google, presiona Create API key, cópiala y pégala aquí. La misma clave me da mi voz natural. En el plan gratuito, Google puede usar lo que digas y escribas para mejorar sus productos.", Link("Obtener una clave gratis", "https://aistudio.google.com/apikey")),
            Row("Pega la clave", "Presiona Enter. Se cifra para tu cuenta de Windows y nunca sale de esta PC, salvo para llegar a Google.", Secret("gemini", async () => { Say?.Invoke("Comprobando la clave."); await Use("gemini"); await Go("Inicio"); Say?.Invoke("La clave funciona. Pruébame: presiona Ctrl+Alt+V y di hola."); })),
            Row("O de otra forma", "ChatGPT, Claude, OpenRouter, Groq o un servidor propio.", Do("Elegir otra IA", () => Go("AI"))), Row("O sin internet", "Necesita una tarjeta gráfica NVIDIA potente y una descarga grande.", Do("Usarla en esta PC", () => Go("Sin conexión"))));
        if (ready && !voice) Put(Row("Voz natural", "Sin una clave de Gemini, hablo y escucho con lo que hay en esta PC.", Do("Configurar la voz", () => Go("Voz"))));
        Put(Head("2.  Sobre ti")); You_(true);
        Put(Head("3.  Cómo llamarme"), Keys("Ctrl+Alt+V", "Háblame. Presiónalo otra vez para terminar."), Keys("Ctrl+Alt+Space", "Escríbeme. Si otro programa usa esa tecla, es Ctrl+Alt+I."), Keys("Ctrl+Alt+H", "Abre o cierra la cabina."), Keys("Ctrl+Alt+X", "Cierra todo y deja de hablar."), Keys("Ctrl+Alt+Y  o  N", "Di sí o no cuando te pida permiso."), Keys("Ctrl+Alt+End", "Parada de emergencia, hasta que escribas “reanuda”."));
        Put(Row("Llamarme por mi nombre", "El micrófono queda abierto en esta PC, esperando “Itachi” o “Jarvis”.", Switch("Llamarme por mi nombre", On("voice.wake"), Keep("voice.wake"))), Row("Iniciar con Windows", null, Switch("Iniciar con Windows", Startup.On, v => { Startup.Set(v == "true"); Say?.Invoke("Guardado."); return Task.CompletedTask; })));
        Put(Text("Todo esto se puede cambiar después. Escríbeme “ajustes” para volver aquí.", 15, Mist).Gap(t: 24), Do("Terminar", () => { Close(); return Task.CompletedTask; }, size: 19).Gap(t: 10, b: 30));
    }
    static FrameworkElement Keys(string key, string what) => Row(key, null, Text(what, 15, Mist));

    void You_(bool brief)
    {
        Put(Row("Cómo llamarte", "Así me dirijo a ti: señor, señora, jefe, tu nombre.", Field("Cómo llamarte", V("address", "señor"), Keep("address"), 160)), Row("A qué te dedicas", "Una frase, como “fotógrafa con un pequeño estudio”. La uso para darte mejores respuestas. Llega a la IA que elijas.", Field("A qué te dedicas", V("about", ""), Keep("about"), 340)), Row("Tu ciudad", "Para el clima.", Field("Tu ciudad", V("city", ""), Keep("city"), 200)));
        if (brief) return;
        Put(Row("Un poco de humor", "Una vez al día como máximo, y nunca sobre algo serio.", Switch("Un poco de humor", V("humour", "true") == "true", Keep("humour"))), Row("Canal de YouTube favorito", "Para “pon el último video de mi canal favorito”.", Field("Canal favorito", V("youtube.favorite", ""), Keep("youtube.favorite"), 260)));
        Put(Head("Dónde están tus archivos"), Row("Carpetas donde puedo buscar", "Separadas por punto y coma. Vacío significa Escritorio, Documentos, Descargas y tus carpetas multimedia.", Field("Carpetas donde puedo buscar", V("files.folders", ""), Keep("files.folders"), 340)), Row("Carpetas de grabaciones", "Separadas por punto y coma. Vacío significa Videos.", Field("Carpetas de grabaciones", V("recordings.folders", ""), Keep("recordings.folders"), 340)));
    }
    Task You() { You_(false); return Task.CompletedTask; }

    // ------------------------------------------------------------------ the AI

    /// <summary>Checks the key, takes the suggested model if none was chosen, and switches this service on.</summary>
    async Task Use(string id)
    {
        var r = await Call("ai.models", new { id }); if (V("cloud.model." + id, "").Length == 0) { var best = r.Str("suggested") ?? throw new InvalidOperationException("La clave funciona, pero no ofrece un modelo adecuado. Escribe tú el nombre de un modelo."); await Call("settings.set", new { key = "cloud.model." + id, value = best }); }
        await Call("settings.set", new { key = "cloud.provider", value = id }); await Call("settings.set", new { key = "mind.cloud", value = "true" });
    }

    async Task Ai()
    {
        var ai = await Call("ai"); var on = ai.Bool("on") == true; var local = ai.Bool("local") == true; var chosen = ai.Str("chosen");
        Put(Row("Ahora mismo pienso con", on && local ? "Ambas están listas. Si la primera no puede responder, lo hace la otra." : null, Text(ai.Bool("ready") != true ? "Nada todavía" : on && ai.GetProperty("providers").EnumerateArray().Any(p => p.Str("id") == chosen && p.Bool("ready") == true) && (!local || V("mind.prefer", "local") == "cloud") ? ai.GetProperty("providers").EnumerateArray().First(p => p.Str("id") == chosen).Str("name")! : local ? "Esta PC" : "Nada todavía", 16, ai.Bool("ready") == true ? Good : Amber)));
        if (local) Put(Row("Preguntar primero a", null, Pick("Preguntar primero a", [("local", "Esta PC"), ("cloud", "IA en línea")], V("mind.prefer", "local"), Keep("mind.prefer"))));
        Put(Row("Usar una IA en línea", "Tus preguntas llegan al servicio de abajo, con tu propia clave.", Switch("Usar una IA en línea", on, async v => { await Keep("mind.cloud")(v); await Go("AI"); })));
        Put(Head("Servicio"));
        foreach (var p in ai.GetProperty("providers").EnumerateArray())
        {
            var id = p.Str("id")!; var name = p.Str("name")!; var mine = id == chosen; var key = p.Bool("key") == true; var open = _open == id || _open == null && mine;
            Put(Row(name, p.Str("cost"), Side(Text(mine && on && p.Bool("ready") == true ? "En uso" : key ? "Clave guardada" : "", 16, mine && on ? Good : Mist), Do(open ? "Cerrar" : "Configurar", async () => { _open = open ? "" : id; await Go("AI"); })), mine ? Ice : null)); if (!open) continue;
            var inside = new StackPanel { Margin = new(28, 0, 0, 14) }; Put(inside); void In(params UIElement[] e) { foreach (var x in e) inside.Children.Add(x); }
            if (id == "custom") In(Row("Dirección", "Para Ollama: http://localhost:11434/v1   Para LM Studio: http://localhost:1234/v1", Field("Dirección", V("cloud.url", ""), Keep("cloud.url"), 320)));
            In(Row(id == "custom" ? "Clave, si la necesita" : "Clave", key ? "Hay una clave guardada. Pega otra para reemplazarla. Presiona Enter." : "Pégala y presiona Enter. Se cifra para tu cuenta de Windows y no se vuelve a mostrar.", p.Str("keyPage") is { Length: > 0 } page ? Side(Secret(p.Str("id") == "gemini" ? "gemini" : "ai." + id, async () => { Say?.Invoke("Comprobando la clave."); await Use(id); _open = id; await Go("AI"); Say?.Invoke("La clave funciona, y este servicio está en uso."); }), Link("Obtener una clave", page)) : Secret("ai." + id, () => Go("AI"))));
            var list = new StackPanel(); In(Row("Modelo", "Presiona “Ver modelos” para elegir entre los que ofrece tu clave.", Side(Field("Modelo", p.Str("model") ?? "", Keep("cloud.model." + id), 260), Do("Ver modelos", async () => { Say?.Invoke("Pidiendo la lista."); var r = await Call("ai.models", new { id }); Say?.Invoke("La clave funciona."); Offer(list, r.GetProperty("models").EnumerateArray().Select(m => (m.ToString(), m.ToString())).ToArray(), p.Str("model"), async v => { await Keep("cloud.model." + id)(v); _open = id; await Go("AI"); Say?.Invoke("Guardado."); }); }))), list);
            var acts = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 12, 0, 0) }; if (!mine || !on) acts.Children.Add(Do("Usar esta", async () => { Say?.Invoke("Comprobando."); await Use(id); _open = id; await Go("AI"); Say?.Invoke($"{name} está en uso."); }).Gap(r: 26));
            acts.Children.Add(Do("Probar", async () => { Say?.Invoke("Haciéndole una pregunta."); var r = await Call("ai.try", new { id }); Say?.Invoke(r.Bool("tools") == true ? $"{r.Str("model")} respondió en {r.Num("ms") / 1000:0.0} segundos y puede usar mis herramientas." : $"{r.Str("model")} responde, pero no usó una herramienta cuando se le pidió. Puede conversar, pero no hacer cosas. Elige otro modelo."); }).Gap(r: 26));
            if (key) acts.Children.Add(Do("Quitar la clave", async () => { await Call("secret.set", new { name = id == "gemini" ? "gemini" : "ai." + id, value = "" }); _open = id; await Go("AI"); Say?.Invoke("Eliminado."); }, Mist)); In(acts);
        }
        Put(Head("Privacidad y límites"), Row("Dejar que la IA en línea vea cosas privadas", "No: el correo, la memoria y las conversaciones anteriores no le llegan, así que no puede ayudar con eso. Sí: se envían al servicio cuando una pregunta los necesita. Un servidor en esta PC siempre puede verlos.", Switch("Dejar que la IA en línea vea cosas privadas", On("cloud.private"), Keep("cloud.private"))), Row("Máximo de solicitudes al día", "Dejo de preguntar a la IA en línea después de esta cantidad. Una pregunta puede usar varias solicitudes.", Field("Máximo de solicitudes al día", V("cloud.day", "200"), Keep("cloud.day"), 80)));
    }
    string? _open;

    // ------------------------------------------------------------------ what runs on this PC

    async Task Offline()
    {
        var r = await Call("parts"); var gpu = r.TryGetProperty("gpu", out var g) && g.ValueKind == JsonValueKind.Object ? g : default; var gb = gpu.Num("gb") ?? 0;
        Put(Text("Estas piezas me permiten trabajar sin internet y dejan todo en esta PC. Todas son opcionales. Vienen de quienes las publican, y reviso cada archivo antes de usarlo.", 15, Mist));
        Put(Row("Tarjeta gráfica", gb == 0 ? "No se encontró una tarjeta NVIDIA, así que aquí solo funcionará la voz sin conexión. Para lo demás, usa una IA en línea." : null, Text(gb == 0 ? "Ninguna" : $"{gpu.Str("name")}, {gb:0} GB", 16, Mist)), Row("Carpeta", $"{r.Str("folder")}\n{Gb(r.Num("free") ?? 0)} libres en esa unidad. Los archivos ya descargados no se mueven.", Do("Cambiar", async () => { var d = new Microsoft.Win32.OpenFolderDialog { Title = "¿Dónde guardo los archivos grandes?" }; if (d.ShowDialog(this) != true) return; await Call("parts.folder", new { folder = d.FolderName }); await Go("Sin conexión"); }))); if (r.Bool("runtime") == false) Put(Row("Microsoft Visual C++ Runtime", "La IA y el oído sin conexión necesitan esta parte gratuita de Windows, y no está en esta PC. La voz funciona sin ella.", Do("Descargarlo de Microsoft", () => { Web("https://aka.ms/vs/17/release/vc_redist.x64.exe"); return Task.CompletedTask; }))); Put(Head("Piezas"));
        var rows = new Dictionary<string, (StackPanel Right, TextBlock Note)>();
        foreach (var p in r.GetProperty("parts").EnumerateArray()) { var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; var note = Text("", 14.5, Mist); Put(Row(p.Str("name")!, $"{p.Str("what")} {p.Str("needs")}".Trim(), right), note); rows[p.Str("id")!] = (right, note); }
        void Fill(JsonElement now)
        {
            var busy = now.Bool("busy") == true;
            foreach (var p in now.GetProperty("parts").EnumerateArray())
            {
                var id = p.Str("id")!; var (right, note) = rows[id]; var have = p.Bool("installed") == true; var mine = p.Bool("busy") == true; var state = $"{have}{mine}{busy}"; var total = p.Num("total") ?? 0;
                note.Text = mine ? $"{p.Str("doing")}, {Gb(p.Num("got") ?? 0)} de {Gb(total)}" : p.Str("failed") ?? ""; note.Foreground = mine ? Signal : Amber; note.Visibility = note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; if ((string?)right.Tag == state) continue; right.Tag = state; right.Children.Clear();
                if (mine) right.Children.Add(Do("Detener", async () => await Call("parts.stop"), Mist));
                else if (have) { right.Children.Add(Text("Instalada", 16, Good)); if (!busy) right.Children.Add(Do("Quitar", async () => { if (_sure != id) { _sure = id; Say?.Invoke("Presiona Quitar otra vez para borrar sus archivos de esta PC."); return; } _sure = null; Fill(await Call("parts.remove", new { id })); Say?.Invoke("Eliminado."); }, Mist).Gap(20)); }
                else if (!busy) right.Children.Add(Do($"Descargar {Gb(p.Num("left") ?? 0)}", async () => { var need = p.Num("gpuGb") ?? 0; if (gb + .6 < need && _sure != id) { _sure = id; Say?.Invoke($"Esto necesita una tarjeta de {need:0} GB, y {(gb == 0 ? "no se encontró ninguna" : $"la tuya tiene {gb:0}")}. Es probable que no funcione. Presiona otra vez para descargarlo de todos modos."); return; } _sure = null; await Call("parts.get", new { id }); Fill(await Call("parts")); }));
            }
        }
        Fill(r); var turn = _turn; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; t.Tick += async (_, _) => { if (turn != _turn || !IsLoaded) { t.Stop(); return; } try { Fill(await Call("parts")); } catch (Exception e) when (e is IOException or InvalidOperationException or TimeoutException) { t.Stop(); } }; t.Start();
        Put(Head("Cómo usa esta PC"), Row("Usar la IA sin conexión", "Si la apagas, sus archivos se quedan donde están.", Switch("Usar la IA sin conexión", V("mind.local", "true") == "true", Keep("mind.local"))), Row("Tamaño que se usa", "Si hay más de uno instalado.", Pick("Tamaño que se usa", [("small", "Pequeño"), ("medium", "Mediano"), ("large", "Grande")], V("mind.size", "large"), Keep("mind.size"))), Row("Un archivo de modelo propio", "La ruta completa de un archivo .gguf. Vacío usa la opción de arriba.", Field("Un archivo de modelo propio", V("mind.path", ""), Keep("mind.path"), 340)));
        Put(Row("Uso de esta PC", "Eco devuelve rápido la tarjeta gráfica. Rendimiento mantiene el modelo cargado. Los juegos y las grabaciones siempre la recuperan.", Pick("Uso de esta PC", [("eco", "Eco"), ("balanced", "Equilibrado"), ("performance", "Rendimiento")], V("profile", "balanced"), Keep("profile"))), Row("Liberar la tarjeta gráfica después de", "Minutos sin uso. Vacío sigue la opción de arriba.", Field("Liberar la tarjeta gráfica después de", V("mind.release", ""), Keep("mind.release"), 60)), Row("Pausar la IA sin conexión durante un render", null, Switch("Pausar la IA sin conexión durante un render", On("yield.render"), Keep("yield.render"))));
    }
    string? _sure;

    Task About()
    {
        Put(Row("ITACHI", "Un asistente personal para Windows. Gratis y de código abierto, con licencia MIT. Edición en español latino.", Text(typeof(Window_).Assembly.GetName().Version!.ToString(3), 16, Mist)), Row("Tus datos", "Memoria, tareas, claves y registros. Se quedan en esta PC.", Do("Abrir la carpeta", () => { Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { Paths.Data }, UseShellExecute = false })?.Dispose(); return Task.CompletedTask; })), Row("Conectar cuentas", "Google, GitHub, tu teléfono.", Do("Abrir la guía", () => { Guide("INTEGRATIONS.md"); return Task.CompletedTask; })), Row("Seguridad", "Qué puedo hacer y qué sale de esta PC.", Do("Abrir la guía", () => { Guide("SECURITY.md"); return Task.CompletedTask; })), Row("Licencias", "El trabajo de otras personas sobre el que estoy hecho.", Do("Abrir la lista", () => { Guide("THIRD_PARTY_LICENSES.md"); return Task.CompletedTask; })));
        Put(Text("Este es un proyecto con nombre de fans. No está relacionado con los creadores de ningún anime, película o juego, ni aprobado por ellos.", 15, Mist).Gap(t: 24)); return Task.CompletedTask;
    }
}
