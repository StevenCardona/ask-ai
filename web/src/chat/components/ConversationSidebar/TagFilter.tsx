import { es } from '@/i18n/es'

interface TagFilterProps {
  tags: string[]
  activeTag: string | null
  onSelectTag: (tag: string | null) => void
}

/** "Todas" + one chip per tag; the active one is highlighted. */
export function TagFilter({ tags, activeTag, onSelectTag }: TagFilterProps) {
  const chipClasses = (isActive: boolean) => {
    return `cursor-pointer rounded-pill px-3 py-1 text-label transition-colors ${isActive ? 'bg-primary/20 text-primary' : 'bg-surface-elevated text-on-surface-muted hover:text-on-surface'}`
  }

  return (
    <div className="px-3 pb-2">
      <p className="mb-2 text-label text-on-surface-muted">{es.history.tagsLabel}</p>
      <div className="flex flex-wrap gap-1.5">
        <button
          type="button"
          aria-pressed={activeTag === null}
          onClick={() => {
            onSelectTag(null)
          }}
          className={chipClasses(activeTag === null)}
        >
          {es.history.allTags}
        </button>
        {tags.map((tag) => (
          <button
            key={tag}
            type="button"
            aria-pressed={activeTag === tag}
            onClick={() => {
              onSelectTag(activeTag === tag ? null : tag)
            }}
            className={chipClasses(activeTag === tag)}
          >
            {tag}
          </button>
        ))}
      </div>
    </div>
  )
}
