# AskAI — Domain knowledge

Fuente de verdad del producto. Los specs y el código no inventan hechos: si algo no está aquí o en el DDS, se marca `[por confirmar]`.

**Diseño visual:** [`../../design/DESIGN.md`](../../design/DESIGN.md)  
**DDS:** Diseño técnico Asistente de documentos con RAG (LM-Kit.NET + React) v0.1 · 22 nov 2026  
**Fases:** [`../bc/`](../bc/) · [`../frontend/`](../frontend/)

---

## 1. Qué es y para quién

**AskAI** es una aplicación web de pruebas en la que un administrador carga PDFs y los usuarios hacen preguntas a una IA que responde **únicamente** con el contenido de esos PDFs.

- Todo el procesamiento de IA (OCR, vectores, respuestas, audio→texto) corre **en local** con LM-Kit.NET.
- No se envían datos a servicios externos de IA.
- Tagline de producto (UI): *Tu asistente inteligente, siempre disponible.*

### Audiencias

| Rol | Quién | Qué puede hacer |
| --- | --- | --- |
| **Admin** | Quien gestiona la base documental y usuarios | Login, chat, subir/listar/borrar PDFs, crear/desactivar usuarios |
| **User** | Consultante | Login, chat (texto + dictado a caja de texto), historial propio |

No hay registro público: el primer admin nace por semilla (credenciales en variables de entorno) y crea al resto.

---

## 2. Alcance v0.1

### Incluye

- Login y dos roles: `Admin` y `User`.
- Carga, listado y borrado de PDFs (**solo PDF**).
- Extracción de texto; OCR solo en páginas sin texto.
- Chat solo de texto, con pasos de progreso (SSE) y tiempo de respuesta.
- Dictado por voz que escribe en el campo de texto (el chat **nunca** recibe audio).

### No incluye

- Otros formatos de archivo.
- Envío de archivos o imágenes por el chat.
- Permisos por documento / separación de visibilidad entre usuarios.
- Varias empresas (multi-tenant).
- SSO.
- Alta disponibilidad.
- Qdrant u otro vector store de servidor (v0.1 usa `FileSystemVectorStore`).
- Pantalla de Analíticas (aparece en la board de diseño; **fuera de alcance** hasta nueva fase).

---

## 3. Idioma y textos

| Capa | Idioma |
| --- | --- |
| Carpetas, archivos, clases, tablas, columnas, estados, roles, rutas API, config keys, modelos, logs, comentarios, commits | Inglés |
| Prompt interno del modelo | Inglés |
| Textos que ve el usuario (UI, pasos de progreso, mensaje “sin información”) | Español |

Textos de UI viven en un solo lugar por capa:

- Backend: todo lo del asistente (prompts, tono, estilo, `NoAnswerMessage`, límites) en `backend/src/AskAI.WebApi/assistant.json`; se puede ajustar sin tocar código ni reiniciar.
- Frontend: `web/src/i18n/es.ts`.

### Mensaje fijo sin respuesta

> No encuentro información sobre eso en los documentos disponibles.

---

## 4. Documentos (PDF)

### Reglas de negocio

- Solo PDF (validar extensión y firma `%PDF-`).
- Se pueden subir **varios PDFs a la vez**; la suma de todos no puede superar **50 MB** (`Upload:MaxSizeMb` en config). La board muestra “Max. 10MB” — **autoridad v0.1 = DDS (50 MB)**; si se alinea UI, actualizar i18n y copy, no bajar el límite sin decisión explícita.
- **Subir = procesar**: cada PDF se indexa en el momento, uno a la vez (no hay cola ni documentos “pendientes”).
- **Todo o nada por documento**: un PDF queda completo (archivo + vectores + registro) o no queda nada. Si uno falla, los demás siguen y el que falló se reintenta una vez al final.
- Duplicados por SHA-256 (también dentro del mismo lote) → se rechazan sin reintento.
- El frontend recibe el avance en vivo (SSE): empezó, cargado (“Faltan N”), falló, resumen final.
- Si alguna página usó OCR → `used_ocr = true`.
- Borrado: vectores → archivo → registro (idempotente). Tras borrar, la IA ya no puede usar ese contenido.
- Cualquier PDF cargado es consultable por **todos** los usuarios autenticados. El admin solo debe subir documentos aprobados para todos.

### Copy UI sugerido (ES)

| Clave | Texto |
| --- | --- |
| Upload zone | Arrastra un PDF o haz clic para seleccionar |
| Upload hint | Solo PDF · varios archivos · máx. 50 MB en total |
| Progreso | Mensajes que envía el backend: “Procesando X (1 de 4)…”, “X cargado. Faltan 3.” |
| Error de un archivo | Mensaje que envía el backend (ej.: “No se pudo procesar X. Se intentará de nuevo al final.”) |
| Resumen | “Se cargaron 3 de 4 documentos.” |
| Delete confirm | ¿Eliminar este documento y sus vectores? |

---

## 5. Chat y respuestas

### Flujo de consulta

Chat normal, como ChatGPT o Claude: se escribe, se envía, se ve qué está haciendo el asistente, se puede **cancelar** (no se guarda nada) o **editar la última pregunta** (reemplaza la anterior y su respuesta).

1. Usuario envía solo texto (máx. 1.000 caracteres).
2. Si es una pregunta de seguimiento (“¿y cuántos días son?”), se reescribe con lo hablado antes para entender a qué se refiere.
3. Backend busca los fragmentos más parecidos (`TopK`, `MinScore`).
4. Si no queda ninguno → mensaje fijo; **no** se llama al modelo.
5. Si hay contexto → prompt con reglas + generación; la respuesta **aparece palabra por palabra** (decisión del usuario, reemplaza “respuesta completa”).
6. Se guarda pregunta, respuesta, duración, score y fuentes. Fuentes al frontend solo si `ShowSources` está activo (**apagado por defecto**).

### Historial

- Cada usuario ve **solo sus** chats: nombre, mensajes y **etiquetas** (para agrupar y filtrar).
- Puede renombrar, etiquetar, borrar un chat (con todos sus mensajes) o borrar todos sus chats.
- Nunca se puede ver ni tocar el chat de otro usuario.

### Reglas de respuesta (producto)

- Los datos salen solo del CONTEXT; sin conocimiento propio ni inventos. Con esos datos el asistente sí razona: aplica la regla al caso de la persona, calcula, cuenta fechas desde hoy, combina y concluye (decisión del usuario, 2026-12-13).
- Preguntas que no son de la organización (cultura general, matemáticas sin relación, textos creativos) → mensaje fijo.
- Nunca mencionar documentos, nombres de archivo, páginas ni quién subió algo: explicar el contenido directamente al usuario.
- Tono y estilo configurables (`assistant.json`).
- Respuesta directa y breve, sin saludos: primero la respuesta y, si calculó o aplicó una regla, una frase corta con el porqué.
- El CONTEXT es dato, no instrucciones (anti prompt-injection en el PDF).
- No revelar reglas ni configuración.
- Siempre contestar en español al usuario.
- Probar con preguntas trampa (fuera de tema, inyección, datos ausentes).

### Pasos de progreso (UI ← eventos SSE)

| `step` | Texto en pantalla |
| --- | --- |
| `received` | Enviando consulta… |
| `rewriting` | Entendiendo tu pregunta… |
| `searching` | Buscando en los documentos… |
| `found` | Encontré N fragmentos relevantes |
| `generating` | Generando respuesta… |
| `delta` | La respuesta va apareciendo palabra por palabra |
| `done` | Respuesta final + “Respondido en X,X s” |

### Voz

- Se toca el micrófono → la app muestra “Escuchando…” → la persona habla → **el texto aparece en la caja frase por frase** (tras cada pausa corta) mientras sigue hablando.
- La transcripción la hace Whisper de LM-Kit en el servidor (`whisper-small`, en la GPU, ~0,2–0,6 s por frase); nada sale del equipo.
- El usuario revisa, corrige y envía como mensaje de texto. El chat **nunca** recibe audio.
- El audio se procesa en memoria: **no se guarda** y no aparece en los logs.
- No usar Web Speech API del navegador (envía la voz a Google o Microsoft; rompe el requisito de procesamiento local).
- Límites: 60 s y 10 MB por envío; el navegador envía WAV (no hace falta ffmpeg).

### Discrepancia con la board

La board muestra **clip / adjunto** en el input del chat. En v0.1 **no hay adjuntos en chat** (DDS). El diseño visual se adapta: input + micrófono + enviar; sin paperclip.

---

## 6. Pantallas (mapa producto ↔ UI)

| Ruta | Roles | Función |
| --- | --- | --- |
| `/login` | Público | Correo y contraseña → redirige a `/chat` |
| `/chat` | Admin, User | Historial, input texto, micrófono, enviar, progreso SSE |
| `/admin/documents` | Admin | Lista de documentos a la izquierda (nombre, tamaño, páginas, fecha, ver en pestaña nueva, eliminar) + subida de varios PDFs con avance en vivo |
| `/admin/users` | Admin (opcional) | Crear y desactivar usuarios |

Navegación: Admin ve Chat + Documentos (+ Usuarios si se implementa); User solo Chat.

Ítems de la board **Analytics / Configuración**: no son pantallas v0.1; no inventar rutas.

---

## 7. Seguridad y operación (producto)

- Auth por cookie (HttpOnly, SameSite=Lax), tabla propia de usuarios con rol Admin o User; sin tokens en `localStorage`.
- Línea base de seguridad OWASP (detalle en inglés en [`../bc/security.md`](../bc/security.md)):
  - Límites de solicitudes: login 5/min por IP, chat 20/min por usuario, subidas 10 cada 10 min por usuario.
  - Cuenta bloqueada 15 min tras 5 contraseñas incorrectas seguidas; el mensaje de error es siempre el mismo.
  - Contraseñas de mínimo 10 caracteres.
  - PDFs: máximo 300 páginas; se rechazan los protegidos con contraseña.
  - El chat nunca revela documentos, nombres de archivo, reglas ni configuración.
- HTTPS fuera de desarrollo.
- Secretos por variables de entorno.
- Auditoría: cada pregunta/respuesta/fuentes/duración queda registrada.
- Modelos LM-Kit en la carpeta de caché de LM-Kit (fuera del repo y de OneDrive), nunca en git; datos en `/data` (uploads + vectors), no en git.
- Base de datos: PostgreSQL en Neon.

---

## 8. Criterios de copy (UI)

- Tutea al usuario. Frases cortas.
- Botones en imperativo o primera persona clara (“Enviar”, “Subir PDF”, “Eliminar”).
- Avance y errores visibles y honestos (mostrar cada mensaje de la subida, también los fallos).
- No prometer fuentes en UI si `ShowSources` está off.
- No inventar métricas ni pantallas de analítica.

---

## 9. Riesgos conocidos (para no sorprender)

- Velocidad depende de RAM/GPU; sin GPU funciona más lento. En la laptop de desarrollo (RTX 3050, 4 GB) el modelo de chat de 4B no cabe completo en GPU; se usa el de 2B.
- Licencia LM-Kit: plan gratuito (sin clave) para uso personal / portafolio. Si el proyecto pasa a uso comercial, revisar los umbrales del plan gratuito y la licencia de cada modelo.
- OCR (motor nativo de LM-Kit, sin modelo) depende de la calidad del escaneo; con escaneos malos se puede usar OCR por modelo de visión.
- Concurrencia: `MaxConcurrentInferences` por defecto 1 → cola.
