import { es } from '@/i18n/es'

/** Temporary page for routes whose screen arrives in a later spec (FE-02…FE-07). */
export function PlaceholderPage({ title }: { title: string }) {
  return (
    <section className="px-page-x py-8">
      <h1 className="text-h2 text-on-background">{title}</h1>
      <p className="mt-2 text-caption text-on-surface-muted">{es.pages.comingSoon}</p>
    </section>
  )
}
