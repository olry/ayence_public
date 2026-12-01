import type { DayForecast, DayHistory } from '@/shared/types'

import { isoDay } from './activity'

const DAY = 24 * 3600 * 1000

function daysAgo(now: Date, n: number) {
  return isoDay(new Date(now.getTime() - n * DAY))
}

function byWeek(rows: DayHistory[], now: Date, weeks: number): DayHistory[][] {
  const by = new Map(rows.map((r) => [r.day, r]))
  return Array.from({ length: weeks }, (_, i) => {
    const w = weeks - 1 - i
    return Array.from({ length: 7 }, (_, d) => by.get(daysAgo(now, w * 7 + d))).filter((r) => r !== undefined)
  })
}

const DEFAULT_SECONDS_PER_ITEM = 28

export function dayMinutes(d: Pick<DayHistory, 'reviews' | 'seconds'>, perItem = DEFAULT_SECONDS_PER_ITEM) {
  return (d.seconds > 0 ? d.seconds : d.reviews * perItem) / 60
}

function sumMinutes(rows: DayHistory[]) {
  return rows.reduce((a, r) => a + dayMinutes(r), 0)
}

export function secondsPerItem(rows: DayHistory[], now = new Date(), days = 14) {
  const from = daysAgo(now, days - 1)
  const timed = rows.filter((r) => r.day >= from && r.seconds > 0)
  const reviews = timed.reduce((a, r) => a + r.reviews, 0)
  if (reviews < 5) return DEFAULT_SECONDS_PER_ITEM
  return Math.round(timed.reduce((a, r) => a + r.seconds, 0) / reviews)
}

export function minutesFor(count: number, perItem = DEFAULT_SECONDS_PER_ITEM) {
  return Math.max(1, Math.round((count * perItem) / 60))
}

interface StudyTime {
  today: number
  average: number
  week: number
  trend: number | null
}

export function studyTime(rows: DayHistory[], now = new Date()): StudyTime {
  const today = new Map(rows.map((r) => [r.day, r])).get(daysAgo(now, 0))
  const [previous = 0, week = 0] = byWeek(rows, now, 2).map(sumMinutes)
  return {
    today: Math.round(today ? dayMinutes(today) : 0),
    average: Math.round(week / 7),
    week: Math.round(week),
    trend: previous > 0 ? Math.round(((week - previous) / previous) * 100) : null,
  }
}

export interface DayMinutes { day: string; minutes: number }

export function dailyMinutes(rows: DayHistory[], now = new Date(), days = 7): DayMinutes[] {
  const by = new Map(rows.map((r) => [r.day, r]))
  return Array.from({ length: days }, (_, i) => {
    const day = daysAgo(now, days - 1 - i)
    const r = by.get(day)
    return { day, minutes: r ? Math.round(dayMinutes(r)) : 0 }
  })
}

export function weeklyMinutes(rows: DayHistory[], now = new Date(), weeks = 8): number[] {
  return byWeek(rows, now, weeks).map((week) => Math.round(sumMinutes(week)))
}

export interface RecallTrend {
  weeks: number[]
  current: number | null
  delta: number | null
}

export function recallTrend(rows: DayHistory[], now = new Date(), weeks = 10): RecallTrend {
  const points = byWeek(rows, now, weeks).map((week) => {
    const marked = week.reduce((a, r) => a + r.marked, 0)
    const correct = week.reduce((a, r) => a + r.correct, 0)
    return marked > 0 ? Math.round((correct / marked) * 100) : null
  })
  const current = points[points.length - 1] ?? null
  const previous = points[points.length - 2] ?? null
  return {
    weeks: points.filter((p): p is number => p !== null),
    current,
    delta: current !== null && previous !== null ? current - previous : null,
  }
}

interface Pace {
  perDay: number
  onTrack: boolean
}

export function pace(forecast: DayForecast[], rows: DayHistory[], now = new Date()): Pace {
  const ahead = forecast.reduce((a, d) => a + d.due, 0) / Math.max(1, forecast.length)
  const by = new Map(rows.map((r) => [r.day, r.reviews]))
  let behind = 0
  for (let i = 0; i < 7; i++) behind += by.get(daysAgo(now, i)) ?? 0
  return { perDay: Math.round(ahead), onTrack: behind / 7 >= ahead }
}
