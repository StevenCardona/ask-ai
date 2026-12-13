import { useEffect, useRef } from 'react'

/**
 * Hold Ctrl+D (Cmd+D on Mac) to talk: press starts, releasing D or Ctrl stops. Key repeats while held are ignored
 * (they also stop the browser's "bookmark this page"). Leaving the window counts as releasing.
 */
export function usePushToTalkShortcut(onPress: () => void, onRelease: () => void) {
  const handlersRef = useRef({ onPress, onRelease })

  useEffect(() => {
    handlersRef.current = { onPress, onRelease }
  })

  useEffect(() => {
    let isHolding = false

    const release = () => {
      if (isHolding) {
        isHolding = false
        handlersRef.current.onRelease()
      }
    }
    const handleKeyDown = (keyboardEvent: KeyboardEvent) => {
      if ((keyboardEvent.ctrlKey || keyboardEvent.metaKey) && keyboardEvent.key.toLowerCase() === 'd') {
        keyboardEvent.preventDefault()
        if (!keyboardEvent.repeat && !isHolding) {
          isHolding = true
          handlersRef.current.onPress()
        }
      }
    }
    const handleKeyUp = (keyboardEvent: KeyboardEvent) => {
      const key = keyboardEvent.key.toLowerCase()
      if (key === 'd' || key === 'control' || key === 'meta') {
        release()
      }
    }

    window.addEventListener('keydown', handleKeyDown)
    window.addEventListener('keyup', handleKeyUp)
    window.addEventListener('blur', release)
    return () => {
      window.removeEventListener('keydown', handleKeyDown)
      window.removeEventListener('keyup', handleKeyUp)
      window.removeEventListener('blur', release)
    }
  }, [])
}
