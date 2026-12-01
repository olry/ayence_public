import type { StudyItem } from '@/shared/types'

export function isRight(item: StudyItem, picked: Set<number>): boolean {
  const correct = new Set((item.payload.options ?? []).flatMap((o, n) => (o.correct ? [n] : [])))
  return correct.size === picked.size && [...picked].every((n) => correct.has(n))
}
