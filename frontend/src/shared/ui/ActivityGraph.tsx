import { useRef, useState, type MouseEvent } from 'react'

import { defineCopy, useCopy, useLang } from '@/shared/i18n'
import type { ActivityCell, ActivityYear } from '@/shared/lib/activity'
import { cx } from '@/shared/lib/cx'
import { dayLabel } from '@/shared/lib/format'

interface Props {
  year: ActivityYear
  label: string
  caption?: string
  className?: string
}

const LEVELS = [0, 1, 2, 3, 4, 5]

const COPY = defineCopy({
  en: {
    none: 'No reviews',
    some: (n: number, date: string) => `${n} ${n === 1 ? 'review' : 'reviews'} on ${date}`,
    marked: (correct: number, marked: number) => `${correct} of ${marked} correct`,
    less: 'less', more: 'more',
    locale: 'en-GB',
  },
  fr: {
    none: 'Aucune révision',
    some: (n: number, date: string) => `${n} révision${n > 1 ? 's' : ''} le ${date}`,
    marked: (correct: number, marked: number) => `${correct} sur ${marked} correct${correct > 1 ? 's' : ''}`,
    less: 'moins', more: 'plus',
    locale: 'fr-FR',
  },
})

interface Tip { cell: ActivityCell; x: number; y: number }

export function ActivityGraph({ year, label, caption, className }: Props) {
  const t = useCopy(COPY)
  const { lang } = useLang()
  const root = useRef<HTMLDivElement>(null)
  const [tip, setTip] = useState<Tip | null>(null)

  const cells = new Map(year.cells.map((c) => [c.day, c]))
  const columns = `repeat(${year.weeks}, minmax(0, 20px))`
  const date = (day: string) => dayLabel(day, t.locale, { weekday: 'long', day: 'numeric', month: 'short' })

  function onOver(e: MouseEvent<HTMLDivElement>) {
    const target = e.target as HTMLElement
    const day = target.dataset.day
    const cell = day ? cells.get(day) : undefined
    if (!cell || cell.isFuture) { setTip(null); return }
    const box = root.current!.getBoundingClientRect()
    setTip({ cell, x: e.clientX - box.left, y: e.clientY - box.top })
  }

  return (
    <div className={cx('ag', className)} ref={root} lang={lang}>
      <div className="ag-grid" role="img" aria-label={label} style={{ gridTemplateColumns: columns }} onMouseOver={onOver} onMouseLeave={() => setTip(null)}>
        {year.cells.map((c) => (
          <i key={c.day} data-day={c.day} className={cx(`l${c.level}`, c.isToday && 'today', c.isFuture && 'future', tip?.cell.day === c.day && 'hover')} />
        ))}
      </div>
      <div className="ag-months" style={{ gridTemplateColumns: columns }} aria-hidden="true">
        {year.months.map((m) => (
          <span key={`${m.name}-${m.column}`} style={{ gridColumn: `${m.column} / span 4` }}>{m.name}</span>
        ))}
      </div>
      <div className="ag-legend" aria-hidden="true">
        {caption && <span className="ag-caption">{caption}</span>}
        <span>{t.less}</span>
        {LEVELS.map((l) => <i key={l} className={`l${l}`} />)}
        <span>{t.more}</span>
      </div>
      {tip && (
        <div className="ag-tip" role="tooltip" style={{ left: tip.x, top: tip.y }}>
          {tip.cell.reviews === 0 ? (
            <>
              {date(tip.cell.day)}
              <span>{t.none}</span>
            </>
          ) : (
            <>
              {t.some(tip.cell.reviews, date(tip.cell.day))}
              {tip.cell.marked > 0 && <span>{t.marked(tip.cell.correct, tip.cell.marked)}</span>}
            </>
          )}
        </div>
      )}
    </div>
  )
}
