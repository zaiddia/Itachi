# Changelog

Versions follow [Semantic Versioning](https://semver.org).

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
