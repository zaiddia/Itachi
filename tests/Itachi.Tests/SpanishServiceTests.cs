using Itachi.Core;
using Itachi.Core.Guardian;
using Itachi.Core.Mind;
using Itachi.Core.Planning;
using Itachi.Service;

namespace Itachi.Tests;

/// <summary>Conversaciones completas en español: qué se hace de verdad y qué se responde. Nada de esto abre apps ni presiona teclas.</summary>
public class SpanishServiceTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "itachi-es-" + Guid.NewGuid().ToString("n")); readonly FakeClock _clock; readonly Scripted _mind = new("local"); Kernel k;
    public SpanishServiceTests() { var d = new DateTime(2026, 12, 18, 15, 10, 0); _clock = new(new(d, TimeZoneInfo.Local.GetUtcOffset(d))); k = Make(); }
    Kernel Make() => new(_dir, _clock, _ => [_mind]);
    Task<Reply> Ask(string t) => k.Assistant.Ask(t, "cli", false);
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Fact] public async Task Un_recordatorio_se_pone_se_lista_y_se_cancela()
    {
        Assert.Equal("Te lo recuerdo a las 5 PM de mañana: Llamar a mamá.", (await Ask("recuérdame llamar a mamá mañana a las 5")).Text);
        var r = Assert.Single(k.Reminders.Waiting()); Assert.Equal((19, 17), (r.At.LocalDateTime.Day, r.At.LocalDateTime.Hour)); Assert.Contains("Llamar a mamá", (await Ask("mis recordatorios")).Text);
        Assert.StartsWith("Cancelado", (await Ask("cancela el recordatorio")).Text); Assert.Empty(k.Reminders.Waiting()); Assert.Equal(0, _mind.Calls);
    }

    [Fact] public async Task Un_temporizador_avisa_en_espanol()
    {
        Assert.Equal("Temporizador puesto, en 10 minutos.", (await Ask("pon un temporizador de 10 minutos")).Text); Assert.Single(k.Reminders.Waiting());
        Assert.StartsWith("Te despierto a las 7 AM de mañana", (await Ask("despiértame a las 7")).Text);
    }

    [Fact] public async Task Una_tarea_se_agrega_se_termina_y_se_deshace()
    {
        Assert.Equal("Agregado: Editar el video, para el viernes.", (await Ask("agrega una tarea: editar el video para el viernes")).Text); var t = Assert.Single(k.Work.All());
        Assert.StartsWith("Hecho", (await Ask("ya terminé editar el video")).Text); Assert.Equal(Status.Done, k.Work.Get(t.Id)!.Status); Assert.StartsWith("Deshecho", (await Ask("deshaz eso")).Text); Assert.Equal(Status.Todo, k.Work.Get(t.Id)!.Status);
    }

    [Fact] public async Task Lo_que_cuentas_se_recuerda_y_se_corrige()
    {
        await Ask("recuerda que mi editora es Sofía"); k.Dispose(); k = Make(); Assert.Contains("Sofía", (await Ask("¿qué sabes de mí?")).Text);
        Assert.Equal("Corregido. Era Sofía; ahora es Laura.", (await Ask("en realidad, mi editora es Laura")).Text); var r = await Ask("¿qué sabes de mí?"); Assert.Contains("Laura", r.Text); Assert.DoesNotContain("Sofía", r.Text); Assert.Equal(0, _mind.Calls);
    }

    [Fact] public async Task Una_rutina_se_ensena_y_se_ejecuta()
    {
        Assert.StartsWith("Guardado", (await Ask("cuando diga hora de grabar, recuérdame revisar la luz y luego no molestar")).Text); Assert.Equal(2, k.Workflows.Find("hora de grabar")!.Steps.Length);
        Assert.Contains("está lista: 2 pasos", (await Ask("hora de grabar")).Text); Assert.Single(k.Work.All()); Assert.Equal("DoNotDisturb", k.Settings.Get("quiet.mode")); Assert.Contains("hora de grabar", (await Ask("mis rutinas")).Text); Assert.Equal("Olvidado.", (await Ask("olvida la rutina hora de grabar")).Text);
    }

    [Theory]
    [InlineData("¿qué hora es?", "Son las 3:10 PM, viernes 18 de diciembre.")] [InlineData("¿cuánto es 15 por ciento de 200?", "30.")] [InlineData("cállate por 2 horas", "En silencio hasta las 5:10 PM.")] [InlineData("dame un descanso de 20 minutos", "Disfrútalo. No te molesto hasta las 3:30 PM.")]
    [InlineData("deshaz", "No hay nada que deshacer.")] [InlineData("abre el segundo", "¿Cuál? No tengo ninguna lista abierta en este momento.")] [InlineData("mi ciudad es Medellín", "Entendido, Medellín.")] [InlineData("mi canal favorito es Platzi", "Entendido. Platzi es tu canal favorito.")]
    [InlineData("configura el espacio de publicación: OBS, Chrome y Spotify", "Guardado. Tu espacio de publicación es OBS, Chrome y Spotify.")]
    public async Task Responde_en_espanol_sin_usar_un_modelo(string said, string want) { Assert.Equal(want, (await Ask(said)).Text); Assert.Equal(0, _mind.Calls); }

    [Fact] public async Task Un_si_aprueba_y_un_no_rechaza()
    {
        Task<Reply> Send() => k.Assistant.Act("mail.send", new { to = "a@b.c" }, "Enviar la respuesta", "t", _ => Task.FromResult(new Outcome(true, "enviado", true)), "es", Origin.Model);
        Assert.Equal("¿Enviar la respuesta? Necesito tu aprobación.", (await Send()).Text); Assert.Equal("Entendido. No lo haré.", (await Ask("no, gracias")).Text); Assert.Empty(k.Guardian.Pending()); await Send(); Assert.Equal("enviado", (await Ask("sí")).Text);
    }

    [Fact] public async Task Una_promesa_sin_accion_no_se_da_por_hecha() { _mind.Say("Listo, ya lo configuré y abrí la luz.").Say("He encendido la luz."); Assert.StartsWith("No lo he hecho", (await Ask("prepara las luces de mi cuarto para una fiesta")).Text); }

    [Fact] public async Task El_modelo_recibe_la_instruccion_de_responder_en_espanol() { _mind.Say("Claro."); await Ask("escríbeme algo sobre las estrellas del sur"); Assert.Contains("Latin American Spanish", _mind.Saw[^1]); }
}
