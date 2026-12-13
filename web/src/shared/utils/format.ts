const locale = 'es-CO'

const megabyteFormatter = new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 })
const dateFormatter = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', year: 'numeric' })

/** 2516582 → "2,4 MB"; small files → "18 KB". */
export function formatFileSize(sizeBytes: number): string {
  const kilobytes = sizeBytes / 1024
  if (kilobytes < 1024) {
    return `${Math.max(1, Math.round(kilobytes))} KB`
  }
  return `${megabyteFormatter.format(kilobytes / 1024)} MB`
}

/** UTC ISO date from the API → "11 dic 2026" in the browser's time zone. */
export function formatDate(isoDate: string): string {
  // Built from parts: browsers differ in the literals ("11 de dic de 2026", "11 dic. 2026").
  const dateParts = dateFormatter.formatToParts(new Date(isoDate))
  const findPart = (partType: Intl.DateTimeFormatPartTypes) => {
    return dateParts.find((datePart) => datePart.type === partType)?.value.replace('.', '') ?? ''
  }
  return `${findPart('day')} ${findPart('month')} ${findPart('year')}`
}

const secondsFormatter = new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 })

/** 1834 ms → "1,8" (seconds with one decimal, Spanish comma). */
export function formatDuration(durationMs: number): string {
  return secondsFormatter.format(durationMs / 1000)
}
