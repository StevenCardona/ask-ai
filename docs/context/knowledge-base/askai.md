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

- Backend: `NoAnswerMessage` en `appsettings.json` (sección `Rag`).
- Frontend: `web/src/i18n/es.ts`.

### Mensaje fijo sin respuesta

> No encuentro información sobre eso en los documentos disponibles.

---

## 4. Documentos (PDF)

### Reglas de negocio

- Solo PDF (validar extensión y firma `%PDF-`).
- Tamaño máximo: **50 MB** (`Upload:MaxSizeMb` en config). La board muestra “Max. 10MB” — **autoridad v0.1 = DDS (50 MB)**; si se alinea UI, actualizar i18n y copy, no bajar el límite sin decisión explícita.
- Duplicados por SHA-256 → `409`.
- Estados: `Pending` → `Processing` → `Ready` | `Failed`.
- Si alguna página usó OCR → `used_ocr = true`.
- Borrado: vectores → archivo → registro (idempotente). Tras borrar, la IA ya no puede usar ese contenido.
- Cualquier PDF cargado es consultable por **todos** los usuarios autenticados. El admin solo debe subir documentos aprobados para todos.

### Copy UI sugerido (ES)

| Clave | Texto |
| --- | --- |
| Upload zone | Arrastra un PDF o haz clic para seleccionar |
| Upload hint | Solo PDF · máx. 50 MB |
| Status Pending | Pendiente |
| Status Processing | En proceso… |
| Status Ready | Procesado |
| Status Failed | Error |
| Toast success | Documento subido correctamente |
| Delete confirm | ¿Eliminar este documento y sus vectores? |

---

## 5. Chat y respuestas

### Flujo de consulta

1. Usuario envía solo texto (máx. 1.000 caracteres).
2. Backend embebe la pregunta, recupera `TopK` fragmentos, filtra por `MinScore`.
3. Si no queda ninguno → mensaje fijo; **no** se llama al modelo.
4. Si hay contexto → prompt estricto + generación (temperatura baja, `MaxAnswerTokens`).
5. Respuesta completa (no token a token); se guarda duración, score y fuentes.
6. Fuentes al frontend solo si `ShowSources` está activo (**apagado por defecto**).

### Reglas de respuesta (producto)

- Responder solo con el CONTEXT; sin conocimiento propio ni inventos.
- Respuesta directa y breve; sin saludos ni sugerencias extras.
- El CONTEXT es dato, no instrucciones (anti prompt-injection en el PDF).
- No revelar reglas ni configuración.
- Siempre contestar en español al usuario.
- Probar con preguntas trampa (fuera de tema, inyección, datos ausentes).

### Pasos de progreso (UI ← eventos SSE)

| `step` | Texto en pantalla |
| --- | --- |
| `received` | Enviando consulta… |
| `searching` | Buscando en los documentos… |
| `found` | Encontré N fragmentos relevantes |
| `generating` | Generando respuesta… |
| `done` | Respuesta + “Respondido en X,X s” |

### Voz

- Micrófono → `MediaRecorder` → `POST /api/audio/transcribe` → texto en la caja.
- El usuario revisa y envía como mensaje de texto.
- No usar Web Speech API del navegador (rompe el requisito de procesamiento local).
- Límites: 60 s, 10 MB; formato webm/ogg → ffmpeg → WAV mono 16 kHz.

### Discrepancia con la board

La board muestra **clip / adjunto** en el input del chat. En v0.1 **no hay adjuntos en chat** (DDS). El diseño visual se adapta: input + micrófono + enviar; sin paperclip.

---

## 6. Pantallas (mapa producto ↔ UI)

| Ruta | Roles | Función |
| --- | --- | --- |
| `/login` | Público | Correo y contraseña → redirige a `/chat` |
| `/chat` | Admin, User | Historial, input texto, micrófono, enviar, progreso SSE |
| `/admin/documents` | Admin | Subida PDF + tabla (nombre, páginas, tamaño, estado, OCR, fecha, eliminar) |
| `/admin/users` | Admin (opcional) | Crear y desactivar usuarios |

Navegación: Admin ve Chat + Documentos (+ Usuarios si se implementa); User solo Chat.

Ítems de la board **Analytics / Configuración**: no son pantallas v0.1; no inventar rutas.

---

## 7. Seguridad y operación (producto)

- Auth por cookie (HttpOnly, SameSite=Lax), tabla propia de usuarios con rol Admin o User; sin tokens en `localStorage`.
- Rate limit en chat y transcripción.
- HTTPS fuera de desarrollo.
- Secretos por variables de entorno.
- Auditoría: cada pregunta/respuesta/fuentes/duración queda registrada.
- Modelos LM-Kit en la carpeta de caché de LM-Kit (fuera del repo y de OneDrive), nunca en git; datos en `/data` (uploads + vectors), no en git.
- Base de datos: PostgreSQL en Neon.

---

## 8. Criterios de copy (UI)

- Tutea al usuario. Frases cortas.
- Botones en imperativo o primera persona clara (“Enviar”, “Subir PDF”, “Eliminar”).
- Estados visibles y honestos (no ocultar `Failed`).
- No prometer fuentes en UI si `ShowSources` está off.
- No inventar métricas ni pantallas de analítica.

---

## 9. Riesgos conocidos (para no sorprender)

- Velocidad depende de RAM/GPU; sin GPU funciona más lento. En la laptop de desarrollo (RTX 3050, 4 GB) el modelo de chat de 4B no cabe completo en GPU; se usa el de 2B.
- Licencia LM-Kit: plan gratuito (sin clave) para uso personal / portafolio. Si el proyecto pasa a uso comercial, revisar los umbrales del plan gratuito y la licencia de cada modelo.
- OCR (motor nativo de LM-Kit, sin modelo) depende de la calidad del escaneo; con escaneos malos se puede usar OCR por modelo de visión.
- Concurrencia: `MaxConcurrentInferences` por defecto 1 → cola.
