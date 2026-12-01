import type { DayHistory } from '@/shared/types'

export interface ActivityCell {
  day: string
  reviews: number
  marked: number
  correct: number
  level: 0 | 1 | 2 | 3 | 4 | 5
  isToday: boolean
  isFuture: boolean
}

interface ActivityMonth {
  name: string
  column: number
}

export interface ActivityYear {
  cells: ActivityCell[]
  months: ActivityMonth[]
  weeks: number
  totalReviews: number
  activeDays: number
  longestStreak: number
  currentStreak: number
  bestDay: number
}

export const WEEKS = 53
const DAY = 24 * 3600 * 1000
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']

export function isoDay(d: Date): string {
  const m = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  return `${d.getFullYear()}-${m}-${day}`
}

function level(reviews: number): ActivityCell['level'] {
  if (reviews <= 0) return 0
  if (reviews <= 4) return 1
  if (reviews <= 10) return 2
  if (reviews <= 18) return 3
  if (reviews <= 28) return 4
  return 5
}

function streakEndingAt(byDay: Map<string, DayHistory>, from: Date): number {
  let n = 0
  const d = new Date(from)
  while ((byDay.get(isoDay(d))?.reviews ?? 0) > 0) { n += 1; d.setTime(d.getTime() - DAY) }
  return n
}

export function buildActivityYear(rows: DayHistory[], today = new Date(), weeks = WEEKS, windowDays = weeks * 7): ActivityYear {
  const byDay = new Map(rows.map((r) => [r.day, r]))
  const todayKey = isoDay(today)
  const first = new Date(today.getFullYear(), today.getMonth(), today.getDate() - (windowDays - 1))
  const firstKey = isoDay(first)
  const start = new Date(today.getFullYear(), today.getMonth(), today.getDate())
  start.setDate(start.getDate() - ((weeks - 1) * 7 + today.getDay()))

  const cells: ActivityCell[] = []
  const months: ActivityMonth[] = []
  let lastMonth = -1
  let totalReviews = 0
  let activeDays = 0
  let bestDay = 0
  let run = 0
  let longestStreak = 0

  for (let i = 0; i < weeks * 7; i++) {
    const d = new Date(start.getFullYear(), start.getMonth(), start.getDate() + i)
    const day = isoDay(d)
    const isFuture = day > todayKey || day < firstKey
    const row = isFuture ? undefined : byDay.get(day)
    const reviews = row?.reviews ?? 0
    cells.push({ day, reviews, marked: row?.marked ?? 0, correct: row?.correct ?? 0, level: level(reviews), isToday: day === todayKey, isFuture })
    if (!isFuture) {
      totalReviews += reviews
      if (reviews > 0) { activeDays += 1; run += 1; longestStreak = Math.max(longestStreak, run) } else run = 0
      bestDay = Math.max(bestDay, reviews)
    }
    if (d.getDay() === 0 && d.getMonth() !== lastMonth && i > 0) {
      lastMonth = d.getMonth()
      months.push({ name: MONTHS[d.getMonth()] ?? '', column: Math.floor(i / 7) + 1 })
    }
  }
  if (months[0] && months[0].column < 3) months.shift()

  const yesterday = new Date(today.getTime() - DAY)
  const currentStreak = (byDay.get(todayKey)?.reviews ?? 0) > 0 ? streakEndingAt(byDay, today) : streakEndingAt(byDay, yesterday)

  return { cells, months, weeks, totalReviews, activeDays, longestStreak, currentStreak, bestDay }
}
