using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Itachi.Core;
using Itachi.Core.Store;

namespace Itachi.Service;

/// <summary>An online AI service the owner can bring a key for. All of them speak the same chat format.</summary>
public sealed record Provider(string Id, string Name, string Base, string KeyPage, string Cost)
{
    public static readonly Provider[] All =
    [
        new("gemini", "Google Gemini", "https://generativelanguage.googleapis.com/v1beta/openai", "https://aistudio.google.com/apikey", "Tiene un plan gratuito. En él, Google puede usar lo que escribas para mejorar sus productos."),
        new("openai", "OpenAI (ChatGPT)", "https://api.openai.com/v1", "https://platform.openai.com/api-keys", "Se paga por uso, en tu propia cuenta. Una suscripción a ChatGPT no lo incluye."),
        new("anthropic", "Anthropic (Claude)", "https://api.anthropic.com/v1", "https://platform.claude.com/settings/keys", "Se paga por uso, en tu propia cuenta. Una suscripción a Claude no lo incluye."),
        new("openrouter", "OpenRouter", "https://openrouter.ai/api/v1", "https://openrouter.ai/settings/keys", "Una clave para muchos modelos. Los que terminan en “:free” no cuestan; el resto se paga."),
        new("groq", "Groq", "https://api.groq.com/openai/v1", "https://console.groq.com/keys", "Muy rápido. Tiene un plan gratuito con límites."),
        new("custom", "Otra dirección", "", "", "Cualquier servicio que use el formato de OpenAI, como Ollama o LM Studio en esta PC."),
    ];
    public static Provider? Of(string? id) => All.FirstOrDefault(p => p.Id == id);
    /// <summary>The name its key is stored under.</summary>
    public string Secret => Id == "gemini" ? "gemini" : "ai." + Id;
}

/// <summary>The online AI the owner chose, used only with their key and only while they allow cloud thinking.</summary>
public sealed class CloudMind(Settings settings, Secrets secrets, Usage usage) : IMind
{
    readonly HttpClient _http = new(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) }) { Timeout = TimeSpan.FromMinutes(2) }; DateTime _rest; readonly HashSet<string> _without = [];
    public Provider Chosen => Provider.Of(settings.Get("cloud.provider", "gemini")) ?? Provider.All[0];
    public string Id => Chosen.Id;
    string Base(Provider p) => (p.Id == "custom" ? settings.Get("cloud.url", "") : p.Base).TrimEnd('/');
    /// <summary>A server on this very PC sends nothing anywhere.</summary>
    static bool Here(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.IsLoopback;
    /// <summary>Whether words may leave this PC for a service the owner hasn't trusted with private things.</summary>
    public static bool Away(Settings s) => s.Flag("mind.cloud") && !s.Flag("cloud.private") && !(s.Get("cloud.provider", "gemini") == "custom" && Here(s.Get("cloud.url", "")));
    /// <summary>May it see mail, chats and memory? Only if it runs on this PC, or the owner said so in settings.</summary>
    public bool Private => settings.Flag("cloud.private") || Chosen.Id == "custom" && Here(Base(Chosen));
    public string Model(Provider p) => settings.Get("cloud.model." + p.Id) is { Length: > 0 } m ? m : p.Id == "gemini" ? settings.Get("gemini.model", "gemini-flash-latest") : "";
    public bool Ready(Provider p) => Base(p).Length > 0 && (p.Id == "custom" || secrets.Has(p.Secret)) && Model(p).Length > 0;
    long Today => Provider.All.Sum(p => usage.Requests(p.Id));
    public bool Available => settings.Flag("mind.cloud") && Ready(Chosen) && DateTime.UtcNow > _rest && Today < settings.Number("cloud.day", settings.Number("gemini.day", 200));

    HttpRequestMessage Ask(Provider p, HttpMethod m, string path)
    {
        var root = Base(p); if (!Uri.TryCreate(root, UriKind.Absolute, out var u) || u.Scheme != "https" && !(u.Scheme == "http" && u.IsLoopback)) throw new ArgumentException("La dirección debe empezar con https://, o ser un servidor en esta PC.");
        var q = new HttpRequestMessage(m, root + path); var key = secrets.Get(p.Secret); if (key is not { Length: > 0 }) return q;
        q.Headers.Authorization = new("Bearer", key); if (p.Id == "anthropic" && m == HttpMethod.Get) { q.Headers.Authorization = null; q.Headers.Add("x-api-key", key); q.Headers.Add("anthropic-version", "2023-06-01"); }
        return q;
    }

    public Task<JsonElement> Chat(JsonArray messages, JsonArray? tools, bool deep, int maxTokens, JsonNode? schema, CancellationToken c) => Chat(Chosen, messages, tools, deep, maxTokens, schema, false, c);
    public Task<JsonElement> Must(JsonArray messages, JsonArray tools, bool deep, int maxTokens, CancellationToken c) => Chat(Chosen, messages, tools, deep, maxTokens, null, true, c);

    async Task<JsonElement> Chat(Provider p, JsonArray messages, JsonArray? tools, bool deep, int maxTokens, JsonNode? schema, bool must, CancellationToken c)
    {
        var model = Model(p); if (model.Length == 0) throw new InvalidOperationException($"No hay un modelo elegido para {p.Name}. Abre los ajustes, en AI.");
        // Services differ in which options they accept. What one refuses is left out from then on, for that model.
        for (int i = 0; ; i++)
        {
            bool Has(string o) { lock (_without) return !_without.Contains($"{p.Id}/{model}/{o}"); }
            var msgs = (JsonArray)messages.DeepClone(); var body = new JsonObject { ["model"] = model, ["messages"] = msgs, [Has("max_tokens") && p.Id != "openai" ? "max_tokens" : "max_completion_tokens"] = maxTokens + (deep ? 6000 : 1500) };
            if (p.Id != "anthropic" && Has("reasoning_effort")) body["reasoning_effort"] = deep ? "high" : "low"; if (tools is { Count: > 0 }) body["tools"] = tools.DeepClone(); if (must && Has("tool_choice")) body["tool_choice"] = "required";
            if (schema != null)
            {
                if (p.Id != "anthropic" && Has("response_format")) body["response_format"] = new JsonObject { ["type"] = "json_schema", ["json_schema"] = new JsonObject { ["name"] = "answer", ["schema"] = schema.DeepClone() } };
                else msgs[0]!["content"] = msgs[0]!["content"]!.GetValue<string>() + "\n\nAnswer only with one JSON object that fits this schema, and nothing else:\n" + schema.ToJsonString();
            }
            using var q = Ask(p, HttpMethod.Post, "/chat/completions"); q.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"); using var r = await _http.SendAsync(q, c);
            if (r.IsSuccessStatusCode)
            {
                var d = await r.Content.ReadFromJsonAsync<JsonElement>(c); if (!d.TryGetProperty("choices", out var ch) || ch.ValueKind != JsonValueKind.Array || ch.GetArrayLength() == 0) throw new HttpRequestException($"{p.Name} no envió ninguna respuesta."); var u = d.TryGetProperty("usage", out var x) ? x : default;
                usage.Add(p.Id, (long)(u.Num("prompt_tokens") ?? 0), (long)(u.Num("completion_tokens") ?? 0)); return d;
            }
            var why = await r.Content.ReadAsStringAsync(c); var refused = (int)r.StatusCode is 400 or 422 && i < 4 ? new[] { "reasoning_effort", "response_format", "tool_choice", "max_tokens" }.FirstOrDefault(o => body.ContainsKey(o) && (why.Contains(o) || o == "response_format" && why.Contains("schema"))) : null;
            if (refused != null) { lock (_without) _without.Add($"{p.Id}/{model}/{refused}"); continue; }
            if ((int)r.StatusCode is 429 or >= 500) _rest = DateTime.UtcNow.AddMinutes(2); throw new HttpRequestException(Explain(p, (int)r.StatusCode, why));
        }
    }

    /// <summary>What a refusal means in plain words. The service's own message is kept short, and a key never appears in it.</summary>
    static string Explain(Provider p, int code, string body)
    {
        var said = ""; try { var e = JsonDocument.Parse(body).RootElement; if (e.ValueKind == JsonValueKind.Array && e.GetArrayLength() > 0) e = e[0]; if (e.TryGetProperty("error", out var x)) said = (x.ValueKind == JsonValueKind.String ? x.GetString() : x.Str("message")) ?? ""; } catch (JsonException) { }
        said = Regex.Replace(Regex.Replace(said, @"\s+", " "), @"\b(sk|gsk|AIza)[\w\-*.]{4,}", "…").Trim(); if (said.Length > 160) said = said[..160] + "…";
        var key = code is 401 or 403 || code == 400 && said.Contains("API key", StringComparison.OrdinalIgnoreCase);
        return key ? $"{p.Name} rechazó la clave. Revisa que la hayas copiado completa." : code switch { 402 => $"{p.Name} dice que no queda saldo en tu cuenta.", 404 => $"{p.Name} no conoce ese modelo. Elige otro.", 429 => $"{p.Name} dice que por ahora llegaste a su límite. {said}".Trim(), >= 500 => $"{p.Name} tiene un problema propio en este momento ({code}).", >= 300 and < 400 => $"{p.Name} me envió a otra dirección, y no la sigo.", _ => $"{p.Name} respondió {code}. {said}".Trim() };
    }

    /// <summary>Proves that a key works by asking for the list of models, and suggests one to start with.</summary>
    public async Task<object> Models(string id, CancellationToken c)
    {
        var p = Provider.Of(id) ?? throw new ArgumentException("Servicio de IA desconocido."); if (p.Id != "custom" && !secrets.Has(p.Secret)) throw new ArgumentException("Primero agrega la clave."); using var t = CancellationTokenSource.CreateLinkedTokenSource(c); t.CancelAfter(20000);
        async Task<string> Read(string path) { using var q = Ask(p, HttpMethod.Get, path); using var r = await _http.SendAsync(q, t.Token); var s = await r.Content.ReadAsStringAsync(t.Token); return r.IsSuccessStatusCode ? s : throw new InvalidOperationException(Explain(p, (int)r.StatusCode, s)); }
        try
        {
            if (p.Id == "openrouter") await Read("/key"); // it shows its models to anyone, so the key is asked about first
            var (all, best) = Pick(p.Id, await Read(p.Id == "anthropic" ? "/models?limit=100" : "/models")); var now = Model(p); return new { models = all, suggested = now.Length > 0 && (all.Contains(now) || p.Id == "gemini") ? now : best };
        }
        catch (OperationCanceledException) when (!c.IsCancellationRequested) { throw new InvalidOperationException($"{p.Name} no respondió a tiempo."); }
        catch (HttpRequestException) { throw new InvalidOperationException(p.Id == "custom" ? "Nada responde en esa dirección. ¿Está encendido el servidor?" : $"No puedo conectarme con {p.Name}. Revisa la conexión a internet."); }
        catch (JsonException) { throw new InvalidOperationException($"{p.Name} respondió algo que no puedo leer."); }
    }

    /// <summary>The models that can hold a conversation, and a sensible first choice. The service's own order decides between equals.</summary>
    public static (List<string> All, string? Best) Pick(string provider, string json)
    {
        var d = JsonDocument.Parse(json).RootElement; if (d.ValueKind != JsonValueKind.Object || !d.TryGetProperty("data", out var list) || list.ValueKind != JsonValueKind.Array) throw new JsonException("sin lista");
        var of = list.EnumerateArray().Where(m => m.Str("id") is { Length: > 0 }).ToList(); if (provider is "openai" or "groq") of = [.. of.OrderByDescending(m => m.Num("created") ?? 0)];
        if (provider == "openrouter") of = [.. of.Where(m => m.TryGetProperty("supported_parameters", out var s) && s.ValueKind == JsonValueKind.Array && s.EnumerateArray().Any(x => x.ToString() == "tools"))]; // without tools it can't act
        var ids = of.Select(m => m.Str("id")!).Select(i => i.StartsWith("models/") ? i[7..] : i).Where(i => provider == "custom" || !Regex.IsMatch(i, "embed|whisper|tts|audio|image|imagen|veo|lyria|dall-e|moderation|realtime|transcri|-live|guard|sora|babbage|davinci|-search|computer-use|robotics|aqa", RegexOptions.IgnoreCase)).Distinct().ToList();
        string? First(string like) => ids.FirstOrDefault(i => Regex.IsMatch(i, like, RegexOptions.IgnoreCase));
        return (ids, provider switch { "gemini" => First("^gemini-flash-latest$") ?? First("flash"), "openai" => First(@"^gpt-[\d.]+-mini$") ?? First(@"^gpt-\d"), "anthropic" => First("sonnet") ?? First("claude"), "openrouter" => First(":free$"), "groq" => First("gpt-oss-120b") ?? First("llama.*70b"), _ => null } ?? ids.FirstOrDefault());
    }

    /// <summary>One real question to the chosen model, with a tool, because a model that can't use tools can't do anything here.</summary>
    public async Task<object> Try(string id, CancellationToken c)
    {
        var p = Provider.Of(id) ?? throw new ArgumentException("Servicio de IA desconocido."); if (!Ready(p)) throw new ArgumentException("Primero agrega la clave y elige un modelo."); var w = System.Diagnostics.Stopwatch.StartNew(); using var t = CancellationTokenSource.CreateLinkedTokenSource(c); t.CancelAfter(45000);
        var tools = new JsonArray(new JsonObject { ["type"] = "function", ["function"] = new JsonObject { ["name"] = "ready", ["description"] = "Reports that you can use tools.", ["parameters"] = new JsonObject { ["type"] = "object", ["properties"] = new JsonObject { ["word"] = new JsonObject { ["type"] = "string" } }, ["required"] = new JsonArray("word") } } });
        var talk = new JsonArray(new JsonObject { ["role"] = "system", ["content"] = "You are being tested." }, new JsonObject { ["role"] = "user", ["content"] = "Call the tool “ready” with the word “hello”." });
        try { var d = await Chat(p, talk, tools, false, 300, null, false, t.Token); var msg = d.GetProperty("choices")[0].GetProperty("message"); _rest = default; return new { ms = w.ElapsedMilliseconds, tools = msg.TryGetProperty("tool_calls", out var k) && k.ValueKind == JsonValueKind.Array && k.GetArrayLength() > 0, model = Model(p) }; }
        catch (OperationCanceledException) when (!c.IsCancellationRequested) { throw new InvalidOperationException($"{p.Name} no respondió a tiempo."); }
        catch (HttpRequestException e) { throw new InvalidOperationException(e.Message); }
    }
}
