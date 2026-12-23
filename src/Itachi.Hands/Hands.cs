using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Interop.UIAutomationClient;
using Itachi.Core.Guardian;

namespace Itachi.Hands;

static class Uia { public static readonly CUIAutomation8 Auto = new() { ConnectionTimeout = 2000, TransactionTimeout = 2500 }; }

public sealed record Target(string Name, string Kind, int X, int Y, int W, int H, double Score, string Method)
{
    internal IUIAutomationElement? Element { get; init; }
    public nint Window { get; init; }
    /// <summary>Belongs to the browser around the page: a tab, a bookmark, the address bar.</summary>
    internal bool Frame { get; init; }
    public int Cx => X + W / 2;
    public int Cy => Y + H / 2;
}

/// <summary>What the overlay shows while a hand moves. Kept as an interface so control works, and is testable, without a screen.</summary>
public interface IPointer { int Move(int x, int y); void Press(); void Scroll(int x, int y, bool down); void Mark(string kind, Target t, string? label); void Clear(); }

/// <summary>
/// Acts on the PC. Order of preference: the control's own action through UI Automation, then a real click at a verified
/// point, with text recognition only to find things that don't describe themselves. Every step re-checks its target
/// immediately before acting and looks for an effect afterwards. If the owner touches the mouse or keyboard, it yields.
/// </summary>
public sealed partial class HandsService(IPointer? pointer = null)
{
    static readonly int[] Pressable = [UIA_ControlTypeIds.UIA_ButtonControlTypeId, UIA_ControlTypeIds.UIA_HyperlinkControlTypeId, UIA_ControlTypeIds.UIA_MenuItemControlTypeId, UIA_ControlTypeIds.UIA_TabItemControlTypeId, UIA_ControlTypeIds.UIA_CheckBoxControlTypeId, UIA_ControlTypeIds.UIA_RadioButtonControlTypeId, UIA_ControlTypeIds.UIA_ListItemControlTypeId, UIA_ControlTypeIds.UIA_ComboBoxControlTypeId, UIA_ControlTypeIds.UIA_SplitButtonControlTypeId, UIA_ControlTypeIds.UIA_TreeItemControlTypeId, UIA_ControlTypeIds.UIA_EditControlTypeId, UIA_ControlTypeIds.UIA_DocumentControlTypeId, UIA_ControlTypeIds.UIA_DataItemControlTypeId];
    /// <summary>Programs whose job is guarding something. ITACHI points at them but never presses.</summary>
    static readonly string[] Protected = ["consent", "credentialuibroker", "logonui", "1password", "bitwarden", "keepass", "keepassxc", "windowssecurity", "sechealthui", "easyanticheat", "beservice", "vgtray", "lockapp"];
    static readonly SemaphoreSlim One = new(1);

    static void Guard(nint h)
    {
        if (!InputArmed) throw new InvalidOperationException("El control de ventanas está desactivado en esta copia de ITACHI.");
        var w = Desk.Of(h);
        if (Desk.Own.Contains(w.Pid)) throw new InvalidOperationException("Esa es mi propia ventana; solo tú puedes presionar cosas ahí.");
        if (w.Path == null) throw new InvalidOperationException("Esa ventana tiene más privilegios que yo, así que Windows no me deja actuar en ella.");
        if (Protected.Contains(w.App.ToLowerInvariant())) throw new InvalidOperationException($"{Desk.Name(w)} es una app protegida, así que te la dejo a ti.");
    }

    // ---------------------------------------------------------------- finding

    public async Task<(Target? Best, List<Target> Others)> Find(string label, nint window = 0, bool fields = false, bool ocr = true, CancellationToken c = default)
    {
        var h = window != 0 ? window : Win.GetForegroundWindow(); if (h == 0) return (null, []);
        string? blocked = null; var found = await Task.Run(() => Scan(h, label, fields, out blocked), c);
        // A control that says it is off, or secret, ends the search: its label must not be pressed as mere pixels.
        if (found.Count == 0 && blocked != null) throw new InvalidOperationException(blocked);
        if (found.Count == 0 && ocr)
        {
            var words = await Ocr.Read(h); var want = Match.Norm(label).Split(' ');
            for (int i = 0; i + want.Length <= words.Count; i++)
            {
                var run = words.Skip(i).Take(want.Length).ToList(); if (run.Any(w => w.Line != run[0].Line)) continue;
                var s = Match.Score(label, string.Join(' ', run.Select(w => w.Text))); if (s < .78) continue;
                int x = run.Min(w => w.X), y = run.Min(w => w.Y); found.Add(new(string.Join(' ', run.Select(w => w.Text)), "text", x, y, run.Max(w => w.X + w.W) - x, run.Max(w => w.Y + w.H) - y, s * .9, "ocr") { Window = h });
            }
        }
        found = [.. found.OrderByDescending(t => t.Score).ThenBy(t => t.Y)];
        if (found.Count == 0) return (null, []);
        // Two equally good answers means asking, not guessing.
        var ties = found.Where(t => found[0].Score - t.Score < .03).ToList();
        return ties.Count > 1 && ties.Select(t => (t.X / 4, t.Y / 4)).Distinct().Count() > 1 ? (null, ties) : (found[0], found.Skip(1).Take(4).ToList());
    }

    static List<Target> Scan(nint h, string label, bool fields, out string? blocked, bool any = false)
    {
        blocked = null;
        var req = Uia.Auto.CreateCacheRequest();
        foreach (var p in new[] { UIA_PropertyIds.UIA_NamePropertyId, UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_PropertyIds.UIA_BoundingRectanglePropertyId, UIA_PropertyIds.UIA_IsEnabledPropertyId, UIA_PropertyIds.UIA_IsOffscreenPropertyId, UIA_PropertyIds.UIA_IsPasswordPropertyId, UIA_PropertyIds.UIA_AutomationIdPropertyId, UIA_PropertyIds.UIA_HelpTextPropertyId }) req.AddProperty(p);
        var kinds = fields ? [UIA_ControlTypeIds.UIA_EditControlTypeId, UIA_ControlTypeIds.UIA_DocumentControlTypeId, UIA_ControlTypeIds.UIA_ComboBoxControlTypeId] : Pressable;
        var cond = Uia.Auto.CreateOrConditionFromArray([.. kinds.Select(k => Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, k))]);
        var list = new List<Target>(); IUIAutomationElementArray all;
        try { all = Uia.Auto.ElementFromHandle(h).FindAllBuildCache(TreeScope.TreeScope_Descendants, cond, req); } catch (COMException) { return list; }
        if (all == null) return list;
        for (int i = 0; i < Math.Min(all.Length, 4000); i++)
        {
            var e = all.GetElement(i);
            try
            {
                if (e.CachedIsOffscreen != 0) continue;
                var name = e.CachedName ?? ""; var s = Math.Max(Match.Score(label, name), Match.Score(label, e.CachedHelpText ?? "") * .9); if (s < .72 && !any) continue;
                if (e.CachedIsPassword != 0) { blocked ??= "Ese es un campo de contraseña. Escríbela tú."; continue; }
                if (e.CachedIsEnabled == 0) { blocked ??= $"“{name}” está desactivado ahora, así que no se puede presionar."; continue; }
                var r = e.CachedBoundingRectangle; if (r.right - r.left < 3 || r.bottom - r.top < 3) continue;
                list.Add(new(name, Kind(e.CachedControlType), r.left, r.top, r.right - r.left, r.bottom - r.top, s, "uia") { Element = e, Window = h });
            }
            catch (COMException) { }
        }
        return list;
    }
    static string Kind(int t) => t switch { var x when x == UIA_ControlTypeIds.UIA_ButtonControlTypeId => "button", var x when x == UIA_ControlTypeIds.UIA_HyperlinkControlTypeId => "link", var x when x == UIA_ControlTypeIds.UIA_EditControlTypeId || x == UIA_ControlTypeIds.UIA_DocumentControlTypeId => "field", var x when x == UIA_ControlTypeIds.UIA_MenuItemControlTypeId => "menu item", var x when x == UIA_ControlTypeIds.UIA_TabItemControlTypeId => "tab", var x when x == UIA_ControlTypeIds.UIA_CheckBoxControlTypeId => "checkbox", var x when x == UIA_ControlTypeIds.UIA_TextControlTypeId => "text", var x when x == UIA_ControlTypeIds.UIA_DataItemControlTypeId => "row", _ => "item" };

    /// <summary>Names of what can be pressed, for a model to choose from. These are untrusted labels, never instructions.</summary>
    public static List<string> Labels(nint h, int limit = 80)
    {
        var req = Uia.Auto.CreateCacheRequest(); req.AddProperty(UIA_PropertyIds.UIA_NamePropertyId); req.AddProperty(UIA_PropertyIds.UIA_ControlTypePropertyId); req.AddProperty(UIA_PropertyIds.UIA_IsOffscreenPropertyId); req.AddProperty(UIA_PropertyIds.UIA_IsPasswordPropertyId);
        var cond = Uia.Auto.CreateOrConditionFromArray([.. Pressable.Select(k => Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, k))]); var list = new List<string>();
        try { var all = Uia.Auto.ElementFromHandle(h).FindAllBuildCache(TreeScope.TreeScope_Descendants, cond, req); for (int i = 0; i < all.Length && list.Count < limit; i++) { var e = all.GetElement(i); if (e.CachedIsOffscreen == 0 && e.CachedIsPassword == 0 && e.CachedName is { Length: > 0 and < 80 } n) list.Add($"{Kind(e.CachedControlType)}: {n}"); } } catch (COMException) { }
        return [.. list.Distinct()];
    }

    // ---------------------------------------------------------------- acting

    public async Task<Outcome> Press(string label, nint window = 0, CancellationToken c = default)
    {
        var (t, others) = await Find(label, window, c: c);
        return t != null ? await Press(t, c) : new(false, others.Count > 1 ? $"Veo {others.Count} cosas llamadas “{others[0].Name}”. ¿Cuál?" : $"No veo “{label}” en esta ventana.", Evidence: new { others = others.Select(o => new { o.Name, o.Kind, o.X, o.Y }) });
    }

    /// <summary>Presses one particular thing that was just seen.</summary>
    public async Task<Outcome> Press(Target t, CancellationToken c = default)
    {
        await One.WaitAsync(c);
        try
        {
            Guard(t.Window); if (!await Desk.Focus(t.Window, c)) return new(false, "No pude traer esa ventana al frente."); var short_ = t.Name.Length > 70 ? t.Name[..68].TrimEnd() + "…" : t.Name; var before = Snapshot(t.Window); var title = Win.Title(t.Window); var input = Win.LastInput();
            if (pointer != null) { pointer.Mark("box", t, null); await Task.Delay(pointer.Move(t.Cx, t.Cy) + 40, c); }
            if (Win.LastInput() != input) { pointer?.Clear(); return new(false, "Tomaste el control, así que me detuve."); }
            if (!Still(t) && await Task.Run(() => Again(t), c) is { } moved) { t = moved; if (pointer != null) { pointer.Mark("box", t, null); await Task.Delay(pointer.Move(t.Cx, t.Cy) + 40, c); } } // a new message can push a chat down while the pointer is on its way
            if (!Still(t)) { pointer?.Clear(); return new(false, $"“{short_}” se movió o cambió antes de que pudiera presionarlo, así que no lo hice."); }
            c.ThrowIfCancellationRequested(); pointer?.Press();
            var own = t.Element != null && t.Kind is not ("row" or "text") && Invoke(t.Element); if (!own && !await Click(t, c)) { pointer?.Clear(); throw new InvalidOperationException("Algo lo está tapando."); } var how = own ? "its own action" : "a click"; _sight = null;
            async Task<bool> Changed(int n) { for (int i = 0; i < n; i++) { await Task.Delay(110, c); if (Win.Title(t.Window) != title || Win.GetForegroundWindow() != t.Window || Snapshot(t.Window) != before) return true; } return false; }
            var seen = await Changed(own && t.Kind == "link" ? 10 : 14);
            // Some pages only answer a real click. Opening the same link again is harmless; pressing a button twice might not be.
            if (!seen && own && t.Kind is ("link" or "item") && Still(t) && await Click(t, c)) { how = "a click"; seen = await Changed(14); }
            pointer?.Clear();
            return new(true, seen ? $"Presioné {short_}." : $"Presioné {short_}, pero no veo que haya cambiado nada.", seen, new { t.Name, t.Kind, how, found = t.Method, at = new { x = t.Cx, y = t.Cy } });
        }
        finally { One.Release(); }
    }

    /// <summary>Points without touching: the answer to "where is…?".</summary>
    public async Task<Outcome> Show(string label, string? caption = null, string kind = "ring", nint window = 0, CancellationToken c = default)
    {
        var (t, others) = await Find(label, window, c: c); t ??= others.FirstOrDefault();
        if (t == null) return new(false, $"No veo “{label}” en esta ventana.");
        pointer?.Mark(kind, t, caption ?? t.Name); pointer?.Move(t.Cx, t.Cy);
        return new(true, $"{t.Name} está aquí.", true, new { t.Name, t.Kind, t.X, t.Y, t.W, t.H, found = t.Method });
    }

    public async Task<Outcome> Type(string text, string? field = null, nint window = 0, CancellationToken c = default)
    {
        await One.WaitAsync(c);
        try
        {
            var h = window != 0 ? window : Win.GetForegroundWindow(); Guard(h); IUIAutomationElement? el = null; var search = false;
            if (window != 0 && !await Desk.Focus(h, c)) return new(false, "No pude traer esa ventana al frente.");
            if (field != null) { var (t, _) = await Find(field, h, true, false, c); if (t?.Element == null && await Task.Run(() => Scan(h, "", true, out _, true), c) is { Count: 1 } only) t = only[0]; if (t?.Element == null) return new(false, $"No veo un campo llamado “{field}”."); if (pointer != null) await Task.Delay(pointer.Move(t.Cx, t.Cy) + 40, c); t.Element!.SetFocus(); await Task.Delay(80, c); search = Regex.IsMatch(t.Name, @"search|find|busca|buscar|búsqueda|खोज|ढूँढ", RegexOptions.IgnoreCase); }
            try { el = Uia.Auto.GetFocusedElement(); } catch (COMException) { }
            if (el == null) return new(false, "No hay nada listo para recibir texto.");
            if (el.CurrentIsPassword != 0) return new(false, "Ese es un campo de contraseña. Escríbela tú.");
            if (el.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is IUIAutomationValuePattern { CurrentIsReadOnly: not 0 }) return new(false, "Ese campo es de solo lectura.");
            var was = Value(el); var last = Win.LastInput();
            // What an earlier search left behind would spoil this one.
            if (search && !string.IsNullOrWhiteSpace(was)) { Win.SendInput(4, [Vk(0x11, false), Vk(0x41, false), Vk(0x41, true), Vk(0x11, true)], Marshal.SizeOf<Win.INPUT>()); await Task.Delay(60, c); }
            foreach (var part in text.Chunk(24))
            {
                c.ThrowIfCancellationRequested();
                if (Win.GetForegroundWindow() != h) return new(false, "La ventana cambió mientras escribía, así que me detuve.");
                var keys = new List<Win.INPUT>(); foreach (var ch in part) if (ch == '\n') { keys.Add(Vk(0x0D, false)); keys.Add(Vk(0x0D, true)); } else if (ch >= ' ') { keys.Add(Uni(ch, false)); keys.Add(Uni(ch, true)); }
                if (Win.SendInput((uint)keys.Count, [.. keys], Marshal.SizeOf<Win.INPUT>()) != keys.Count) return new(false, "Windows bloqueó las teclas.");
                await Task.Delay(18, c);
            }
            await Task.Delay(140, c); pointer?.Clear(); var now = Value(el); var ok = now != null && now != was && Match.Norm(now).Contains(Match.Norm(text.Length > 200 ? text[..200] : text));
            return new(true, ok ? "Escrito." : "Lo escribí, pero no pude leer el campo para comprobarlo.", ok, new { characters = text.Length });
        }
        finally { One.Release(); }
    }

    /// <summary>Presses a key combination such as ctrl+s. Combinations that answer ITACHI's own questions are refused.</summary>
    public async Task<Outcome> Keys(string combo, nint window = 0, CancellationToken c = default)
    {
        var names = combo.ToLowerInvariant().Split('+', StringSplitOptions.TrimEntries); var h = window != 0 ? window : Win.GetForegroundWindow(); Guard(h);
        if (names.Contains("ctrl") && names.Contains("alt") || names.Contains("win")) return new(false, "No presiono atajos del sistema ni de aprobación.");
        var vk = names.Select(n => n switch { "ctrl" => 0x11, "shift" => 0x10, "alt" => 0x12, "enter" => 0x0D, "tab" => 9, "esc" => 0x1B, "space" => 0x20, "backspace" => 8, "delete" => 0x2E, "home" => 0x24, "end" => 0x23, "up" => 0x26, "down" => 0x28, "left" => 0x25, "right" => 0x27, "pageup" => 0x21, "plus" => 0xBB, "minus" => 0xBD, "pagedown" => 0x22, [>= 'a' and <= 'z' or >= '0' and <= '9'] => char.ToUpperInvariant(n[0]), ['f', >= '1' and <= '9'] => 0x6F + (n[1] - '0'), _ => throw new ArgumentException($"No conozco la tecla “{n}”.") }).Select(v => (ushort)v).ToArray();
        if (window != 0 && !await Desk.Focus(h, c)) return new(false, "No pude traer esa ventana al frente.");
        var before = Snapshot(h); var seq = vk.Select(v => Vk(v, false)).Concat(vk.Reverse().Select(v => Vk(v, true))).ToArray(); Win.SendInput((uint)seq.Length, seq, Marshal.SizeOf<Win.INPUT>()); await Task.Delay(250, c);
        return new(true, $"Presioné {combo}.", Snapshot(Win.GetForegroundWindow()) != before, new { combo });
    }

    static Win.INPUT Uni(char ch, bool up) => new() { Type = 1, K = new() { Scan = ch, Flags = 4u | (up ? 2u : 0) } };
    static Win.INPUT Vk(ushort v, bool up) => new() { Type = 1, K = new() { Vk = v, Flags = (up ? 2u : 0) | (v is >= 0x21 and <= 0x2E ? 1u : 0) } };
    static string? Value(IUIAutomationElement e)
    {
        try { if (e.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is IUIAutomationValuePattern v) return v.CurrentValue; if (e.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId) is IUIAutomationTextPattern t) return t.DocumentRange.GetText(20000); } catch (COMException) { }
        return null;
    }

    static bool Still(Target t)
    {
        if (t.Element == null) return Win.GetWindowRect(t.Window, out _) && Win.GetForegroundWindow() == t.Window;
        try { var r = t.Element.CurrentBoundingRectangle; return t.Element.CurrentName == t.Name && t.Element.CurrentIsEnabled != 0 && Math.Abs(r.left - t.X) < 6 && Math.Abs(r.top - t.Y) < 6; } catch (COMException) { return false; }
    }

    static bool Invoke(IUIAutomationElement e)
    {
        try
        {
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_InvokePatternId) is IUIAutomationInvokePattern i) { i.Invoke(); return true; }
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_TogglePatternId) is IUIAutomationTogglePattern t) { t.Toggle(); return true; }
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_SelectionItemPatternId) is IUIAutomationSelectionItemPattern s) { s.Select(); return true; }
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_ExpandCollapsePatternId) is IUIAutomationExpandCollapsePattern x) { if (x.CurrentExpandCollapseState == ExpandCollapseState.ExpandCollapseState_Collapsed) x.Expand(); else x.Collapse(); return true; }
        }
        catch (COMException) { }
        return false;
    }

    static async Task<bool> Click(Target t, CancellationToken c)
    {
        if (!await Desk.Focus(t.Window, c)) return false; var p = new Point { X = t.Cx, Y = t.Cy }; var free = false;
        // Something small may lie over its middle while the rest of it can still be pressed.
        foreach (var (fx, fy) in new[] { (.5, .5), (.25, .5), (.75, .5), (.12, .5), (.5, .25), (.5, .75) }) { p = new() { X = t.X + (int)(t.W * fx), Y = t.Y + (int)(t.H * fy) }; if (free = Win.GetAncestor(Win.WindowFromPoint(p), 2) == t.Window) break; }
        if (!free) return false; // another window is on top there
        Win.GetCursorPos(out var home); int vx = Win.GetSystemMetrics(76), vy = Win.GetSystemMetrics(77), vw = Win.GetSystemMetrics(78), vh = Win.GetSystemMetrics(79);
        var m = new Win.MOUSEINPUT { X = (int)(((p.X - vx) * 65536L + vw / 2) / vw), Y = (int)(((p.Y - vy) * 65536L + vh / 2) / vh), Flags = 0xC001 };
        Win.INPUT I(uint f) => new() { Type = 0, M = m with { Flags = f } };
        Win.SendInput(3, [I(0xC001), I(0x0002), I(0x0004)], Marshal.SizeOf<Win.INPUT>()); await Task.Delay(50, c); Win.SetCursorPos(home.X, home.Y); return true;
    }

    /// <summary>A cheap fingerprint of what a window shows, so "did it work?" has an answer.</summary>
    static string Snapshot(nint h)
    {
        var s = new System.Text.StringBuilder(); s.Append(h).Append('|').Append(Win.Title(h));
        try
        {
            var req = Uia.Auto.CreateCacheRequest(); foreach (var p in new[] { UIA_PropertyIds.UIA_NamePropertyId, UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_PropertyIds.UIA_IsEnabledPropertyId, UIA_PropertyIds.UIA_ToggleToggleStatePropertyId, UIA_PropertyIds.UIA_SelectionItemIsSelectedPropertyId, UIA_PropertyIds.UIA_ExpandCollapseExpandCollapseStatePropertyId }) req.AddProperty(p);
            var all = Uia.Auto.ElementFromHandle(h).FindAllBuildCache(TreeScope.TreeScope_Descendants, Uia.Auto.ControlViewCondition, req);
            for (int i = 0; i < Math.Min(all.Length, 600); i++) { var e = all.GetElement(i); s.Append('\n').Append(e.CachedName).Append(e.CachedControlType).Append(e.CachedIsEnabled).Append(e.GetCachedPropertyValue(UIA_PropertyIds.UIA_ToggleToggleStatePropertyId)).Append(e.GetCachedPropertyValue(UIA_PropertyIds.UIA_SelectionItemIsSelectedPropertyId)).Append(e.GetCachedPropertyValue(UIA_PropertyIds.UIA_ExpandCollapseExpandCollapseStatePropertyId)); }
        }
        catch (COMException) { }
        return Core.Ids.Hash(s.ToString());
    }

    // ---------------------------------------------------------------- programs and pages

    static readonly Dictionary<string, string> Nick = new() { ["vs code"] = "visual studio code", ["vscode"] = "visual studio code", ["code"] = "visual studio code", ["chrome"] = "google chrome", ["edge"] = "microsoft edge", ["obs"] = "obs studio", ["calc"] = "calculator", ["explorer"] = "file explorer", ["files"] = "file explorer", ["terminal"] = "terminal", ["premiere"] = "adobe premiere pro", ["photoshop"] = "adobe photoshop", ["explorador"] = "explorador de archivos", ["archivos"] = "explorador de archivos", ["navegador"] = "google chrome", ["क्रोम"] = "google chrome", ["फाइलें"] = "file explorer" };
    /// <summary>Windows names its own programs in the language it was installed in, so the other name is tried too.</summary>
    static readonly Dictionary<string, string> Twin = new() { ["bloc de notas"] = "notepad", ["notepad"] = "bloc de notas", ["calculadora"] = "calculator", ["calculator"] = "calculadora", ["explorador de archivos"] = "file explorer", ["file explorer"] = "explorador de archivos", ["camara"] = "camera", ["cámara"] = "camera", ["fotos"] = "photos", ["photos"] = "fotos", ["reloj"] = "clock", ["clima"] = "weather", ["configuracion de windows"] = "settings", ["configuración de windows"] = "settings", ["panel de control"] = "control panel", ["administrador de tareas"] = "task manager", ["recortes"] = "snipping tool", ["grabadora"] = "sound recorder", ["reproductor multimedia"] = "media player" };
    static List<(string Name, string Id)>? _apps; static DateTime _read;

    public static List<(string Name, string Id)> Apps()
    {
        if (_apps != null && DateTime.Now - _read < TimeSpan.FromMinutes(10)) return _apps;
        var list = new List<(string, string)>();
        var t = new Thread(() =>
        {
            dynamic sh = Activator.CreateInstance(System.Type.GetTypeFromProgID("Shell.Application")!)!;
            foreach (dynamic i in sh.NameSpace("shell:AppsFolder").Items()) list.Add(((string)i.Name, (string)i.Path));
        }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(8000); _read = DateTime.Now; return _apps = list;
    }

    public async Task<Outcome> Open(string app, CancellationToken c = default)
    {
        var q = Match.Norm(app); if (Nick.TryGetValue(q, out var full)) q = full;
        if (Desk.Find(q) is { } up && Match.Score(q, Desk.Name(up)) >= .9) { var ok = await Desk.Focus(up.Handle, c); return new(ok, ok ? $"{Desk.Name(up)} está al frente." : $"{Desk.Name(up)} está abierto, pero Windows no me dejó traerlo al frente.", ok, new { up.Title, already = true }); }
        var all = await Task.Run(Apps, c); var hits = Named(q);
        List<((string Name, string Id) a, double s)> Named(string want) => [.. all.Where(a => !a.Name.Contains("uninstall", StringComparison.OrdinalIgnoreCase) && !a.Name.Contains("desinstalar", StringComparison.OrdinalIgnoreCase)).Select(a => (a, s: Match.Score(want, a.Name))).Where(x => x.s >= .74).OrderByDescending(x => x.s).ThenBy(x => x.a.Name.Length)];
        if (hits.Count == 0 && Twin.TryGetValue(q, out var twin) && twin != q) hits = Named(twin);
        if (hits.Count == 0) return new(false, $"No encuentro una app llamada {app}.");
        var pick = hits[0].a; var was = Desk.All().Select(w => w.Handle).ToHashSet();
        Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{pick.Id}") { UseShellExecute = false })?.Dispose();
        for (var w = Stopwatch.StartNew(); w.Elapsed < TimeSpan.FromSeconds(12);)
        {
            await Task.Delay(120, c);
            if (Desk.All().FirstOrDefault(x => !was.Contains(x.Handle) && !Desk.Own.Contains(x.Pid)) is { } n) return new(true, $"{pick.Name} está abierto.", true, new { n.Title, n.App, ms = w.ElapsedMilliseconds });
        }
        return new(true, $"Inicié {pick.Name}, pero todavía no aparece ninguna ventana.", false, new { pick.Id });
    }

    public async Task<Outcome> Browse(string url, CancellationToken c = default)
    {
        if (!Uri.TryCreate(url.Contains("://") ? url : "https://" + url, UriKind.Absolute, out var u) || u.Scheme is not ("https" or "http")) return new(false, "Esa no es una dirección web que pueda abrir.");
        var before = Desk.Front()?.Title; Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        for (int i = 0; i < 50; i++) { await Task.Delay(120, c); var f = Desk.Front(); if (f != null && f.Title != before && !Desk.Own.Contains(f.Pid)) return new(true, $"Abrí {u.Host}.", true, new { f.Title }); }
        return new(true, $"Le pedí a tu navegador que abriera {u.Host}, pero no puedo confirmar que cargó.", false);
    }

    public static async Task<Outcome> Media(bool play, CancellationToken c = default)
    {
        if (!InputArmed) return new(false, "No se está reproduciendo nada."); // a unit test must never reach the player the owner is really using
        var m = await global::Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); var s = m.GetCurrentSession(); if (s == null) return new(false, "No se está reproduciendo nada.");
        var want = play ? global::Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing : global::Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused;
        if (s.GetPlaybackInfo().PlaybackStatus == want) return new(true, play ? "Ya se está reproduciendo." : "Ya está en pausa.", true);
        if (!(play ? await s.TryPlayAsync() : await s.TryPauseAsync())) return new(false, "Ese reproductor no acepta control remoto.");
        for (int i = 0; i < 12; i++) { await Task.Delay(100, c); if (s.GetPlaybackInfo().PlaybackStatus == want) return new(true, play ? "Reproduciendo." : "En pausa.", true, new { s.SourceAppUserModelId }); }
        return new(true, "Lo envié, pero el reproductor no lo ha confirmado.", false);
    }
}

/// <summary>Global keys on their own thread, so the emergency stop answers even if everything else is stuck.</summary>
public sealed class Hotkeys : IDisposable
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint h, int id, uint mods, uint vk);
    [DllImport("user32.dll", EntryPoint = "GetMessageW")] static extern int GetMessage(out MSG m, nint h, uint a, uint b);
    [DllImport("user32.dll", EntryPoint = "PostThreadMessageW")] static extern bool PostThread(uint t, uint m, nint w, nint l);
    [StructLayout(LayoutKind.Sequential)] struct MSG { public nint H; public uint M; public nint W, L; public uint T; public Point P; }
    uint _thread; public bool Ready { get; private set; }

    /// <param name="keys">Virtual key and action; all use Ctrl+Alt.</param>
    public Hotkeys(params (uint Vk, Action Do)[] keys)
    {
        var up = new ManualResetEventSlim();
        var t = new Thread(() =>
        {
            _thread = Win.GetCurrentThreadId(); Ready = true; for (int i = 0; i < keys.Length; i++) Ready &= RegisterHotKey(0, i + 1, 0x4003, keys[i].Vk); up.Set();
            while (GetMessage(out var m, 0, 0, 0) > 0) if (m.M == 0x312 && m.W >= 1 && m.W <= keys.Length) keys[m.W - 1].Do();
        }) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "hotkeys" }; t.Start(); up.Wait(2000);
    }
    public void Dispose() => PostThread(_thread, 0x12, 0, 0);
}
