using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Itachi.Voice;

/// <summary>
/// Latin American Spanish as sounds, for the offline voice. Spanish is written almost as it is spoken, so rules are enough:
/// c and z sound like s, ll like y, and the written accent, or the ending of the word, says where the stress falls.
/// </summary>
public static class Castellano
{
    // Little words that lean on the next one and carry no stress of their own.
    static readonly HashSet<string> Weak = ["el", "la", "los", "las", "lo", "un", "una", "de", "del", "al", "a", "en", "con", "por", "para", "que", "y", "e", "o", "u", "se", "me", "te", "le", "les", "nos", "su", "sus", "mi", "tu", "si", "sin", "ni"];
    static readonly Dictionary<string, string> Own = new() { ["y"] = "i", ["méxico"] = "mˈexiko", ["mexicano"] = "mexikˈano", ["mexicana"] = "mexikˈana", ["texas"] = "tˈexas", ["oaxaca"] = "waxˈaka", ["guion"] = "ɡiˈon", ["online"] = "onlˈain", ["wifi"] = "wˈifi", ["web"] = "wˈeb", ["jarvis"] = "ʤˈaɾβis", ["itachi"] = "itˈaʧi", ["render"] = "rˈendeɾ", ["clic"] = "klˈik", ["app"] = "ˈap", ["apps"] = "ˈaps", ["chrome"] = "kɾˈom" };
    static readonly Dictionary<char, string> Letters = new() { ['a'] = "a", ['b'] = "be", ['c'] = "se", ['d'] = "de", ['e'] = "e", ['f'] = "ˈefe", ['g'] = "xe", ['h'] = "ˈaʧe", ['i'] = "i", ['j'] = "xˈota", ['k'] = "ka", ['l'] = "ˈele", ['m'] = "ˈeme", ['n'] = "ˈene", ['ñ'] = "ˈeɲe", ['o'] = "o", ['p'] = "pe", ['q'] = "ku", ['r'] = "ˈere", ['s'] = "ˈese", ['t'] = "te", ['u'] = "u", ['v'] = "be", ['w'] = "dˈoβleβe", ['x'] = "ˈekis", ['y'] = "ʝe", ['z'] = "sˈeta" };

    static readonly HashSet<string> English = ["youtube", "chrome", "netflix", "google", "gemini", "claude", "openai", "iphone", "android", "apple", "samsung", "microsoft", "discord", "instagram", "facebook", "streaming", "gaming", "live", "podcast", "premiere", "edge", "excel", "drive", "resolve", "mouse", "software", "hardware", "gameplay", "trailer", "single", "remix", "score", "code"], Ours = ["reloj", "club", "internet", "robot", "chat", "bot", "blog", "clip", "test", "bit", "chip", "set", "kilo", "kilos", "kilómetro", "kiosco", "karate", "coñac", "zinc", "tic", "rock", "pop", "nick", "spot", "sandwich", "perro"];
    /// <summary>Whether a word is spelled in a way Spanish never uses, so it is read as English.</summary>
    public static bool Foreign(string w)
    {
        var s = w.ToLowerInvariant(); if (English.Contains(s)) return true; if (s.Length < 2 || Ours.Contains(s) || s.Any(c => "áéíóúüñ".Contains(c)) || Own.ContainsKey(s)) return false; if (w.All(char.IsUpper) && w.Length <= 5) return false;
        return Regex.IsMatch(s, @"[kw]|sh|th|ph|oo|ee|ck|gh|tt|pp|ss|ff|mm|dd|bb|gg|zz|^s[bcdfgklmnpqrtvw]|[aeiou]y[aeiou]?$(?<!^(?:hoy|soy|voy|doy|muy|ley|rey|hay|estoy|uy|buey|uruguay|paraguay))|[bcfghjkmpqtvw]$|'");
    }

    public static string Word(string w, HashSet<char>? known = null)
    {
        var s = w.Normalize().ToLowerInvariant().Replace("'", "").Replace("’", ""); if (Own.TryGetValue(s, out var own)) return Safe(own, known);
        // PC, GPU, PDF: letter by letter, unless it can be said as a word, as OVNI is.
        if (w.Length is > 1 and <= 5 && w.All(char.IsUpper) && (w.Length <= 3 && w is not ("SOL" or "MÁS" or "DOS" or "TÚ" or "SÍ" or "NO") || !s.Any(c => "aeiou".Contains(c)))) return Safe(Spell(s), known);
        if (!s.Any(c => "aeiouáéíóúüy".Contains(c))) return Safe(Spell(s), known);
        var p = new List<(string S, bool V, bool Mark)>(); char At(int i) => i >= 0 && i < s.Length ? s[i] : '\0'; static bool Soft(char c) => c is 'e' or 'i' or 'é' or 'í'; static bool Vowel(char c) => c != '\0' && "aeiouáéíóúü".Contains(c); static char Bare(char c) => c switch { 'á' => 'a', 'é' => 'e', 'í' => 'i', 'ó' => 'o', 'ú' or 'ü' => 'u', _ => c };
        // b, d and g are soft between vowels and hard at the start or after n.
        string Lenis(string hard, string soft) => p.Count == 0 || p[^1].S is "m" or "n" or "ŋ" || hard == "d" && p[^1].S == "l" ? hard : soft;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i], n = At(i + 1); void C(string x, int skip = 0) { p.Add((x, false, false)); i += skip; }
            switch (c)
            {
                case var d when d == n && d is not ('l' or 'r' or 'c') && !Vowel(d): break;
                case 'c' when n == 'h': C("ʧ", 1); break; case 'c': C(Soft(n) ? "s" : "k"); break; case 'l' when n == 'l': C("ʝ", 1); break; case 'l': C("l"); break;
                case 'r' when n == 'r': C("r", 1); break; case 'r': C(i == 0 || At(i - 1) is 'n' or 'l' or 's' ? "r" : "ɾ"); break;
                case 'q': C("k", n == 'u' ? 1 : 0); break; case 'g' when n == 'u' && Soft(At(i + 2)): C(Lenis("ɡ", "ɣ"), 1); break; case 'g' when n == 'ü': C(Lenis("ɡ", "ɣ") + "w", 1); break; case 'g': C(Soft(n) ? "x" : Lenis("ɡ", "ɣ")); break;
                case 'j': C("x"); break; case 'z': C("s"); break; case 'ñ': C("ɲ"); break; case 'b' or 'v': C(Lenis("b", "β")); break; case 'd': C(Lenis("d", "ð")); break;
                case 'h': break; case 's' when n == 'h': C("ʃ", 1); break; case 'x': C(i == 0 ? "s" : "ks"); break; case 'p' when n == 'h': C("f", 1); break; case 'w': C("w"); break;
                case 'n': C(n is 'g' or 'k' or 'q' or 'j' || n == 'c' && !Soft(At(i + 2)) && At(i + 2) != 'h' ? "ŋ" : n is 'v' or 'b' or 'p' ? "m" : "n"); break;
                case 'y': if (Vowel(n)) C("ʝ"); else p.Add(("i", true, false)); break;
                case var v when Vowel(v): p.Add((Bare(v).ToString(), true, v is 'á' or 'é' or 'í' or 'ó' or 'ú')); break;
                default: if (char.IsLetter(c)) C(c.ToString()); break;
            }
        }
        // Unmarked i and u beside another vowel are glides: "tiempo" has two syllables, "país" two and "bueno" two.
        for (int i = 0; i < p.Count; i++)
        {
            if (!p[i].V || p[i].Mark || p[i].S is not ("i" or "u")) continue; var before = i > 0 && p[i - 1].V && p[i - 1].S is not ("j" or "w"); var after = i + 1 < p.Count && p[i + 1].V;
            if (after && !(p[i].S == p[i + 1].S)) p[i] = (p[i].S == "i" ? "j" : "w", false, false); else if (before) p[i] = (p[i].S == "i" ? "j" : "w", false, false);
        }
        var v0 = Enumerable.Range(0, p.Count).Where(i => p[i].V).ToList(); if (v0.Count == 0) return Safe(string.Concat(p.Select(x => x.S)), known); var stress = v0.FindIndex(i => p[i].Mark) is var m and >= 0 ? v0[m] : v0.Count == 1 ? v0[0] : Regex.IsMatch(s, "[aeiouns]$") ? v0[^2] : v0[^1];
        var quiet = Weak.Contains(s); return Safe(string.Concat(p.Select((x, i) => (i == stress && !quiet ? "ˈ" : "") + x.S)), known);
    }
    static string Spell(string s) => string.Concat(s.Where(Letters.ContainsKey).Select((c, i) => Letters[c] is var l && l.Contains('ˈ') ? i < s.Length - 1 ? l.Replace('ˈ', 'ˌ') : l : Stressed(l, i == s.Length - 1)));
    static string Stressed(string l, bool last) { var at = l.IndexOfAny(['a', 'e', 'i', 'o', 'u']); return l.Insert(at, last ? "ˈ" : "ˌ"); }
    /// <summary>A sound the voice was never taught would vanish without a trace, so it is swapped for its nearest neighbour.</summary>
    static string Safe(string p, HashSet<char>? known)
    {
        if (known == null) return p; foreach (var (a, b) in new[] { ('ʝ', 'j'), ('β', 'b'), ('ð', 'd'), ('ɣ', 'ɡ'), ('ɲ', 'n'), ('x', 'h'), ('ɾ', 'r'), ('ŋ', 'n') }) if (!known.Contains(a)) p = p.Replace(a, b); return p;
    }

    // ------------------------------------------------------------ numbers and signs

    static readonly string[] Ones = "cero uno dos tres cuatro cinco seis siete ocho nueve diez once doce trece catorce quince dieciséis diecisiete dieciocho diecinueve veinte veintiuno veintidós veintitrés veinticuatro veinticinco veintiséis veintisiete veintiocho veintinueve".Split(' '), Tens = "_ _ _ treinta cuarenta cincuenta sesenta setenta ochenta noventa".Split(' '), Hundreds = "_ ciento doscientos trescientos cuatrocientos quinientos seiscientos setecientos ochocientos novecientos".Split(' ');
    public static string Say(long n)
    {
        if (n < 0) return "menos " + Say(-n); if (n < 30) return Ones[n]; if (n < 100) return Tens[n / 10] + (n % 10 > 0 ? " y " + Ones[n % 10] : ""); if (n == 100) return "cien"; if (n < 1000) return Hundreds[n / 100] + Rest(n % 100);
        if (n < 1_000_000) return (n / 1000 == 1 ? "mil" : Short(Say(n / 1000)) + " mil") + Rest(n % 1000); if (n < 1_000_000_000_000) return (n / 1_000_000 == 1 ? "un millón" : Short(Say(n / 1_000_000)) + " millones") + Rest(n % 1_000_000); return string.Join(" ", n.ToString(CultureInfo.InvariantCulture).Select(c => Ones[c - '0']));
        static string Rest(long r) => r > 0 ? " " + Say(r) : "";
    }
    /// <summary>"uno" loses its ending before what it counts: veintiún mil, treinta y un minutos.</summary>
    static string Short(string s) => s.EndsWith("veintiuno") ? s[..^3] + "ún" : s.EndsWith("uno") ? s[..^1] : s;

    static string Number(string s)
    {
        // 1,500.25 and 1.500,25 are the same number; groups of three after a sign are thousands.
        s = s.TrimEnd('.', ','); if (Regex.IsMatch(s, @"^\d{1,3}(,\d{3})+(\.\d+)?$")) s = s.Replace(",", ""); else if (Regex.IsMatch(s, @"^[1-9]\d{0,2}(\.\d{3})+(,\d+)?$")) s = s.Replace(".", "").Replace(',', '.'); else s = s.Replace(',', '.');
        var d = s.Split('.'); if (d.Length > 2 || !long.TryParse(d[0], out var n)) return string.Join(" punto ", d.Select(x => long.TryParse(x, out var y) ? Say(y) : x)); return d.Length == 1 ? Say(n) : Say(n) + " punto " + (d[1].Length <= 2 && d[1][0] != '0' ? Say(long.Parse(d[1])) : string.Join(" ", d[1].Select(c => Ones[c - '0'])));
    }
    static string Clock(int h, int m, string half)
    {
        var part = half.StartsWith('a') || half.StartsWith('A') ? h == 12 ? " de la noche" : h < 6 ? " de la madrugada" : " de la mañana" : half.Length == 0 ? "" : h == 12 ? " del mediodía" : h < 7 ? " de la tarde" : " de la noche";
        return (h == 1 ? "una" : Say(h)) + (m == 0 ? "" : m == 15 ? " y cuarto" : m == 30 ? " y media" : " y " + Say(m)) + part;
    }

    /// <summary>Everything that isn't a word, written as one.</summary>
    public static string Normal(string t)
    {
        const RegexOptions I = RegexOptions.IgnoreCase; t = t.Normalize().Replace("¿", "").Replace("¡", ""); t = Regex.Replace(t, @"https?://(?:www\.)?([^\s/]+)\S*", "$1"); t = Regex.Replace(t, @"[“”""«»*_`#()\[\]]", " "); t = Regex.Replace(t, @"\s[–—-]\s", ", ");
        t = Regex.Replace(t, @"(?<![\d:.,])(\d{1,2})(?::(\d\d))?\s*([ap])(?:\.\s?m\.|\s?m\b)", m => Clock(int.Parse(m.Groups[1].Value), m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0, m.Groups[3].Value), I); t = Regex.Replace(t, @"(?<![\d:.,])(\d{1,2}):(\d\d)(?![\d:])", m => Clock(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), ""));
        t = Regex.Replace(t, @"(₹|\$|€|£)\s*(\d[\d.,]*\d|\d)", m => m.Groups[2].Value + m.Groups[1].Value switch { "$" => " dólares", "€" => " euros", "£" => " libras", _ => " rupias" });
        foreach (var (a, b) in new[] { ("GB", "gigas"), ("MB", "megas"), ("TB", "teras"), ("ms", "milisegundos"), ("fps", "cuadros por segundo"), ("Hz", "hercios"), ("km", "kilómetros"), ("kg", "kilos"), ("cm", "centímetros"), ("m", "metros"), ("COP", "pesos colombianos"), ("MXN", "pesos mexicanos"), ("ARS", "pesos argentinos"), ("CLP", "pesos chilenos"), ("USD", "dólares") }) t = Regex.Replace(t, $@"(?<=\d)\s*{a}\b", " " + b);
        t = Regex.Replace(t, @"(?<=\d)\s*°\s*C\b", " grados"); t = Regex.Replace(t, @"(?<=\d)\s*°", " grados"); t = t.Replace("%", " por ciento").Replace("&", " y ").Replace("+", " más ").Replace("×", " por ").Replace("÷", " entre ").Replace("=", " igual a ").Replace("/", " "); t = Regex.Replace(t, @"(?<![\w.,])-(?=\d)", "menos ");
        t = Regex.Replace(t, @"\b([a-z0-9]+)\.(com|org|net|co|mx|ar|cl|pe|ai|dev|io)\b", "$1 punto $2", I);
        t = Regex.Replace(t, @"\d[\d.,]*\d(?!\w)|\d+", m =>
        {
            var s = Number(m.Value); var next = Regex.Match(t[(m.Index + m.Length)..], @"^\s+(\p{L}+)"); // "1 hora" is "una hora", "21 días" is "veintiún días"
            return " " + (s.EndsWith("uno") && next.Success && !Regex.IsMatch(next.Groups[1].Value, "^(de|en|y|a|por|punto|para|con|del|o|que|más|entre|igual|hoy|ayer|ahora|mañana|esta|este|es|son|está|están|se|ya|si|no|pero|porque|y|en)$", I) ? Regex.IsMatch(next.Groups[1].Value, "(?:as?|ción|ciones|dad|dades)$") && !Regex.IsMatch(next.Groups[1].Value, "^(días?|programas?|problemas?|temas?|gigas|megas|teras)$", I) ? s[..^1] + "a" : Short(s) : s) + " ";
        });
        t = Regex.Replace(t, @"(?<=\p{Ll})-(?=\p{L})", " "); return Regex.Replace(Regex.Replace(t, @"[ \t]+", " "), @"\s+([.,;:!?])", "$1").Trim();
    }
}
