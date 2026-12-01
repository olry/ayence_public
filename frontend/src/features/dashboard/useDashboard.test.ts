import { describe, expect, it } from 'vitest'

import type { DayHistory } from '@/shared/types'

import { daysLate, density, minutesFor, pace, recallTrend, secondsPerItem, studyTime } from './useDashboard'

const now = new Date(2026, 8, 7, 12)
const row = (day: string, reviews: number, extra: Partial<DayHistory> = {}): DayHistory => ({ day, reviews, correct: reviews, marked: reviews, seconds: 0, ...extra })

describe('density', () => {
  const at = Date.parse('2026-09-07T12:00:00Z')
  it('is later for new items', () => expect(density({ isNew: true, due: null }, at)).toBe('later'))
  it('is today within a day of due', () => expect(density({ isNew: false, due: '2026-09-07T02:00:00Z' }, at)).toBe('today'))
  it('is overdue after a day', () => expect(density({ isNew: false, due: '2026-09-05T12:00:00Z' }, at)).toBe('overdue'))
})

describe('daysLate', () => {
  const at = Date.parse('2026-09-07T12:00:00Z')
  it('counts whole days past due', () => expect(daysLate('2026-08-29T06:00:00Z', at)).toBe(9))
  it('is zero before due or without a date', () => {
    expect(daysLate('2026-09-09T00:00:00Z', at)).toBe(0)
    expect(daysLate(null, at)).toBe(0)
  })
})

describe('minutesFor', () => {
  it('never says zero', () => expect(minutesFor(1)).toBe(1))
  it('estimates about half a minute an item by default', () => expect(minutesFor(20)).toBe(9))
  it('uses a measured pace when given one', () => expect(minutesFor(20, 60)).toBe(20))
})

describe('secondsPerItem', () => {
  it('stays at the default until five reviews have been timed', () => {
    expect(secondsPerItem([row('2026-09-06', 4, { seconds: 400 })], now)).toBe(28)
  })
  it('averages the timed reviews of the last two weeks', () => {
    expect(secondsPerItem([row('2026-09-01', 5, { seconds: 200 }), row('2026-09-06', 5, { seconds: 300 }), row('2026-08-01', 50, { seconds: 5000 })], now)).toBe(50)
  })
})

describe('studyTime', () => {
  it('reports measured minutes, and estimates days that were not timed', () => {
    const t = studyTime([row('2026-09-07', 4, { seconds: 150 }), row('2026-09-06', 10)], now)
    expect(t.today).toBe(3)
    expect(t.average).toBe(1)
    expect(t.trend).toBeNull()
  })
  it('compares this week with the one before', () => {
    const rows = [row('2026-09-07', 1, { seconds: 600 }), row('2026-09-03', 1, { seconds: 600 }), row('2026-08-30', 1, { seconds: 300 })]
    expect(studyTime(rows, now).trend).toBe(300)
  })
})

describe('recallTrend', () => {
  it('gives weekly accuracy, oldest first, and the change since last week', () => {
    const rows = [
      row('2026-08-20', 10, { correct: 5, marked: 10 }),
      row('2026-08-30', 10, { correct: 8, marked: 10 }),
      row('2026-09-01', 10, { correct: 9, marked: 10 }),
      row('2026-09-07', 10, { correct: 10, marked: 10 }),
    ]
    const r = recallTrend(rows, now)
    expect(r.weeks).toEqual([50, 80, 95])
    expect(r.current).toBe(95)
    expect(r.delta).toBe(15)
  })
  it('has nothing to say when nothing was marked this week', () => {
    const r = recallTrend([row('2026-09-07', 5, { marked: 0, correct: 0 })], now)
    expect(r.current).toBeNull()
    expect(r.delta).toBeNull()
  })
})

describe('pace', () => {
  const week = ['2026-09-07', '2026-09-08', '2026-09-09', '2026-09-10', '2026-09-11', '2026-09-12', '2026-09-13'].map((day) => ({ day, due: 10 }))
  it('is on track when the last week kept up with what is coming', () => {
    const behind = ['2026-09-01', '2026-09-02', '2026-09-03', '2026-09-04', '2026-09-05', '2026-09-06', '2026-09-07'].map((day) => row(day, 10))
    expect(pace(week, behind, now)).toEqual({ perDay: 10, onTrack: true })
  })
  it('is heavier than usual otherwise', () => {
    expect(pace(week, [row('2026-09-06', 3)], now)).toEqual({ perDay: 10, onTrack: false })
  })
})
