/** "Ana María Pérez" → "AP": first letter of the first and last words. */
export function getInitials(fullName: string): string {
  const words = fullName
    .trim()
    .split(/\s+/)
    .filter((word) => word.length > 0)
  if (words.length === 0) {
    return '?'
  }
  const firstInitial = words[0].charAt(0)
  const lastInitial = words.length > 1 ? words[words.length - 1].charAt(0) : ''
  return `${firstInitial}${lastInitial}`.toUpperCase()
}
