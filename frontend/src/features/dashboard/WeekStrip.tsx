import { useState } from 'react'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { dayLabel } from '@/shared/lib/format'
import type { DayMinutes } from '@/shared/lib/study'

import { COPY } from './copy'

const BAR_MAX = 36

export function WeekStrip({ days }: { days: DayMinutes[] }) {
  const t = useCopy(COPY)
  const [hover, setHover] = useState<string | null>(null)
  const total = days.reduce((a, d) => a + d.minutes, 0)
  if (total === 0) return null
  const peak = Math.max(1, ...days.map((d) => d.minutes))
  const last = days[days.length - 1]!.day
  const shown = hover ?? last
  const current = days.find((d) => d.day === shown)

  return (
    <div className="week" role="img" aria-label={t.weekLabel(total)} onMouseLeave={() => setHover(null)}>
      <div className="week-head num">
        <span className="widget-title">{t.weekTitle}</span>
        <span className="week-total">{current && current.day !== last ? t.weekOn(current.minutes, dayLabel(current.day, t.locale, { weekday: 'short' })) : t.weekTotal(total)}</span>
      </div>
      <div className="week-bars">
        {days.map((d) => (
          <div key={d.day} className={cx('week-day', d.day === last && 'today', hover === d.day && 'hover')} onMouseEnter={() => setHover(d.day)}>
            {d.minutes > 0 && <i style={{ height: `${Math.max(3, Math.round((d.minutes / peak) * BAR_MAX))}px` }} />}
            <span className="d">{dayLabel(d.day, t.locale, { weekday: 'narrow' })}</span>
          </div>
        ))}
      </div>
    </div>
  )
}
