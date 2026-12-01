import { useMemo } from 'react'

import { useCourseOverview, useCourses, useHistory, useLearningSettings, useLibraryState, useMastery, useSummary } from '@/shared/api'
import { buildActivityYear } from '@/shared/lib/activity'
import { recallTrend, studyTime, weeklyMinutes } from '@/shared/lib/study'

const YEAR = 365
export const WEEKS_SHOWN = 8

export function useStats() {
  const { live, topicName } = useLibraryState()
  const summary = useSummary(live)
  const history = useHistory(YEAR, live)
  const mastery = useMastery(live)
  const settings = useLearningSettings(live)
  const courses = useCourses()
  const courseList = useMemo(() => (courses.data ?? []).filter((c) => c.itemCount > 0), [courses.data])
  const overview = useCourseOverview(live && courseList.length > 0)

  const rows = useMemo(() => history.data ?? [], [history.data])
  const year = useMemo(() => buildActivityYear(rows), [rows])

  const time = studyTime(rows)
  const recall = recallTrend(rows)
  const weekly = weeklyMinutes(rows, new Date(), WEEKS_SHOWN)
  const target = (settings.data?.dailyTargetMinutes ?? 30) * 7
  const s = summary.data

  const strongest = (mastery.data ?? [])
    .filter((m) => m.seenCount > 0)
    .map((m) => ({ key: m.topicId, name: topicName.get(m.topicId) ?? '', pct: Math.round(m.mastery * 100) }))
    .sort((a, b) => b.pct - a.pct)
    .slice(0, 3)

  const onTrack = (overview.data ?? []).filter((o) => courseList.some((c) => c.id === o.courseId) && o.mastery >= 0.8).length

  return {
    live,
    hasReviews: year.totalReviews > 0,
    streak: s?.streakDays ?? year.currentStreak,
    recallNow: recall.current,
    weekMinutes: time.week,
    trend: time.trend,
    weekly,
    target,
    strongest,
    longestStreak: Math.max(s?.longestStreakDays ?? 0, year.longestStreak),
    totalReviews: s?.totalReviews ?? year.totalReviews,
    onTrack,
    courses: courseList.length,
    stable: s?.solidItems ?? 0,
    year,
  }
}
