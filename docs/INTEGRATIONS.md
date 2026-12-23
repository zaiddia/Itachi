# Conectar cuentas

Nada se conecta hasta que tú lo haces. Cada punto necesita algo que solo tú puedes hacer. Abre los ajustes escribiéndole «ajustes» a ITACHI.

En los comandos, `<ITACHI>` es la carpeta donde está ITACHI. En una copia instalada es `%LOCALAPPDATA%\Programs\ITACHI`, con sus programas en `app`; en una copia compilada desde el código es la carpeta del proyecto, con sus programas en `dist\app`.

## Una IA en línea

Ajustes, AI. Elige un servicio, presiona «Obtener una clave», pega la clave y presiona Enter. ITACHI la comprueba y sugiere un modelo. OpenAI y Anthropic cobran a tu cuenta por uso, y ITACHI no puede ver el monto; pon un límite en su sitio. En Ajustes, AI también hay un límite diario de solicitudes.

## Gemini, para la voz natural (unos 2 minutos)

1. Entra a https://aistudio.google.com/apikey y crea una clave en un proyecto **sin facturación**. Eso es lo que la mantiene gratis.
2. En Ajustes, AI (o en la página Inicio), pégala junto a Gemini.

En el plan gratuito, Google puede usar lo que digas para mejorar sus productos. Si no quieres eso, no pongas la clave; ITACHI usará la voz de esta PC.

## Google: Gmail, Calendar, Drive, Sheets, YouTube (unos 10 minutos, una vez)

Google exige que registres tu propia app para esto.

1. Abre https://console.cloud.google.com y crea un proyecto llamado ITACHI. No agregues facturación.
2. En APIs and Services, Library, activa Gmail API, Google Calendar API, Google Drive API, Google Sheets API y YouTube Data API v3.
3. En Google Auth Platform, Branding, escribe el nombre de la app y tu correo. Audience: External. Agrégate como usuario de prueba.
4. En Clients, Create client, elige Desktop app. Copia el ID y el secreto de cliente en Ajustes, Conexiones.
5. Presiona «Iniciar sesión en Google». Google advierte que la app no está verificada; es tuya, así que continúa.

Mientras la app esté en «Testing», Google cierra la sesión a los 7 días. Elegir «In production» lo evita; para uso propio no necesita la revisión de Google, pero la página de advertencia se mantiene.

| Cuenta | ITACHI puede | ITACHI no puede |
|---|---|---|
| Gmail | leer correos, reconocer patrocinios y fechas límite; escribir borradores si lo activas | enviar, borrar ni cambiar correos |
| Calendar | leer eventos y planear alrededor de ellos | cambiar eventos |
| Drive | buscar archivos por nombre | leer su contenido |
| Sheets | llevar una hoja de patrocinios creada por él; apagado hasta que lo actives | ver tus otras hojas |
| YouTube | leer las cifras públicas y los videos de tu canal | subir, editar ni comentar |

## GitHub (1 minuto)

En https://github.com/settings/personal-access-tokens crea un token detallado (fine-grained) con acceso de solo lectura a repositorios públicos. Pégalo en los ajustes. Muestra los issues y pull requests asignados a ti.

## Tu teléfono (unos 15 minutos, una vez)

Necesitas una cuenta gratuita de Cloudflare y [Node.js](https://nodejs.org). En una terminal:

```powershell
cd <ITACHI>\cloud
npx wrangler login
npx wrangler d1 create itachi
```

Copia el `database_id` que aparece en `<ITACHI>\cloud\wrangler.toml` y luego:

```powershell
npx wrangler d1 execute itachi --remote --file schema.sql
npx wrangler deploy
```

Pon la dirección que aparece en Ajustes, Conexiones, Teléfono. ITACHI muestra dos valores y un código QR:

```powershell
npx wrangler secret put PC_HASH
npx wrangler secret put PHONE_HASH
```

Escanea el código con la cámara del teléfono y usa «Agregar a la pantalla de inicio». El código es la clave, así que no lo muestres en una transmisión.

## Otros asistentes de IA

| Servicio | Traer conversaciones anteriores | Mientras conversas |
|---|---|---|
| ChatGPT | Settings, Data controls, Export. Luego `itachi-cli import <archivo>` | no es posible |
| Claude | Settings, Privacy, Export. Se importa igual | por MCP, ver abajo |
| Gemini | Google Takeout, My Activity, Gemini Apps, JSON | no es posible |
| Cualquiera | el botón «Guardar en ITACHI» del navegador, una página a la vez | no |

**MCP** permite que Claude Desktop o Claude Code lean tu plan y tu memoria, y agreguen tareas. Activa «Permitir que usen ITACHI» en Ajustes, Conexiones, y luego:

```powershell
claude mcp add itachi -- <ITACHI>\app\itachi-cli.exe mcp
```

**Botón del navegador (prototipo):** en Chrome abre `chrome://extensions`, activa el modo de desarrollador, presiona «Cargar descomprimida» y elige `<ITACHI>\extension`. Guarda la página en la que estás en Descargas\ITACHI, solo cuando lo presionas. Se probó con páginas de imitación, todavía no con los sitios reales.

## No disponible

- **vidIQ**: no existe un inicio de sesión que ITACHI pueda usar. Aparece como «No disponible».
- **YouTube Studio**: no se leen las estadísticas privadas (ingresos, retención). Aparece como «Limitado».
- **Instagram, WhatsApp, Discord, Notion**: no están hechos.
