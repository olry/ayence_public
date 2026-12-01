import { useState } from 'react'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { dayLabel } from '@/shared/lib/format'
import type { DayForecast } from '@/shared/types'

import { COPY } from './copy'

const BAR_MAX = 44

export function ForecastStrip({ days }: { days: DayForecast[] }) {
  const t = useCopy(COPY)
  const [hover, setHover] = useState<string | null>(null)
  const peak = Math.max(1, ...days.map((d) => d.due))
  const total = days.reduce((a, d) => a + d.due, 0)
  if (total === 0) return <p className="muted small">{t.forecastEmpty}</p>
  const tallest = days.find((d) => d.due === peak)?.day
  return (
    <div className={cx('forecast', hover && 'has-hover')} role="img" aria-label={t.forecastLabel(total)} onMouseLeave={() => setHover(null)}>
      {days.map((d, i) => {
        const shown = d.due > 0 && (hover ? hover === d.day : d.day === tallest)
        return (
          <div key={d.day} className={cx('forecast-day', i === 0 && 'today', hover === d.day && 'hover')} onMouseEnter={() => setHover(d.day)}>
            <span className={cx('n num', !shown && 'quiet')}>{d.due}</span>
            {d.due > 0 && <i style={{ height: `${Math.max(4, Math.round((d.due / peak) * BAR_MAX))}px` }} />}
            <span className="d">{i === 0 ? t.forecastToday : dayLabel(d.day, t.locale, { weekday: 'short' })}</span>
          </div>
        )
      })}
    </div>
  )
}
