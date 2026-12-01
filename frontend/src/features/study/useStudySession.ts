import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState } from 'react'

import { keys, learningApi, libraryApi, useItem } from '@/shared/api'
import { errorText } from '@/shared/lib/format'
import type { Grade, QueueEntry, Topic } from '@/shared/types'

export type Phase = 'loading' | 'empty' | 'running' | 'done' | 'error'

export interface SessionScope {
  overdue?: boolean
  item?: string | null
  course?: string | null
  topic?: string | null
  dueOnly?: boolean
  state?: string | null
}

export interface SessionTally {
  reviewed: number
  marked: number
  correct: number
  again: number
  seconds: number
  topics: Map<string, number>
}

const EMPTY: SessionTally = { reviewed: 0, marked: 0, correct: 0, again: 0, seconds: 0, topics: new Map() }

async function putFirst(queue: QueueEntry[], itemId: string): Promise<QueueEntry[]> {
  const i = queue.findIndex((e) => e.itemId === itemId)
  if (i >= 0) return [queue[i]!, ...queue.slice(0, i), ...queue.slice(i + 1)]
  try {
    const it = await libraryApi.item(itemId)
    return [{ itemId: it.id, courseId: it.courseId, topicId: it.topicId, type: it.type, stem: '', isNew: false, due: null, recall: null }, ...queue]
  } catch {
    return queue
  }
}

export function useStudySession(limit = 50, scope: SessionScope = {}) {
  const { overdue = false, item: first = null, course = null, topic = null, dueOnly = false, state = null } = scope
  const qc = useQueryClient()
  const [phase, setPhase] = useState<Phase>('loading')
  const [queue, setQueue] = useState<QueueEntry[]>([])
  const [topics, setTopics] = useState<Topic[]>([])
  const [index, setIndex] = useState(0)
  const [tally, setTally] = useState<SessionTally>(EMPTY)
  const [reviewError, setReviewError] = useState<string | null>(null)
  const shownAt = useRef(Date.now())

  const load = useCallback(async () => {
    setPhase('loading')
    try {
      const [q, t] = await Promise.all([learningApi.queue(course ?? undefined, limit, overdue, topic ?? undefined, dueOnly ? false : undefined, state ?? undefined), libraryApi.topics()])
      const ordered = first ? await putFirst(q, first) : q
      setQueue(ordered); setTopics(t); setIndex(0); setTally({ ...EMPTY, topics: new Map() }); setReviewError(null)
      setPhase(ordered.length ? 'running' : 'empty')
    } catch {
      setPhase('error')
    }
  }, [limit, overdue, first, course, topic, dueOnly, state])

  useEffect(() => { void load() }, [load])

  const entry = queue[index]
  const item = useItem(phase === 'running' ? entry?.itemId : undefined)
  useEffect(() => { if (item.isError) setPhase('error') }, [item.isError])
  const shownId = item.data?.id
  useEffect(() => { shownAt.current = Date.now() }, [shownId])

  const grade = useCallback(async (g: Grade, correct?: boolean) => {
    if (!entry) return
    const elapsedMs = Math.max(0, Date.now() - shownAt.current)
    setReviewError(null)
    try {
      await learningApi.review(entry.itemId, g, correct, elapsedMs)
    } catch (err) {
      setReviewError(errorText(err, ''))
      return
    }
    const name = topics.find((t) => t.id === entry.topicId)?.name ?? ''
    setTally((t) => {
      const next = new Map(t.topics)
      next.set(name, (next.get(name) ?? 0) + 1)
      return {
        reviewed: t.reviewed + 1,
        marked: t.marked + (correct === undefined ? 0 : 1),
        correct: t.correct + (correct ? 1 : 0),
        again: t.again + (g === 1 ? 1 : 0),
        seconds: t.seconds + Math.round(elapsedMs / 1000),
        topics: next,
      }
    })
    if (index + 1 >= queue.length) {
      setPhase('done')
      void qc.invalidateQueries({ queryKey: keys.learning.all })
    } else {
      setIndex(index + 1)
    }
  }, [entry, index, queue.length, qc, topics])

  return {
    phase,
    reload: load,
    index,
    total: queue.length,
    entry,
    item: item.data ?? null,
    topic: topics.find((t) => t.id === entry?.topicId)?.name ?? '',
    tally,
    grade,
    reviewError,
  }
}
