using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Itachi.Core;
using Itachi.Core.Wire;

// itachi-cli ask "qué tengo que hacer hoy"    preguntar lo que sea
// itachi-cli status | history | usage         inspect
// itachi-cli key gemini                       guardar una clave, sin mostrarla y cifrada para esta cuenta de Windows
// itachi-cli import <archivo>                traer conversaciones de ChatGPT, Claude o Gemini
// itachi-cli mcp                              atender a otros asistentes de esta PC (apagado hasta activar “mcp”)
// itachi-cli <método> nombre=valor …          cualquier otra solicitud que entienda el núcleo
Console.OutputEncoding = Encoding.UTF8;
if (args.Length == 0) { Console.WriteLine("itachi-cli ask \"…\" | status | history | approve id=… | settings | settings.set key=… value=… | key gemini|google.client|google.secret|github | import-key gemini GOOGLE_API_KEY | stop | resume | quit"); return 0; }
if (args[0] == "mcp") return await Mcp.Serve();
using var c = new PipeClient(); try { await c.Connect(4000); } catch (Exception e) when (e is TimeoutException or IOException) { Console.Error.WriteLine("ITACHI no está abierto."); return 2; }
try
{
    if (args[0] == "ask") { var r = await c.Call("ask", new { text = string.Join(' ', args.Skip(1)), via = "cli" }, 600_000); Console.WriteLine(r.Str("text")); Console.Error.WriteLine($"[{r.Str("intent")}, {r.Num("ms"):0} ms{(r.Bool("deep") == true ? ", a fondo" : "")}{(r.Str("approval") is { } a ? ", aprobación " + a : "")}]"); return 0; }
    if (args[0] == "key" && args.Length > 1) { Console.Error.Write("Pega el valor (no se mostrará): "); var s = new StringBuilder(); if (Console.IsInputRedirected) s.Append(Console.In.ReadLine()); else while (Console.ReadKey(true) is { Key: not ConsoleKey.Enter } x) { if (x.Key == ConsoleKey.Backspace) { if (s.Length > 0) s.Length--; } else s.Append(x.KeyChar); } await c.Call("secret.set", new { name = args[1], value = s.ToString() }); Console.WriteLine("\nGuardado y cifrado para tu cuenta de Windows."); return 0; }
    if (args[0] == "import-key" && args.Length > 2) { await c.Call("secret.import", new { name = args[1], variable = args[2] }); Console.WriteLine("Guardado y cifrado para tu cuenta de Windows."); return 0; }
    if (args[0] == "import" && args.Length > 1) { var r = await c.Call("chats.import", new { file = Path.GetFullPath(args[1]) }, 600_000); Console.WriteLine($"{r.Num("added")} agregadas, {r.Num("updated")} actualizadas, {r.Num("skipped")} sin cambios o vacías."); return 0; }
    var p = args.Skip(1).Select(a => a.Split('=', 2)).Where(a => a.Length == 2).ToDictionary(a => a[0], a => (object)(double.TryParse(a[1], System.Globalization.CultureInfo.InvariantCulture, out var n) && a[0] is "limit" or "hours" or "pause" ? n : a[1]));
    Console.WriteLine(JsonSerializer.Serialize(await c.Call(args[0], p, 1_800_000), new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); return 0;
}
catch (Exception e) when (e is InvalidOperationException or IOException or TimeoutException or KeyNotFoundException) { Console.Error.WriteLine(e.Message); return 1; }
