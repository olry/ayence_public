import { useMemo, useState } from 'react'

import { learningApi, libraryApi, useCourseItems, useCourses, useCourseTopics, useExams, useMastery, useSubmitExam } from '@/shared/api'
import { daysUntil } from '@/shared/lib/format'
import type { Course, ExamResult, StudyItem } from '@/shared/types'

import { blocksFor, DEFAULT_BLOCK, minutesFor } from './blocks'
import { isRight } from './scoring'

export interface Running {
  id: string
  items: StudyItem[]
  picks: Map<string, Set<number>>
  i: number
  deadline: number
}

export interface Marked {
  res: ExamResult
  wrong: StudyItem[]
  picks: Map<string, Set<number>>
}

interface BlueprintRow {
  topicId: string
  name: string
  items: number
  pct: number
}

function nearestExam(courses: Course[]): Course | undefined {
  const dated = courses.filter((c) => c.examOn && daysUntil(c.examOn) >= 0)
  dated.sort((a, b) => a.examOn!.localeCompare(b.examOn!))
  return dated[0] ?? courses.find((c) => c.itemCount > 0) ?? courses[0]
}

export function useExam(courseId: string | null) {
  const courses = useCourses()
  const list = useMemo(() => courses.data ?? [], [courses.data])
  const course = list.find((c) => c.id === courseId) ?? nearestExam(list)
  const items = useCourseItems(course?.id)
  const mcq = (items.data ?? []).filter((it) => it.type === 'mcq').length
  const blocks = blocksFor(mcq)
  const live = blocks.length > 0
  const history = useExams(!!course, course?.id)
  const topics = useCourseTopics(course?.id)
  const mastery = useMastery(!!course, course?.id)
  const submit = useSubmitExam()

  const [chosen, setSelected] = useState(DEFAULT_BLOCK)
  const selected = Math.max(0, Math.min(chosen, blocks.length - 1))
  const [run, setRun] = useState<Running | null>(null)
  const [result, setResult] = useState<Marked | null>(null)
  const [error, setError] = useState<'start' | 'submit' | null>(null)
  const [starting, setStarting] = useState(false)

  const examDays = course?.examOn ? daysUntil(course.examOn) : null

  const blueprint: BlueprintRow[] = (mastery.data ?? [])
    .map((m) => ({ topicId: m.topicId, name: (topics.data ?? []).find((t) => t.id === m.topicId)?.name ?? '', items: m.itemCount, pct: Math.round(m.mastery * 100) }))
    .sort((a, b) => b.items - a.items)
  const weight = blueprint.reduce((a, r) => a + r.items, 0)
  const readiness = weight ? Math.round(blueprint.reduce((a, r) => a + r.pct * r.items, 0) / weight) : 0

  const attempts = (history.data ?? []).slice().sort((a, b) => a.startedAt.localeCompare(b.startedAt))
  const pctOf = (e: ExamResult) => Math.round((e.score / e.questions) * 100)
  const first = attempts[0]
  const latest = attempts[attempts.length - 1]
  const delta = first && latest && attempts.length > 1 ? pctOf(latest) - pctOf(first) : null

  async function begin() {
    const block = blocks[selected]
    if (!course || !block) return
    setError(null); setStarting(true)
    try {
      const started = await learningApi.startExam(course.id, block.n)
      const picked = await Promise.all(started.itemIds.map((id) => libraryApi.item(id)))
      setRun({ id: started.id, items: picked, picks: new Map(), i: 0, deadline: Date.now() + minutesFor(picked.length) * 60_000 })
    } catch {
      setError('start')
    } finally {
      setStarting(false)
    }
  }

  async function finish(r: Running) {
    const answers = r.items.map((it) => ({ itemId: it.id, correct: isRight(it, r.picks.get(it.id) ?? new Set()) }))
    try {
      const res = await submit.mutateAsync({ id: r.id, answers })
      setResult({ res, wrong: r.items.filter((it) => !isRight(it, r.picks.get(it.id) ?? new Set())), picks: r.picks })
      setRun(null)
    } catch {
      setError('submit')
    }
  }

  return {
    courses: list,
    course,
    live,
    blocks,
    examDays,
    blueprint,
    readiness,
    delta,
    attempts: attempts.slice().reverse().slice(0, 6),
    selected, setSelected,
    run, setRun,
    result, clearResult: () => setResult(null),
    error,
    starting,
    begin,
    finish,
  }
}
