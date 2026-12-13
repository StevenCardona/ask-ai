import { useEffect, useRef, type ReactNode } from 'react'

interface ThreadProps {
  /** Changes whenever new content arrives, so the thread scrolls to the end. */
  scrollKey: string
  /** `UserMessage` / `AssistantMessage` items, composed by the page. */
  children: ReactNode
}

/** Scrollable conversation, centered at the chat width. */
export function Thread({ scrollKey, children }: ThreadProps) {
  const scrollContainerRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const scrollContainer = scrollContainerRef.current
    if (scrollContainer !== null) {
      scrollContainer.scrollTo({ top: scrollContainer.scrollHeight })
    }
  }, [scrollKey])

  return (
    <div ref={scrollContainerRef} className="min-h-0 flex-1 overflow-y-auto">
      <ol className="mx-auto flex w-full max-w-chat flex-col gap-6 px-page-x py-8" aria-live="polite">
        {children}
      </ol>
    </div>
  )
}
