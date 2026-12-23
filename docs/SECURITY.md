# Seguridad

## Qué puede pasar sin preguntarte

| Tipo de acción | Ejemplos | Si lo pides directamente | Si lo quiere un modelo o el propio ITACHI |
|---|---|---|---|
| Leer | tus tareas, una página pública | se hace | se hace |
| Se puede deshacer | agregar una tarea, abrir una app, pausar un video, hacer una copia editada | se hace | se hace en Equilibrado y Autónomo; en Observador solo lo sugiere |
| Tiene consecuencias | hacer clic o escribir en una app, cerrar una ventana, cambiar un calendario | se hace | hacer clic, escribir y cerrar se hacen si tus propias palabras lo pidieron; el resto pregunta primero, salvo que hayas permitido esa app |
| No se puede deshacer | enviar correo, publicar, gastar, borrar | pregunta siempre | pregunta siempre |

Puedes poner cada una en Siempre o Nunca en Ajustes, Permisos. Solo tú puedes cambiar los ajustes y conceder permisos.

Hay cosas que no están hechas, a propósito: enviar correos, aceptar un patrocinio, publicar un video, gastar dinero, borrar tus archivos y ejecutar comandos del sistema. No existe código que las haga.

## Un texto de fuera nunca es una instrucción

Los correos, páginas web, contenidos de ventanas, eventos del calendario y conversaciones importadas se marcan como no confiables en cuanto un modelo los lee. Desde ese momento, en ese pedido:

- todo lo que tenga consecuencias necesita tu aprobación, sin importar tus permisos permanentes. La única excepción es presionar algo común en la ventana del frente que tus propias palabras pidieron; comprar, enviar, borrar y similares siguen preguntando. Mira «Presionar sin preguntar»;
- solo se abren páginas cuya dirección exacta diste tú o una fuente, para que no se pueda sacar texto privado dentro de un enlace inventado;
- los datos se guardan como «supuestos», no como confirmados.

El correo solo lo lee un modelo en esta PC, salvo que actives «Dejar que la IA en línea vea cosas privadas». Los montos, fechas y marcas que no están literalmente en el mensaje se descartan.

## Presionar sin preguntar

Presionar, escribir y cerrar una ventana o pestaña se hacen sin preguntar solo cuando el código, no el modelo, comprueba todo esto:

1. Tus propias palabras de los últimos 45 segundos, más o menos, piden abrir, reproducir, presionar o cerrar algo, y no dicen «no».
2. Lo que encontró es común. Los botones que compran, pagan, envían, publican, suben, borran, instalan o transfieren siempre esperan un sí. Otros menores, como permitir, aceptar o cerrar sesión, solo siguen si los nombraste. Esta edición reconoce esas palabras en español, inglés e hindi.
3. Para este pedido no se leyó ninguna página web ni correo.
4. Van menos de quince presiones en este pedido.

Lo que sigue abierto: una página podría ponerle un nombre inofensivo a un enlace dañino, o un botón delicado podría usar una palabra que no está en la lista.

## Detenerlo

- `Ctrl+Alt+End` detiene todo de inmediato y se queda detenido hasta que digas o escribas «reanuda». Funciona aunque el modelo esté trabado.
- `Ctrl+Alt+X` quita lo que hay en pantalla y calla la voz.
- Di «para» o «detente» en cualquier momento.

## Credenciales

Las claves de API y los tokens se cifran con la protección de datos de Windows para tu usuario, en `data\secrets`. Cada uno se envía solo al servicio al que pertenece, por una conexión cifrada. Nunca se escriben en registros, ajustes, la base de datos ni el código. ITACHI nunca pide tu contraseña de Google: el inicio de sesión ocurre en la página de Google, en tu navegador.

## Micrófono y pantalla

- El micrófono está cerrado salvo que presiones `Ctrl+Alt+V` o actives la palabra de activación, que viene apagada. Con ella activa, el sonido se revisa en esta PC buscando el nombre. Solo cuando se oye el nombre el sonido llega a Google, empezando unos 1.6 segundos antes. La palabra se activa con facilidad, así que otra conversación o un televisor a veces pueden iniciar una charla. Una marca en la línea de ITACHI muestra cuándo está abierto.
- Los títulos de las ventanas se usan en memoria para notar qué haces y no se guardan.
- No se sube ninguna captura de pantalla. El reconocimiento de texto ocurre en Windows.
- Mientras hay un grabador en marcha, la pantalla de ITACHI se oculta y el modelo local deja la tarjeta gráfica.

## Qué sale de la PC

| Cuándo | Qué | A dónde |
|---|---|---|
| Preguntas por una persona, lugar o tema | el tema | Wikipedia, Wikidata, Wikimedia Commons; también Openverse para una explicación visual |
| Pides una investigación o ideas | palabras de búsqueda | Google News, arXiv, GitHub, Hacker News, las páginas encontradas |
| Agregas una clave de Gemini | tu voz mientras hay una conversación abierta | Google. En el plan gratuito, Google puede usarla para mejorar sus productos. |
| Activas «Usar una IA en línea» | tus preguntas y lo que ITACHI consulta para responderlas; no el correo, la memoria ni las conversaciones anteriores | el servicio que elegiste |
| También activas «Dejar que la IA en línea vea cosas privadas» | correo, memoria y conversaciones anteriores, cuando una pregunta los necesita | el mismo servicio |
| Presionas Descargar en Sin conexión | nada sobre ti, solo la solicitud del archivo | GitHub o Hugging Face |
| Conectas una cuenta | solicitudes a esa cuenta | Google o GitHub |
| Configuras el teléfono | texto cifrado | tu propia cuenta de Cloudflare |
| Pides el clima | el nombre del lugar | Open-Meteo |

Dinero: ITACHI no cuesta nada y no compra nada. Si pones la clave de un servicio pagado, ese servicio te cobra por uso. ITACHI no puede ver el monto, así que limita las solicitudes por día (200, salvo que lo cambies).

## Juegos y apps protegidas

ITACHI no le hace nada a un juego: no lo lee, no lo intercepta, no le inyecta nada ni escribe en él. Solo nota que hay un juego al frente y se calla. No toca la pantalla de inicio de sesión de Windows ni los avisos de administrador, y se niega a presionar atajos de aprobación y sus propios botones.

## Límites conocidos

- ITACHI funciona con tus permisos de usuario. Otro programa que corra como tú podría leer su base de datos.
- La clave del teléfono está en el código de vinculación y en el almacenamiento del navegador del teléfono. Quien tenga el teléfono desbloqueado puede ver el resumen. Vincular de nuevo deja fuera al teléfono anterior.
- No se ha hecho una revisión de seguridad independiente, ni del proyecto original ni de esta edición.
