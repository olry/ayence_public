import { useMemo } from 'react'

import { useAddCards, useCourseItems, useCourses, useCourseTopics, useDeleteItem, useUpdateItem, type NewCard } from '@/shared/api'
import type { ItemPatch, StudyItem, Topic } from '@/shared/types'

function slugify(name: string) {
  const s = name.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '')
  return s || 'general'
}

export function parseMany(text: string): { cards: NewCard[]; rejected: string[] } {
  const cards: NewCard[] = []
  const rejected: string[] = []
  for (const line of text.split(/\r?\n/)) {
    if (!line.trim()) continue
    const cut = line.includes('\t') ? line.indexOf('\t') : line.indexOf(';')
    const front = cut < 0 ? '' : line.slice(0, cut).trim()
    const back = cut < 0 ? '' : line.slice(cut + 1).trim()
    if (front && back) cards.push({ front, back })
    else rejected.push(line)
  }
  return { cards, rejected }
}

export function findTopic(topics: Topic[], name: string): Topic | undefined {
  const key = name.trim().replace(/\s+/g, ' ').toLowerCase()
  const slug = slugify(name)
  return topics.find((t) => t.name.trim().replace(/\s+/g, ' ').toLowerCase() === key) ?? topics.find((t) => t.slug === slug)
}

interface TopicGroup { topic: Topic | null; name: string; items: StudyItem[] }

export function useCards(courseId: string | null) {
  const courses = useCourses()
  const list = useMemo(() => courses.data ?? [], [courses.data])
  const course = list.find((c) => c.id === courseId) ?? list[0]
  const topics = useCourseTopics(course?.id)
  const items = useCourseItems(course?.id)
  const add = useAddCards()
  const update = useUpdateItem()
  const remove = useDeleteItem()

  const groups: TopicGroup[] = useMemo(() => {
    const byTopic = new Map<string, StudyItem[]>()
    for (const it of items.data ?? []) byTopic.set(it.topicId, [...(byTopic.get(it.topicId) ?? []), it])
    const known = (topics.data ?? []).map((t) => ({ topic: t, name: t.name, items: byTopic.get(t.id) ?? [] }))
    const orphans = [...byTopic.entries()].filter(([id]) => !(topics.data ?? []).some((t) => t.id === id)).map(([, its]) => ({ topic: null, name: its[0]?.topic ?? '', items: its }))
    return [...known, ...orphans].filter((g) => g.items.length > 0)
  }, [items.data, topics.data])

  return {
    courses: list,
    coursesLoaded: courses.isSuccess,
    course,
    topics: topics.data ?? [],
    groups,
    total: items.data?.length ?? 0,
    itemsLoaded: items.isSuccess,
    adding: add.isPending,
    saving: update.isPending || remove.isPending,
    update: (itemId: string, patch: ItemPatch) => update.mutateAsync({ itemId, patch }),
    remove: (itemId: string) => remove.mutateAsync(itemId),
    add: (topicName: string, cards: NewCard[], source: string) => {
      if (!course) return Promise.reject(new Error('no course'))
      const existing = findTopic(topics.data ?? [], topicName)
      const topic = existing ? { slug: existing.slug, name: existing.name, isNew: false } : { slug: slugify(topicName), name: topicName.trim(), isNew: true }
      return add.mutateAsync({ courseId: course.id, topic, cards, source })
    },
  }
}
