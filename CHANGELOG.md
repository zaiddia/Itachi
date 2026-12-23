# Changelog

Versions follow [Semantic Versioning](https://semver.org).

## 0.9.1, español latino, diciembre de 2026

- **La palabra de activación entiende el acento latino.** Con voces artificiales, reconoce 146 de 168 llamados; antes, 49. Las falsas activaciones bajaron de 25 a 8 en 200 frases normales en español. Di «Itachi» o «Yarvis».
- **Voz sin conexión comprobada.** Las voces Alex y Dora se generaron con el modelo real y un reconocedor de voz entendió casi todo. Se corrigió cómo dicen «Chrome», «app» y números como «21 hoy».
- Quitar los silencios de una grabación con muchos cortes fallaba con las versiones recientes de FFmpeg. El error venía del proyecto original.
- Frases mal construidas, como «unos 8 horas» o «unos una hora».
- Una app con nombre distinto en español e inglés («bloc de notas», «calculadora») podía no encontrarse, y el mensaje incluía un carácter invisible.
- «jueves» podía confundirse con «Jarvis» al comprobar el nombre.
- No se podía configurar el espacio de trabajo de publicación, programación, aprobación ni análisis.
- La misma frase se traducía varias veces; ahora solo una.
- La herramienta de línea de comandos ya está en español, y se quitaron las advertencias de compilación.

## Edición en español latino, diciembre de 2026

Basada en 0.9.0 (commit 63225c2).

- Órdenes, fechas, horas, números y cuentas en español latinoamericano (tú, vos y usted, con o sin tildes): `src/Itachi.Core/Mind/Spanish.cs`.
- Interfaz, respuestas, ajustes, instalador, página del teléfono, extensión y guías en español.
- Pronunciación latinoamericana para la voz sin conexión: `src/Itachi.Service/Voice/Castellano.cs`.
- Los botones delicados y las palabras que ordenan o prohíben una acción también se reconocen en español.
- Wikipedia y Google News en español; el inglés queda como respaldo en la enciclopedia.
- El instalador se compila en UTF-8 para que las tildes se vean bien.

## 0.9.0, December 2026

First public version.

- Talk or type in English, Hindi and Hinglish, with an optional wake word.
- Day planning, reminders, memory, research with sources, and visual explanations.
- Opens apps and files, controls media, and presses buttons in other windows, under a permission system with a full record and an emergency stop.
- Choice of AI: Gemini, OpenAI, Anthropic, OpenRouter, Groq, any OpenAI-format server, or an offline model.
- Offline voice, hearing and AI models, downloaded inside the app and checked before use.
- Installer for Windows 11 and Windows 10 (version 2004 or newer). Not yet tested on a real Windows 10 PC.
- An original eye design as an alternative to the default one.
