import logoMark from '@/assets/logo-mark.png'
import logoWordmark from '@/assets/logo-wordmark.png'
import { es } from '@/i18n/es'

interface LogoProps {
  variant?: 'mark' | 'wordmark'
  /** Height in pixels. */
  height?: number
  className?: string
  decorative?: boolean
}

/** The images have a black background; `mix-blend-screen` drops it on the dark canvas and keeps the glow. */
export function Logo({ variant = 'wordmark', height = 32, className = '', decorative = false }: LogoProps) {
  return (
    <img
      src={variant === 'mark' ? logoMark : logoWordmark}
      alt={decorative ? '' : es.app.name}
      style={{ height }}
      className={`w-auto mix-blend-screen select-none ${className}`}
      draggable={false}
    />
  )
}
