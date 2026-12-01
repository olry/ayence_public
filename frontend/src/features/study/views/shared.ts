import { useState } from 'react'

import { useHotkeys } from '@/shared/lib/useHotkeys'
import type { Grade, StudyItem } from '@/shared/types'

export interface ViewProps {
  item: StudyItem
  onDone: (grade: Grade, correct?: boolean) => void
}

export function useReveal() {
  const [revealed, setRevealed] = useState(false)
  const reveal = () => setRevealed(true)
  useHotkeys((e) => {
    if (e.key === ' ' || e.key === 'Enter') { reveal(); e.preventDefault() }
  }, !revealed)
  return [revealed, reveal] as const
}
