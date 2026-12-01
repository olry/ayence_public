import { useEffect, useRef, useState } from 'react'

import { useIntervals } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { intervalLabel } from '@/shared/lib/format'
import { useHotkeys } from '@/shared/lib/useHotkeys'
import type { Grade } from '@/shared/types'

import { COPY } from './copy'

const ALL: Grade[] = [1, 2, 3, 4]
const ACK_MS = 170

interface Props {
  itemId: string
  only?: Grade[]
  onGrade: (grade: Grade) => void
}

export function GradeBar({ itemId, only, onGrade }: Props) {
  const t = useCopy(COPY)
  const { data } = useIntervals(itemId)
  const grades = only ?? ALL
  const intervals: Record<Grade, number | undefined> = { 1: data?.again, 2: data?.hard, 3: data?.good, 4: data?.easy }
  const [chosen, setChosen] = useState<Grade | null>(null)
  const timer = useRef<number | undefined>(undefined)
  useEffect(() => () => window.clearTimeout(timer.current), [])

  function choose(g: Grade) {
    if (chosen !== null) return
    setChosen(g)
    timer.current = window.setTimeout(() => onGrade(g), ACK_MS)
  }

  useHotkeys((e) => {
    const g = Number(e.key) as Grade
    if (g >= 1 && g <= 4 && grades.includes(g)) { choose(g); e.preventDefault() }
  })

  return (
    <div className="grades reveal-in" role="group" aria-label={t.views.gradeLabel} style={{ gridTemplateColumns: `repeat(${grades.length}, minmax(0, 1fr))` }}>
      {grades.map((g) => (
        <button key={g} type="button" className={cx('grade', chosen === g && 'chosen', chosen !== null && chosen !== g && 'faded')} data-grade={g} disabled={chosen !== null} onClick={() => choose(g)}>
          <span className="grade-name">{t.views.grades[g]}</span>
          <span className="iv">{intervals[g] !== undefined ? intervalLabel(intervals[g]) : '…'}</span>
          <kbd aria-hidden="true">{g}</kbd>
        </button>
      ))}
    </div>
  )
}
