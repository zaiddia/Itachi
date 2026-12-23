using Itachi.Core.Mind;
using Xunit;

namespace Itachi.Tests;

/// <summary>Lo que una persona de Latinoamérica le dice a su computadora, y la orden que debe resultar sin usar ningún modelo. "-" significa que le toca al modelo.</summary>
public class SpanishTests
{
    public static TheoryData<string, string, string> Said => new()
    {
        { "Itachi, para.", "stop", "" },
        { "¡Detente!", "stop", "" },
        { "cancela todo", "stop", "" },
        { "continúa", "continue", "" },
        { "deshaz eso", "undo", "" },
        { "sí, hazlo", "approve", "" },
        { "apruébalo", "approve", "" },
        { "no lo hagas", "decline", "" },
        { "eso es todo", "rest", "" },
        { "gracias", "hide", "" },
        { "cállate", "quiet.on", "" },
        { "modo no molestar por 2 horas", "quiet.on", "mode=do not disturb;for=2 hours" },
        { "activa el modo grabación", "quiet.on", "mode=recording" },
        { "estoy grabando", "quiet.on", "" },
        { "ya puedes hablar", "quiet.off", "" },
        { "desactiva el modo silencio", "quiet.off", "" },
        { "dame un descanso de 15 minutos", "break", "n=15" },
        { "diez minutos más", "break", "n=10" },
        { "modo ahorro de energía", "profile", "p=eco" },
        { "¿Qué hora es?", "time", "" },
        { "¿qué día es hoy?", "time", "" },
        { "¿Qué tengo que hacer hoy?", "agenda", "" },
        { "muéstrame mi agenda de hoy", "agenda", "" },
        { "¿cuál es mi plan para hoy?", "agenda", "" },
        { "mis tareas", "agenda", "" },
        { "¿qué debo hacer primero hoy?", "agenda", "" },
        { "¿cuál es el próximo video?", "next.video", "" },
        { "¿qué me está bloqueando?", "blocking", "" },
        { "¿hay algún problema?", "issues", "" },
        { "¿a quién tengo que responder?", "replies", "" },
        { "¿puedo aceptar otra colaboración para el viernes?", "capacity", "" },
        { "¿qué pasa si pospongo la edición hasta el lunes?", "delay", "task=la edición hasta el lunes" },
        { "¿cuánto trabajo me queda?", "remaining", "" },
        { "dame ideas para videos", "ideas", "" },
        { "nuevo video: iPhone 18 contra Galaxy, viernes", "video.new", "title=iPhone 18 contra Galaxy, viernes" },
        { "nuevo video patrocinado sobre teclados", "video.new", "title=teclados" },
        { "recuerda que grabo los domingos", "remember", "fact=grabo los domingos" },
        { "en realidad, mi editora se llama Sofía", "correct", "" },
        { "¿qué sabes de mi hermano?", "recall", "topic=mi hermano" },
        { "agrega una tarea: editar el video para el viernes", "task.add", "title=editar el video para el viernes" },
        { "nueva tarea llamar al banco", "task.add", "title=llamar al banco" },
        { "agrega comprar pan a mi lista", "task.add", "title=comprar pan" },
        { "tengo que enviar la factura mañana", "task.add", "title=enviar la factura mañana" },
        { "recuérdame comprar leche y huevos", "task.add", "title=comprar leche y huevos" },
        { "ya terminé el guion", "task.done", "task=el guion" },
        { "la miniatura ya está lista", "task.done", "task=la miniatura" },
        { "marca la edición como terminada", "task.done", "task=la edición" },
        { "estoy trabajando en el guion", "task.start", "" },
        { "mis patrocinios", "deals", "" },
        { "pagos pendientes", "payments", "" },
        { "¿quién me debe dinero?", "payments", "" },
        { "recuérdame en 20 minutos revisar el render", "remind", "" },
        { "recordame llamar a mamá mañana a las 5", "remind", "" },
        { "recuérdame que mañana a las 5 de la tarde tengo cita", "remind", "" },
        { "avísame en media hora", "remind", "" },
        { "pon un temporizador de 10 minutos", "remind", "timer=timer" },
        { "temporizador de media hora", "remind", "" },
        { "pon una alarma a las 7", "remind", "timer=alarm" },
        { "despiértame a las 6 de la mañana", "remind", "wake=wake" },
        { "mis recordatorios", "remind.list", "" },
        { "cancela el temporizador", "remind.list", "cancel=cancel" },
        { "cancela todos los recordatorios", "remind.list", "cancel=cancel" },
        { "¿cuánto le falta al temporizador?", "remind.list", "" },
        { "sube el volumen", "volume", "dir=increase" },
        { "súbele", "volume", "" },
        { "baja el volumen un poco", "volume", "dir=decrease" },
        { "baja el volumen 20", "volume", "by=20" },
        { "pon el volumen al 40", "volume", "set=40" },
        { "volumen al 50%", "volume", "set=50" },
        { "silencia el sonido", "volume", "dir=mute" },
        { "activa el sonido", "volume", "dir=unmute" },
        { "está muy fuerte", "volume", "dir=loud" },
        { "pausa", "media.pause", "" },
        { "pon pausa al video", "media.pause", "" },
        { "detén la música", "media.pause", "" },
        { "reproduce el video", "media.pause", "play=play" },
        { "siguiente canción", "media.skip", "next=next" },
        { "canción anterior", "media.skip", "prev=previous" },
        { "adelanta 30 segundos", "media.skip", "n=30" },
        { "retrocede 10 segundos", "media.skip", "n=10" },
        { "mi canal favorito es Dross", "youtube.favorite", "channel=Dross" },
        { "pon el último video de Luisito Comunica", "youtube", "channel=Luisito Comunica" },
        { "abre YouTube y pon el último video de MKBHD", "youtube", "channel=MKBHD" },
        { "pon el último video de mi canal favorito", "youtube", "channel=my favourite channel" },
        { "pon La Bicicleta en YouTube", "youtube", "q=La Bicicleta" },
        { "reproduce Rayando el sol", "youtube", "q=Rayando el sol" },
        { "¿qué ves en la pantalla?", "look", "" },
        { "lee la pantalla", "look", "" },
        { "abre una pestaña nueva", "keys", "act=new tab" },
        { "cierra esta pestaña", "keys", "" },
        { "regresa", "keys", "" },
        { "copia esto", "keys", "act=copy" },
        { "selecciona todo", "keys", "act=select all" },
        { "presiona enter", "keys", "combo=enter" },
        { "presiona control s", "keys", "combo=control s" },
        { "pantalla completa", "keys", "" },
        { "baja", "scroll", "" },
        { "baja un poco", "scroll", "" },
        { "sube la página", "scroll", "" },
        { "baja hasta el final", "scroll", "dir=bottom" },
        { "sigue bajando", "scroll", "" },
        { "baja hasta que veas comentarios", "scroll", "until=comentarios" },
        { "toma una captura de pantalla", "screenshot", "" },
        { "abre la configuración", "settings.open", "" },
        { "abre los ajustes", "settings.open", "" },
        { "cierra todo", "panels", "all=close" },
        { "cierra esta ventana", "panels", "" },
        { "cierra Chrome", "window", "op=close;app=Chrome" },
        { "cerrá el Spotify", "window", "app=Spotify" },
        { "minimiza todo", "window", "" },
        { "minimiza Chrome", "window", "app=Chrome" },
        { "maximiza esta ventana", "window", "app=this" },
        { "mueve Chrome a la izquierda", "window", "op=left;app=Chrome" },
        { "cambia a Photoshop", "window", "app=Photoshop" },
        { "muestra el escritorio", "window", "" },
        { "apaga la computadora", "power", "" },
        { "reinicia el computador", "power", "" },
        { "bloquea la pantalla", "power", "" },
        { "cancela el apagado", "power", "op=cancel" },
        { "prepara mi espacio de trabajo", "workspace", "" },
        { "abre mi último proyecto", "workspace", "" },
        { "configura el espacio de edición: DaVinci, Chrome", "workspace.set", "stage=editing" },
        { "quita los silencios", "silence", "" },
        { "haz los subtítulos", "subtitles", "" },
        { "busca mi última grabación", "find.recording", "" },
        { "abre mi última grabación", "file.open", "latest=latest" },
        { "abre la grabación de ayer", "file.open", "when=yesterday" },
        { "abre la carpeta de descargas", "file.open", "folder=downloads" },
        { "abre descargas", "file.open", "folder=downloads" },
        { "abre el archivo presupuesto 2026", "file.open", "name=presupuesto 2026" },
        { "busca el pdf de la matrícula", "file.find", "name=la matrícula" },
        { "¿dónde está el documento contrato?", "file.find", "name=contrato" },
        { "el segundo", "refer", "n=second" },
        { "abre el primero", "refer", "n=first" },
        { "no, quise decir el segundo", "refer", "n=second" },
        { "ábrelo", "refer", "n=it" },
        { "abre el número 2", "refer", "" },
        { "pon el video de paracaidismo", "pick", "q=paracaidismo" },
        { "¿dónde está el botón de exportar?", "show.where", "label=exportar" },
        { "haz clic en Aceptar", "click", "label=Aceptar" },
        { "presiona el botón de exportar", "click", "label=exportar" },
        { "teclea hola mundo", "type", "text=hola mundo" },
        { "¿Cómo está el clima en Bogotá?", "weather", "place=Bogotá" },
        { "¿va a llover mañana?", "weather", "" },
        { "clima en Ciudad de México", "weather", "place=Ciudad de México" },
        { "¿qué clima hace hoy?", "weather", "" },
        { "vivo en Medellín", "city", "place=Medellín" },
        { "revisa mi correo", "sync", "" },
        { "¿cómo estás?", "status", "" },
        { "ayuda", "help", "" },
        { "¿qué puedes hacer?", "help", "" },
        { "busca recetas de arepas", "search", "q=recetas de arepas" },
        { "busca en YouTube tutoriales de guitarra", "search", "where=youtube;q=tutoriales de guitarra" },
        { "explícame los agujeros negros de forma visual", "explain", "topic=agujeros negros" },
        { "muéstrame el Taj Mahal con imágenes", "explain", "topic=Taj Mahal" },
        { "¿Quién fue Gabriel García Márquez?", "knowledge", "topic=Gabriel García Márquez" },
        { "¿Qué es un agujero negro?", "knowledge", "topic=agujero negro" },
        { "háblame de Frida Kahlo", "knowledge", "topic=Frida Kahlo" },
        { "abre Chrome", "app.open", "app=Chrome" },
        { "¿Puedes abrir el bloc de notas, por favor?", "app.open", "app=bloc de notas" },
        { "ábreme Spotify", "app.open", "app=Spotify" },
        { "abrí la calculadora", "app.open", "app=calculadora" },
        { "entra a youtube.com", "url.open", "site=youtube.com" },
        { "abre bbc.com", "url.open", "site=bbc.com" },
        { "¿Cuánto es 15 por ciento de 200?", "sum", "value=30" },
        { "cuánto es 12 por 34", "sum", "value=408" },
        { "100 entre 8", "sum", "value=12.5" },
        { "activa el Sharingan", "sharingan", "on=1" },
        { "apaga el Sharingan", "sharingan", "on=0" },
        { "activa el modo de enfoque profundo", "sharingan", "on=1" },
        { "cuando diga hora de grabar, abre OBS y luego no molestar", "-", "" },
        { "escribe un guion sobre cómo apagar la pc", "-", "" },
        { "¿por qué mi video tuvo menos vistas?", "-", "" },
        { "elimina mis grabaciones viejas", "-", "" },
        { "el sonido de mi último video estaba mal", "-", "" },
        { "¿cómo subo el volumen del micrófono en OBS?", "-", "" },
        { "abre Chrome y escríbeme un poema", "-", "" },
        { "borra el archivo contrato", "-", "" },
        { "no", "-", "" },
        { "sí", "-", "" },
    };

    [Theory, MemberData(nameof(Said))]
    public void Una_frase_se_convierte_en_su_orden(string said, string want, string slots)
    {
        var i = Router.Read(said); Assert.Equal(want, i?.Name ?? "-"); if (slots.Length > 0) foreach (var s in slots.Split(';')) { var (k, v) = (s[..s.IndexOf('=')], s[(s.IndexOf('=') + 1)..]); Assert.Equal(v, i![k]); }
    }

    [Theory]
    [InlineData("abre Chrome, abre Notepad y baja el volumen", "abre Chrome+abre Notepad+baja el volumen")]
    [InlineData("pausa el video y luego dime qué hora es", "-")]
    [InlineData("abre Chrome y sube el volumen", "abre Chrome+sube el volumen")]
    [InlineData("recuérdame comprar leche y huevos", "-")]
    [InlineData("abre YouTube y pon el último video de MKBHD", "-")]
    [InlineData("busca sal y pimienta", "-")]
    public void Dos_pedidos_se_separan_solo_si_ambos_se_entienden(string said, string want) => Assert.Equal(want, Router.Several(said) is { } p ? string.Join("+", p) : "-");

    /// <summary>El reloj marca las 3 de la tarde del martes 22 de diciembre de 2026.</summary>
    [Theory]
    [InlineData("editar el video para el viernes", "12-25 21:00", "editar el video")]
    [InlineData("llamar a mamá mañana a las 5", "12-23 17:00", "llamar a mamá")]
    [InlineData("cita mañana a las 9 y media", "12-23 09:30", "cita")]
    [InlineData("entregar el informe el 15 de enero", "01-15 21:00", "entregar el informe")]
    [InlineData("pagar la renta pasado mañana", "12-24 21:00", "pagar la renta")]
    [InlineData("reunión hoy a las 17:30", "12-22 17:30", "reunión")]
    [InlineData("cena a las 8 de la noche", "12-22 20:00", "cena")]
    [InlineData("revisar el render en 20 minutos", "12-22 15:20", "revisar el render")]
    [InlineData("grabar en 3 días", "12-25 21:00", "grabar")]
    [InlineData("estudiar a las 4 menos cuarto", "12-22 15:45", "estudiar")]
    [InlineData("publicar el lunes a la 1 de la tarde", "12-28 13:00", "publicar")]
    [InlineData("vuelo el 3/1", "01-03 21:00", "vuelo")]
    [InlineData("entregar en una semana", "12-29 21:00", "entregar")]
    [InlineData("ir al mercado", "-", "ir al mercado")]
    [InlineData("desayuno mañana por la mañana", "12-23 21:00", "desayuno")]
    [InlineData("ver a las niñas", "-", "ver a las niñas")]
    [InlineData("almuerzo al mediodía mañana", "12-23 12:00", "almuerzo")]
    [InlineData("llamar a las 10", "12-22 22:00", "llamar")]
    public void Entiende_fechas_y_horas(string said, string at, string rest)
    {
        var d = new DateTime(2026, 12, 22, 15, 0, 0); var r = When.Parse(said, new DateTimeOffset(d, TimeZoneInfo.Local.GetUtcOffset(d))); Assert.Equal(at, r.At?.ToString("MM-dd HH:mm") ?? "-"); Assert.Equal(rest, r.Text);
    }

    [Theory]
    [InlineData("Pagar ahora")] [InlineData("Enviar")] [InlineData("Publicar")] [InlineData("Eliminar")] [InlineData("Borrar todo")] [InlineData("Comprar")] [InlineData("Transferir")] [InlineData("Instalar")] [InlineData("Confirmar compra")] [InlineData("Realizar pedido")] [InlineData("Desinstalar")] [InlineData("Suscribirse")]
    public void Un_boton_delicado_siempre_espera_un_si(string label) => Assert.True(Onscreen.Grave(label, "button"));

    [Theory]
    [InlineData("Reproducir")] [InlineData("Siguiente")] [InlineData("Inicio")] [InlineData("Ver más")] [InlineData("Configuración")]
    public void Un_boton_comun_no_molesta(string label) => Assert.False(Onscreen.Grave(label, "button"));

    [Theory]
    [InlineData("haz clic en Reproducir", true)] [InlineData("abre el segundo video", true)] [InlineData("ábreme ese chat", true)] [InlineData("no lo abras", false)] [InlineData("nunca presiones eso", false)] [InlineData("no, abre el segundo", true)] [InlineData("¿qué dice la página?", false)]
    public void Solo_presiona_si_se_lo_pidieron(string said, bool want) => Assert.Equal(want, Onscreen.Wanted(said));
}
