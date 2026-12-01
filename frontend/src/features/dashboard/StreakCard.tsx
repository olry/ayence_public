import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { dayLabel } from '@/shared/lib/format'
import { Button, IconArrowRight, Widget } from '@/shared/ui'
import type { Streak } from '@/shared/types'

import { COPY } from './copy'

const DAY = 24 * 3600 * 1000

export function StreakCard({ streak }: { streak: Streak }) {
  const t = useCopy(COPY)
  const date = (day: string, opts: Intl.DateTimeFormatOptions) => dayLabel(day, t.locale, opts)
  const recentCover = streak.lastCovered && Date.now() - new Date(`${streak.lastCovered}T12:00:00`).getTime() < 7 * DAY

  const todayLine = streak.paused
    ? t.streakPaused(date(streak.pausedUntil!, { day: 'numeric', month: 'short' }))
    : streak.keptToday
      ? t.keptToday
      : streak.dueLeftToday > 0
        ? t.toKeep(streak.dueLeftToday)
        : t.nothingDueHolds

  const pct = Math.min(100, Math.round((streak.keptThisWeek / streak.weeklyTarget) * 100))

  return (
    <Widget
      title={t.streakTitle}
      aside={streak.best > streak.days ? t.best(streak.best) : undefined}
      footer={<><span>{t.streakRule}</span><Button variant="text" to="/settings?tab=study">{t.streakChange}<IconArrowRight size={11} /></Button></>}
    >
      <div className="exam-now num">
        {streak.days > 0 ? (
          <>
            <span className="exam-n plain">{streak.days}</span>
            <span className="exam-l">{t.daysWord(streak.days)}</span>
          </>
        ) : (
          <span className="streak-start">{t.startToday}</span>
        )}
      </div>
      <p className={cx('streak-today', streak.keptToday && 'kept')}>{todayLine}</p>

      <div className="streak-week num">
        <div className="streak-week-head">
          <span>{t.weekOf(streak.keptThisWeek, streak.weeklyTarget)}</span>
          {streak.restDaysLeft > 0 && <span className="muted">{t.restLeft(streak.restDaysLeft)}</span>}
        </div>
        {pct > 0 && <div className="streak-track" aria-hidden="true"><i style={{ width: `${pct}%` }} /></div>}
      </div>

      <p className="exam-facts num">
        <span>{t.reserves(streak.reserves)}</span>
        {streak.reserves < streak.maxReserves && <span>{t.refillOn(date(streak.reserveRefillOn, { day: 'numeric', month: 'short' }))}</span>}
      </p>
      {recentCover && <p className="streak-covered num">{t.covered(date(streak.lastCovered!, { weekday: 'long' }))}</p>}
    </Widget>
  )
}
