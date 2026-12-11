import { LoaderCircle } from 'lucide-react'

interface SpinnerProps {
  size?: number
  className?: string
}

export function Spinner({ size = 20, className = 'text-accent' }: SpinnerProps) {
  return <LoaderCircle size={size} className={`animate-spin ${className}`} aria-hidden="true" />
}
