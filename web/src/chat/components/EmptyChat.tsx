import { es } from '@/i18n/es'
import { Logo } from '@/shared/components/Logo'

/** New chat without messages: robot, greeting and what the assistant can do. */
export function EmptyChat() {
  return (
    <div className="flex flex-1 flex-col items-center justify-center gap-4 px-page-x text-center">
      <Logo variant="mark" height={150} decorative className="animate-pulse-soft" />
      <h1 className="text-h2 text-on-background">{es.chat.emptyTitle}</h1>
      <p className="max-w-md text-body text-on-surface-muted">{es.chat.emptyText}</p>
    </div>
  )
}
