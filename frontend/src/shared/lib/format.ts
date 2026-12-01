export function plural(count: number, singular: string, pluralForm = `${singular}s`) {
  return `${count} ${count === 1 ? singular : pluralForm}`
}

export function intervalLabel(days: number) {
  if (days < 30) return `${days} d`
  if (days < 365) return `${(days / 30).toFixed(days < 60 ? 1 : 0)} mo`
  return `${(days / 365).toFixed(1)} y`
}

export function relativeTime(iso: string, locale: string, now = new Date()) {
  const diff = new Date(iso).getTime() - now.getTime()
  const abs = Math.abs(diff)
  const rtf = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' })
  const minute = 60_000, hour = 3_600_000, day = 86_400_000
  if (abs < hour) return rtf.format(Math.round(diff / minute), 'minute')
  if (abs < day) return rtf.format(Math.round(diff / hour), 'hour')
  if (abs < 30 * day) return rtf.format(Math.round(diff / day), 'day')
  return new Date(iso).toLocaleDateString(locale, { day: 'numeric', month: 'short' })
}

export function dayLabel(day: string, locale: string, options: Intl.DateTimeFormatOptions) {
  return new Date(`${day}T12:00:00`).toLocaleDateString(locale, options)
}

export function daysUntil(day: string, now = new Date()) {
  const today = new Date(now.getFullYear(), now.getMonth(), now.getDate())
  return Math.round((new Date(`${day}T00:00:00`).getTime() - today.getTime()) / 86_400_000)
}

export function errorText(err: unknown, fallback: string) {
  return err instanceof Error && err.message ? err.message : fallback
}
