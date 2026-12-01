import { describe, expect, it } from 'vitest'

import type { DayHistory } from '@/shared/types'

import { buildActivityYear, isoDay } from './activity'

const row = (day: string, reviews: number): DayHistory => ({ day, reviews, correct: reviews, marked: reviews, seconds: 0 })
const today = new Date(2026, 8, 7)

describe('buildActivityYear', () => {
  it('lays 53 weeks out ending on the current week, with future days blank', () => {
    const y = buildActivityYear([], today)
    expect(y.cells).toHaveLength(53 * 7)
    expect(y.cells[0]!.day).toBe('2025-09-07')
    expect(y.cells.at(-1)!.day).toBe('2026-09-12')
    expect(y.cells.find((c) => c.isToday)!.day).toBe(isoDay(today))
    expect(y.cells.filter((c) => c.isFuture)).toHaveLength(5)
  })

  it('sums, counts active days and finds the longest streak', () => {
    const y = buildActivityYear([row('2026-09-01', 5), row('2026-09-02', 12), row('2026-09-03', 40), row('2026-09-06', 3), row('2026-09-07', 1)], today)
    expect(y.totalReviews).toBe(61)
    expect(y.activeDays).toBe(5)
    expect(y.longestStreak).toBe(3)
    expect(y.bestDay).toBe(40)
    expect(y.currentStreak).toBe(2)
  })

  it('keeps yesterday’s streak alive when today has no reviews yet', () => {
    const y = buildActivityYear([row('2026-09-05', 2), row('2026-09-06', 3)], today)
    expect(y.currentStreak).toBe(2)
  })

  it('levels by volume', () => {
    const y = buildActivityYear([row('2026-09-01', 2), row('2026-09-02', 8), row('2026-09-03', 15), row('2026-09-04', 25), row('2026-09-05', 40)], today)
    const lv = (d: string) => y.cells.find((c) => c.day === d)!.level
    expect([lv('2026-08-31'), lv('2026-09-01'), lv('2026-09-02'), lv('2026-09-03'), lv('2026-09-04'), lv('2026-09-05')]).toEqual([0, 1, 2, 3, 4, 5])
  })

  it('ignores rows outside the window and never counts future days', () => {
    const y = buildActivityYear([row('2020-01-01', 99), row('2026-09-10', 99)], today)
    expect(y.totalReviews).toBe(0)
  })

  it('labels months over the first Sunday inside each', () => {
    const y = buildActivityYear([], today)
    expect(y.months.map((m) => m.name)).toEqual(['Oct', 'Nov', 'Dec', 'Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep'])
    expect(y.months.every((m, i, all) => i === 0 || m.column > all[i - 1]!.column)).toBe(true)
  })
})

describe('buildActivityYear with a window', () => {
  it('blanks days before the window and counts only inside it', () => {
    const y = buildActivityYear([row('2026-08-01', 9), row('2026-08-20', 3), row('2026-08-30', 6), row('2026-09-07', 2)], today, 5, 14)
    expect(y.cells).toHaveLength(35)
    expect(y.cells[0]!.day).toBe('2026-08-09')
    expect(y.cells.find((c) => c.day === '2026-08-20')!.isFuture).toBe(true)
    expect(y.totalReviews).toBe(8)
    expect(y.activeDays).toBe(2)
  })
  it('a 30-day window on a Monday fills the five-week grid exactly', () => {
    const y = buildActivityYear([row('2026-08-09', 1)], today, 5, 30)
    expect(y.cells[0]!.isFuture).toBe(false)
    expect(y.totalReviews).toBe(1)
  })
})
