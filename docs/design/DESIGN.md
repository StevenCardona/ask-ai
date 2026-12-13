---
name: AskAI
tagline: Tu asistente inteligente, siempre disponible
mode: dark
colors:
  primary: '#6366F1'
  secondary: '#8B5CF6'
  accent: '#06B6D4'
  background: '#0F172A'
  surface: '#1E293B'
  surface-elevated: '#334155'
  on-background: '#F8FAFC'
  on-surface: '#E2E8F0'
  on-surface-muted: '#94A3B8'
  on-primary: '#FFFFFF'
  success: '#22C55E'
  success-container: '#14532D'
  warning: '#F59E0B'
  error: '#EF4444'
  error-container: '#7F1D1D'
  outline: '#475569'
  outline-subtle: '#334155'
  chat-user-bubble: '#6366F1'
  chat-assistant-bubble: '#1E293B'
  upload-dashed: '#475569'
typography:
  font-family: Inter
  h1:
    fontSize: 32px
    lineHeight: 40px
    fontWeight: '700'
  h2:
    fontSize: 24px
    lineHeight: 32px
    fontWeight: '600'
  h3:
    fontSize: 18px
    lineHeight: 28px
    fontWeight: '500'
  body:
    fontSize: 16px
    lineHeight: 24px
    fontWeight: '400'
  caption:
    fontSize: 14px
    lineHeight: 20px
    fontWeight: '400'
  label:
    fontSize: 12px
    lineHeight: 16px
    fontWeight: '500'
rounded:
  sm: 6px
  md: 10px
  lg: 14px
  xl: 20px
  pill: 999px
spacing:
  unit: 4px
  page-x: 24px
  header-h: 64px
  chat-sidebar-w: 280px
  chat-max-w: 720px
---

# AskAI — Design system

Visual authority: [`design-system.png`](./design-system.png) (board AskAI).  
Product scope: [`../context/knowledge-base/askai.md`](../context/knowledge-base/askai.md) + DDS.  
Mockups under `mobile/` and `web/` are atmosphere references when added — not pixel law.

---

## Brand & Style

- **Name:** AskAI (lockup wordmark + simple geometric mark).
- **Feel:** Dark utility product — deep navy surfaces, indigo/violet primary, cyan accent for focus/progress.
- **Layout:** Top **header** with the navigation + workspace. The chat adds a **left sidebar with the conversation history** (ChatGPT/Claude style). Mobile: header + chat thread; history as a drawer.
- **Illustration:** Friendly robot / assistant art on empty chat states (board hero). Keep one illustration family; do not mix styles.
- **Motion:** Subtle — chat “thinking” = logo + 3 animated dots, SSE step fade, upload spinner + progress bar, toast slide-in. No neon glow spam.
- **Theme:** dark only. The board's moon (theme toggle) is not shipped.

---

## Colors

| Token | Hex | Use |
| --- | --- | --- |
| `primary` | `#6366F1` | CTA, send, active nav, user bubbles |
| `secondary` | `#8B5CF6` | Gradients / hover emphasis (sparingly) |
| `accent` | `#06B6D4` | Progress highlights, focus rings, links |
| `background` | `#0F172A` | App canvas |
| `surface` | `#1E293B` | Cards, sidebar, assistant bubbles, inputs |
| `surface-elevated` | `#334155` | Menus, elevated panels |
| `on-background` / `on-surface` | `#F8FAFC` / `#E2E8F0` | Primary text |
| `on-surface-muted` | `#94A3B8` | Secondary text, placeholders |
| `success` | `#22C55E` | Badge “Procesado”, toast OK |
| `warning` | `#F59E0B` | Retry / attention |
| `error` | `#EF4444` | Failed, destructive |

Map to CSS variables / Tailwind theme in `web`. Do not introduce purple-on-white light marketing themes for this product shell.

---

## Typography

**Font:** Inter (all roles). Load via system or self-hosted; avoid swapping to Inter+display serif mixes.

| Role | Size / line | Weight |
| --- | --- | --- |
| H1 | 32 / 40 | Bold 700 |
| H2 | 24 / 32 | Semibold 600 |
| H3 | 18 / 28 | Medium 500 |
| Body | 16 / 24 | Regular 400 |
| Caption | 14 / 20 | Regular 400 |
| Label | 12 / 16 | Medium 500 |

UI copy language: Spanish (`es`). Code/routes: English.

---

## Layout & Spacing

- Base unit **4px**. Page padding ~24px desktop.
- **Header:** ~64px. Left: logo with name, then the navigation (Admin only; active item = primary tint). Right: user block = avatar with initials, name, small role below, logout button.
- **Chat sidebar:** ~280px on `surface`: “Nuevo chat”, tag filter chips (“Todas” + tags), conversation list (title + tags; active = primary tint; edit and delete icons on hover, always visible on touch), “Borrar todos los chats” at the bottom. Phone: hidden; a “Chats” button opens it as a drawer.
- **Chat column:** max-width ~720px centered in workspace.
- **Documents:** full-width table under page title + upload zone.
- Desktop-first for admin tables; chat must work on mobile (board phone frame).

---

## Elevation & Depth

- Prefer flat surfaces + 1px `outline` borders over heavy shadows.
- Soft shadow only on toasts/dropdowns: `0 8px 24px rgba(0,0,0,0.35)`.
- No multi-layer candy glow; accent glow only on primary CTA hover if kept very subtle.

---

## Shapes

- Controls: `rounded-md` / `rounded-lg` (10–14px).
- Badges & chips: `pill`.
- Upload zone: dashed border, large radius (~14px).
- Avatars: circle.

---

## Components

### Buttons

- **Primary:** fill `primary`, text white, rounded — “Enviar”, “Subir”.
- **Secondary / outline:** transparent + `outline` border — “Cancelar”.
- **Destructive:** `error` text or filled for confirm delete.
- Icon buttons (mic, send, more): square/circle on `surface`.

### Inputs

- Dark `surface` field, muted placeholder, focus ring `accent`.
- Chat composer: multiline + **mic** + **send**.  
  **v0.1:** no paperclip / attachments (DDS). Board clip is out of scope — do not implement.

### Chips / quick prompts (optional empty state)

Board shows suggestion chips (“¿Qué es este documento?”, “Resume este PDF”, …). Allowed as **local UI helpers** that only insert text into the composer; they are not a separate backend feature.

### Status badges

Used in the live upload list (documents have no stored status: upload = index).

| Status | Look |
| --- | --- |
| Procesado (`uploaded`) | Green pill + dot |
| En proceso… (`started`) | Muted pill + spinner |
| Se reintentará (`willRetry`) | Warning pill |
| Error (`failed`) | Error pill |

### Documents page (two columns)

Left panel (~384px, own scroll, `surface` tint): “Tus documentos (N)”, one item per PDF: PDF tile, name, size · pages · date, **Ver** (opens the PDF in a new tab) and **Eliminar**. Right: page title, upload zone, selected files and live progress. Phone: upload first, list below. No OCR flag. No polling: the list is refreshed when an upload finishes.

### Upload zone

Dashed area, cloud icon, helper caption (“Solo PDF · varios archivos · máx. 50 MB en total”). Accept PDF only. While uploading: spinner on the current file + progress bar for the batch.

### Loading

- **Chat thinking:** logo mark + 3 animated dots, with the current SSE step label.
- **Uploads:** spinner + progress bar.
- **Pages/lists:** small spinner; no skeleton screens.

### Toasts

e.g. “Documento subido correctamente” — success or error icon, auto-dismiss after 4 s, close button. Top right, just under the header (full width with a margin on phones), so they never cover the chat composer.

### Chat bubbles

- User: `primary` fill, right-aligned.
- Assistant: `surface` + border, left-aligned; optional small bot avatar.
- Progress row: caption + accent spinner between send and final answer.
- Duration line under answer: “Respondido en X,X s”.

### Navigation

Header navigation (Admin only): Chat, Documentos, Usuarios. A User has only the chat, so no navigation is shown.
Board items Historial / Perfil become the chat sidebar and the header user menu. Analytics / Settings / “¿Necesitas más ayuda?”: **do not ship** in v0.1.

---

## Screens (visual checklist)

| Screen | Must show |
| --- | --- |
| Login | Split screen: left robot + tagline (hidden on mobile), right form (logo, email, password with show/hide, primary submit, error box) |
| Chat | Header + history sidebar + thread or empty robot state + composer (text, mic, send) + SSE steps |
| Documents | Header + left documents panel (Ver / Eliminar) + right: title “Gestión de Documentos”, upload zone, live upload list |
| Users | Header + simple admin list/create/edit/deactivate/delete (utilitarian; match tokens) |

---

## Do / Don’t

**Do:** dark navy canvas, indigo CTAs, cyan focus, Inter, calm admin density, honest status badges.  
**Don’t:** light purple marketing landing, neon everywhere, emoji rows, fake analytics widgets, chat attachments, inventing screens not in the KB/DDS.

---

## Assets

| Path | Role |
| --- | --- |
| `design-system.png` | Full board (source of truth for tokens & composition) |
| `assets/` | Logo with name, robot icon (`.png`, `.ico`) — black background; resized copies go to `web/src/assets/` and `web/public/` |
| `mobile/` | Phone mockups (add when cropped) |
| `web/` | Desktop mockups (add when cropped) |
