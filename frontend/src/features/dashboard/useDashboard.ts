import { useMemo } from 'react'

import { useCourseOverview, useCourses, useForecast, useHistory, useLibraryState, useMastery, useQueue, useStreak, useSummary } from '@/shared/api'
import { buildActivityYear, isoDay } from '@/shared/lib/activity'
import { daysUntil } from '@/shared/lib/format'
import { dailyMinutes, dayMinutes, pace, recallTrend, secondsPerItem, studyTime } from '@/shared/lib/study'
import type { QueueEntry } from '@/shared/types'

import { dashboardMode, type DashboardMode } from './mode'

export type Density = 'overdue' | 'today' | 'later'
export type QueueStatus = 'new' | 'due' | 'overdue'

export interface QueueRow {
  id: string
  topicId: string
  topic: string
  kind: string
  status: QueueStatus
  daysLate: number
  recall: number | null
}

const KIND: Record<string, string> = { card: 'CARD', cloze: 'CLOZ', mcq: 'SBA', case: 'CASE', recall: 'RECL' }
const DAY = 24 * 3600 * 1000
const YEAR_DAYS = 365
const FORECAST_DAYS = 7

export interface LastSession {
  when: 'today' | 'yesterday' | string
  reviews: number
  accuracy: number | null
  minutes: number
}

function lastSession(rows: { day: string; reviews: number; correct: number; marked: number; seconds: number }[], now = new Date()): LastSession | null {
  const last = rows.filter((r) => r.reviews > 0).sort((a, b) => (a.day < b.day ? 1 : -1))[0]
  if (!last) return null
  const today = isoDay(now)
  const yesterday = isoDay(new Date(now.getTime() - DAY))
  return {
    when: last.day === today ? 'today' : last.day === yesterday ? 'yesterday' : last.day,
    reviews: last.reviews,
    accuracy: last.marked ? Math.round((last.correct / last.marked) * 100) : null,
    minutes: Math.round(dayMinutes(last)),
  }
}

export interface WeakTopic { id: string; name: string; pct: number }

export function density(e: Pick<QueueEntry, 'isNew' | 'due'>, now = Date.now()): Density {
  if (e.isNew) return 'later'
  const due = e.due ? new Date(e.due).getTime() : 0
  return now - due > DAY ? 'overdue' : 'today'
}

export function daysLate(due: string | null, now = Date.now()) {
  if (!due) return 0
  return Math.max(0, Math.floor((now - new Date(due).getTime()) / DAY))
}

function toRow(e: QueueEntry, topic: string): QueueRow {
  const d = density(e)
  return {
    id: e.itemId,
    topicId: e.topicId,
    topic,
    kind: KIND[e.type] ?? e.type,
    status: e.isNew ? 'new' : d === 'overdue' ? 'overdue' : 'due',
    daysLate: e.isNew ? 0 : daysLate(e.due),
    recall: e.recall ?? null,
  }
}

export { minutesFor, pace, recallTrend, secondsPerItem, studyTime, type RecallTrend } from '@/shared/lib/study'

export interface CourseMomentumRow {
  id: string
  name: string
  pct: number
}

export interface NextExam {
  courseId: string
  name: string
  on: string
  days: number
  mastery: number | null
  unseen: number
}

function nextExam(courses: { id: string; name: string; examOn: string | null }[], overview: { courseId: string; itemCount: number; seenCount: number; mastery: number }[], now = new Date()): NextExam | null {
  const soonest = courses
    .filter((c): c is typeof c & { examOn: string } => !!c.examOn && daysUntil(c.examOn, now) >= 0)
    .sort((a, b) => a.examOn.localeCompare(b.examOn))[0]
  if (!soonest) return null
  const days = daysUntil(soonest.examOn, now)
  const o = overview.find((x) => x.courseId === soonest.id)
  return { courseId: soonest.id, name: soonest.name, on: soonest.examOn, days, mastery: o ? Math.round(o.mastery * 100) : null, unseen: o ? Math.max(0, o.itemCount - o.seenCount) : 0 }
}

export function useDashboard() {
  const { topicName } = useLibraryState()
  const summary = useSummary()
  const history = useHistory(YEAR_DAYS)
  const rows = useMemo(() => history.data ?? [], [history.data])
  const fullYear = useMemo(() => buildActivityYear(rows), [rows])
  const totalItems = summary.data?.totalItems ?? 0
  const mode: DashboardMode | null = summary.isSuccess && history.isSuccess ? dashboardMode(totalItems, fullYear.totalReviews, fullYear.activeDays) : null

  const withContent = mode === 'early' || mode === 'full'
  const queue = useQueue(withContent, 24)
  const backlog = useQueue(withContent, 50, undefined, true)
  const forecast = useForecast(FORECAST_DAYS, withContent)
  const streakQ = useStreak(withContent)
  const courses = useCourses()
  const mastery = useMastery(withContent)
  const courseList = useMemo(() => (courses.data ?? []).filter((c) => c.itemCount > 0), [courses.data])
  const overview = useCourseOverview(mode === 'full' && courseList.length > 0)
  const s = summary.data
  const dueNow = forecast.data?.[0]?.due ?? s?.dueCount ?? 0
  const fresh = s?.newCount ?? 0
  const overdueCount = Math.min(dueNow, (backlog.data ?? []).length)
  const counts = { overdue: overdueCount, due: dueNow - overdueCount, new: fresh }

  const momentum: CourseMomentumRow[] = courseList.flatMap((c) => {
    const o = (overview.data ?? []).find((x) => x.courseId === c.id)
    return o ? [{ id: c.id, name: c.name, pct: Math.round(o.mastery * 100) }] : []
  })

  return {
    mode,
    total: dueNow + fresh,
    dueNow,
    fresh,
    counts,
    streak: streakQ.data ?? null,
    doneToday: s?.reviewedToday ?? 0,
    rows: (queue.data ?? []).map((e) => toRow(e, topicName.get(e.topicId) ?? '')),
    forecastLoaded: forecast.isSuccess,
    forecast: forecast.data ?? [],
    overdue: (backlog.data ?? []).map((e) => ({ id: e.itemId, topic: topicName.get(e.topicId) ?? '', due: e.due ?? '' })),
    last: lastSession(rows),
    perItem: secondsPerItem(rows),
    measured: rows.some((r) => r.seconds > 0),
    time: studyTime(rows),
    week: dailyMinutes(rows),
    recall: recallTrend(rows),
    pace: pace(forecast.data ?? [], rows),
    courses: momentum,
    weakest: (mastery.data ?? [])
      .filter((m) => m.itemCount > 0 && topicName.has(m.topicId))
      .sort((a, b) => a.mastery - b.mastery)
      .slice(0, 3)
      .map((m): WeakTopic => ({ id: m.topicId, name: topicName.get(m.topicId) ?? '', pct: Math.round(m.mastery * 100) })),
    exam: nextExam(courses.data ?? [], overview.data ?? []),
    hasCourses: (courses.data ?? []).length > 0,
  }
}
