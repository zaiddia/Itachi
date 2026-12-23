<div align="center">

# ITACHI en español latino

**Un asistente personal con IA para Windows: le hablas o le escribes en español, y lo hace**

![La cabina de ITACHI, con datos de prueba](docs/images/cockpit.jpg)

</div>

Esta es una edición en español latinoamericano de [ITACHI](https://github.com/techgptoffical/ITACHI), un proyecto de código abierto con licencia MIT. El texto original en inglés está en [README.en.md](README.en.md). Las imágenes son de la versión original.

ITACHI planea tu día, recuerda lo que le cuentas, explica temas con imágenes, encuentra y abre archivos y apps, presiona botones por ti y lo muestra todo en una cabina de cristal sobre tu escritorio.

## Qué cambia en esta edición

- **Entiende el español de toda Latinoamérica**: tú, vos y usted (`abre`, `abrí`, `abra`, `ábreme`), con o sin tildes. También sigue entendiendo las órdenes en inglés.
- **Fechas y horas como se dicen aquí**: «mañana a las 5», «el viernes a las 9 y media», «en media hora», «el 15 de enero».
- **Responde, habla y muestra todo en español**, con las explicaciones tomadas de Wikipedia en español.
- **Voz sin conexión en español**, con *seseo* y pronunciación latinoamericana, y voces Alex y Dora.
- **Reconoce los botones delicados en español** (Pagar, Enviar, Publicar, Eliminar, Instalar…) y siempre espera tu «sí» antes de presionarlos.
- **Cuentas con el formato de tu país**: respeta si Windows usa `1.500,25` o `1,500.25`.

## Descargar el instalador

GitHub compila esta edición en cada cambio. Entra a [Actions](https://github.com/zaiddia/Itachi/actions/workflows/build.yml) con tu cuenta de GitHub, abre la ejecución más reciente que tenga una marca verde y descarga **ITACHI-instalador**. Dentro del zip están el `.exe` y su huella en `SHA256.txt`.

El instalador no está firmado, así que Windows puede decir «Windows protegió su PC». Compara la huella con `Get-FileHash` y, si coincide, elige *Más información*, *Ejecutar de todas formas*.

## Compilarla tú

Necesitas Windows 10 u 11 de 64 bits, el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) y [Git para Windows](https://git-scm.com/download/win). En Git Bash, dentro de esta carpeta:

```bash
bash scripts/get-models.sh small   # tres modelos pequeños de voz, unos 20 MB
./run.sh                           # compila y abre ITACHI
./test.sh                          # ejecuta las pruebas
```

Para crear el instalador, en PowerShell 7:

```powershell
./scripts/package.ps1
```

El instalador queda en `dist\release`. Una copia compilada así guarda sus datos en su propia carpeta `data`.

## Darle una IA

Necesitas una de estas opciones. Se configuran en **Ajustes, AI**; escríbele `ajustes` a ITACHI para abrirlos.

| Servicio | Dónde obtener la clave | Costo |
|---|---|---|
| Google Gemini | https://aistudio.google.com/apikey | tiene plan gratuito; también le da su voz natural |
| OpenAI (ChatGPT) | https://platform.openai.com/api-keys | se paga por uso |
| Anthropic (Claude) | https://platform.claude.com/settings/keys | se paga por uso |
| OpenRouter | https://openrouter.ai/settings/keys | algunos modelos son gratis |
| Groq | https://console.groq.com/keys | tiene plan gratuito |
| Otra dirección | lo que use el formato de OpenAI, como Ollama o LM Studio | propio |

Las claves se cifran para tu cuenta de Windows y solo se envían al servicio al que pertenecen. **Nunca muestres una clave en un video o una captura, ni la pongas en el código.**

Sin internet: en **Ajustes, Sin conexión** se descargan una voz, el reconocimiento de voz y un modelo de IA. Los dos últimos necesitan una tarjeta NVIDIA.

## Usarlo

| Presiona | Para |
|---|---|
| `Ctrl+Alt+V` | hablar; otra vez para terminar |
| `Ctrl+Alt+Espacio` | escribir (`Ctrl+Alt+I` si otro programa usa esa tecla) |
| `Ctrl+Alt+H` | abrir o cerrar la cabina |
| `Ctrl+Alt+X` | cerrar todo y dejar de hablar |
| `Ctrl+Alt+Y` / `N` | sí o no cuando pide permiso |
| `Ctrl+Alt+End` (`Fin`) | parada de emergencia, hasta que escribas `reanuda` |

Para probar:

| Di o escribe | Qué hace |
|---|---|
| «¿Qué tengo que hacer hoy?» | tu plan del día |
| «Agrega una tarea: editar el video para el viernes» | la anota con su fecha |
| «Recuérdame en 20 minutos sacar el pan» | te avisa |
| «Pon el último video de mi canal favorito» | lo abre en YouTube |
| «Abre Chrome y baja el volumen» | hace las dos cosas |
| «Explícame los agujeros negros de forma visual» | lo explica con imágenes |
| «Busca el PDF de la matrícula» | encuentra el archivo |
| «¿Cómo está el clima en Bogotá?» | el clima |
| «Cuando diga hora de grabar, abre OBS y luego no molestar» | crea una rutina |

## Privacidad

Tu memoria, tareas y claves se quedan en tu PC. Lo que preguntas llega al servicio de IA que elegiste. El correo, la memoria y las conversaciones anteriores no se envían a una IA en línea, salvo que lo permitas. No hay cuenta ni rastreo. La lista completa está en [docs/SECURITY.md](docs/SECURITY.md).

## Límites conocidos

- La voz natural de Gemini recibe la instrucción de hablar en español latino; el acento exacto lo decide Google.
- La palabra de activación («Itachi» o «Jarvis») usa un detector entrenado en inglés, así que con acento latino puede fallar más. `Ctrl+Alt+V` siempre funciona.
- La primera versión de la pantalla (`Itachi.Shell`, que ya no se usa) y la herramienta de línea de comandos siguen en inglés.
- Las pruebas de los módulos que dependen de Windows todavía esperan los mensajes en inglés.
- También aplican los límites del proyecto original, en [README.en.md](README.en.md).

## Licencia

El código tiene [licencia MIT](LICENSE), del proyecto ITACHI. El trabajo de terceros está en [docs/THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md). El nombre y el diseño del ojo aluden a un personaje existente y **no** están cubiertos por la licencia MIT; lee [NOTICE.md](NOTICE.md) antes de publicarlos o vender algo con ellos. En Ajustes, Comportamiento, puedes elegir un ojo original que sí lo está.
