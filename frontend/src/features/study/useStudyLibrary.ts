import { useMemo } from 'react'

import { useCourseOverview, useCourses } from '@/shared/api'
import { feature } from '@/shared/config'
import { daysUntil } from '@/shared/lib/format'
import type { Course } from '@/shared/types'

export type CourseState = 'complete' | 'urgent' | 'focus' | 'ahead' | 'ontrack' | 'building' | 'empty'

export interface CourseRow {
  course: Course
  pct: number
  due: number
  days: number | null
  state: CourseState
}

function courseState(pct: number, days: number | null, items: number): CourseState {
  if (items === 0) return 'empty'
  if (pct >= 100) return 'complete'
  if (days !== null && days <= 14 && pct < 75) return 'urgent'
  if (days !== null && days <= 30 && pct < 70) return 'focus'
  if (days !== null && days > 45 && pct >= 70) return 'ahead'
  if (pct >= 80) return 'ontrack'
  return 'building'
}

export function addContentPath(courseId: string) {
  return feature('assistant') ? `/materials?course=${courseId}` : `/cards?course=${courseId}`
}

export function useStudyLibrary() {
  const courses = useCourses()
  const list = useMemo(() => courses.data ?? [], [courses.data])
  const overview = useCourseOverview(list.length > 0)

  const rows: CourseRow[] = list.map((course) => {
    const o = (overview.data ?? []).find((x) => x.courseId === course.id)
    const pct = o ? Math.round(o.mastery * 100) : 0
    const days = course.examOn ? daysUntil(course.examOn) : null
    return { course, pct, due: o?.dueCount ?? 0, days, state: courseState(pct, days, course.itemCount) }
  })
  rows.sort((a, b) => (a.days ?? 9999) - (b.days ?? 9999))

  const upcoming = rows.filter((r) => r.days !== null && r.days >= 0)
  return {
    isLoading: courses.isLoading,
    rows,
    attention: rows.filter((r) => r.state === 'urgent' || r.state === 'focus').length,
    nextExamDays: upcoming.length ? upcoming[0]!.days : null,
  }
}
