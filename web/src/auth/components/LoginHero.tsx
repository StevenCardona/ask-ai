import { es } from '@/i18n/es'
import { Logo } from '@/shared/components/Logo'

/** Left half of the login (hidden on small screens): robot + tagline. */
export function LoginHero() {
  return (
    <aside className="hidden flex-col items-center justify-center gap-8 border-r border-outline-subtle bg-surface/40 p-12 lg:flex">
      <Logo variant="mark" height={240} decorative className="animate-pulse-soft" />
      <div className="max-w-md text-center">
        <p className="text-h2 text-on-background">{es.app.tagline}</p>
        <p className="mt-3 text-body text-on-surface-muted">{es.login.heroText}</p>
      </div>
    </aside>
  )
}
