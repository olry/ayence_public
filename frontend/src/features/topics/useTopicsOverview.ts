import { useCourses, useLibraryState, useMastery } from '@/shared/api'
import { daysUntil } from '@/shared/lib/format'
import { SAMPLE_MASTERY } from '@/shared/sample/content'

interface TopicRow {
  key: string
  name: string
  pct: number
  items: number
  due: number
  lastReviewedAt: string | null
  courseName: string
  examDays: number | null
}

export function useTopicsOverview() {
  const { live, topics } = useLibraryState()
  const mastery = useMastery(live)
  const courses = useCourses()

  const rows: TopicRow[] = live
    ? topics.map((t) => {
        const m = (mastery.data ?? []).find((x) => x.topicId === t.id)
        const course = (courses.data ?? []).find((c) => c.id === t.courseId)
        return {
          key: t.id, name: t.name, pct: Math.round((m?.mastery ?? 0) * 100), items: t.itemCount, due: m?.dueCount ?? 0,
          lastReviewedAt: m?.lastReviewedAt ?? null, courseName: course?.name ?? '',
          examDays: course?.examOn ? daysUntil(course.examOn) : null,
        }
      })
    : SAMPLE_MASTERY.map((m) => ({ key: m.topic, name: m.topic, pct: Math.round(m.mastery * 100), items: m.items, due: 0, lastReviewedAt: null, courseName: '', examDays: null }))

  return { live, rows: [...rows].sort((a, b) => a.pct - b.pct) }
}
