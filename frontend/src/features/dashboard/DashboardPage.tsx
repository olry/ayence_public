import type { ReactNode } from 'react'

import { feature } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { dayLabel } from '@/shared/lib/format'
import { Button, IconArrowRight, Widget } from '@/shared/ui'

import { COPY } from './copy'
import { CourseMomentum } from './CourseMomentum'
import './dashboard.css'
import { ExamCountdown } from './ExamCountdown'
import { FirstCards } from './FirstCards'
import { FirstUpload } from './FirstUpload'
import { ForecastStrip } from './ForecastStrip'
import { LastSession } from './LastSession'
import { RecallQuality } from './RecallQuality'
import { StreakCard } from './StreakCard'
import { TodaySkeleton } from './TodaySkeleton'
import { UpNext } from './UpNext'
import { WeakestTopics } from './WeakestTopics'
import { WeekStrip } from './WeekStrip'
import { minutesFor, useDashboard } from './useDashboard'

export function DashboardPage() {
  const d = useDashboard()
  const t = useCopy(COPY)

  if (d.mode === null) return <TodaySkeleton />
  if (d.mode === 'first') return feature('assistant') ? <FirstUpload /> : <FirstCards />

  const overdue = d.overdue
  let backlog: ReactNode = null
  if (overdue.length > 0) {
    const since = dayLabel(overdue.reduce((a, o) => (o.due < a ? o.due : a), overdue[0]!.due).slice(0, 10), t.locale, { month: 'long' })
    const byTopic = new Map<string, number>()
    for (const o of overdue) byTopic.set(o.topic, (byTopic.get(o.topic) ?? 0) + 1)
    const [topic, k] = [...byTopic.entries()].sort((a, b) => b[1] - a[1])[0]!
    backlog = (
      <>
        <b>{d.counts.overdue}</b> {t.ofThese} <span className="overdue">{t.overdueWord}</span> {t.since(since)}
        {byTopic.size > 1 && topic ? <>, {t.ofThem(k, topic)}</> : null}. {t.startsWith}
      </>
    )
  }
  const facts: ReactNode[] = [
    d.dueNow > 0 && d.fresh > 0 && <><b>{d.dueNow}</b> {t.dueWord}</>,
    d.fresh > 0 && <><b>{d.fresh}</b> {t.newItems}</>,
    d.time.today > 0 && <><b>{d.time.today} {t.min}</b> {t.studiedToday}</>,
    d.time.average > 0 && <><b>{d.time.average} {t.min}</b> {t.dailyAverage}</>,
    d.doneToday > 0 && <><b>{d.doneToday}</b> {t.doneToday}</>,
  ].filter(Boolean)

  const week = d.forecast.reduce((a, x) => a + x.due, 0)
  const showRecall = d.recall.current !== null && d.recall.weeks.length >= 2
  const start = overdue.length > 0 ? '/study/session?overdue=1' : '/study/session'

  return (
    <div className="today">
      <header className="today-head">
        <div className="hero">
          <h1 className="hero-line num">
            {d.total > 0 ? (
              <>
                <span className="hero-n">{d.total}</span> <span className="hero-l">{t.itemsToReview(d.total)}</span>
              </>
            ) : (
              <span className="hero-l">{t.allDone}</span>
            )}
          </h1>
          {facts.length > 0 && (
            <p className="hero-facts num">
              {facts.map((f, i) => <span key={i}>{f}</span>)}
            </p>
          )}
          {backlog && <p className="hero-backlog num">{backlog}</p>}
        </div>

        <WeekStrip days={d.week} />

        {d.total > 0 && (
          <div className="today-cta">
            <div className="today-buttons">
              {d.fresh > 0 && d.dueNow > 0 && (
                <Button variant="outline" to={`${start}${start.includes('?') ? '&' : '?'}due=1`} className="quick">
                  {t.dueOnly(d.dueNow, minutesFor(d.dueNow, d.perItem))}
                </Button>
              )}
              <Button variant="primary" to={start}>
                {t.startSession}
                <IconArrowRight size={12} />
              </Button>
            </div>
            <span className="today-eta num">{t.eta(minutesFor(d.total, d.perItem))}{d.measured ? '' : ` · ${t.pacedDefault}`}</span>
          </div>
        )}
      </header>

      <main className="today-main">
        <UpNext rows={d.rows} counts={d.counts} />

        {(d.weakest.length > 0 || d.last || d.streak) && (
          <div className={cx('today-insight', [d.weakest.length > 0, !!d.last, !!d.streak].filter(Boolean).length > 1 && 'two')}>
            <WeakestTopics topics={d.weakest} />
            {d.streak && <StreakCard streak={d.streak} />}
            <LastSession last={d.last} />
          </div>
        )}
      </main>

      <aside className="today-rail">
        {d.hasCourses && <ExamCountdown exam={d.exam} />}

        <Widget
          title={t.forecast}
          aside={week > 0 ? t.forecastTotal(week) : undefined}
          footer={d.forecastLoaded && d.pace.perDay > 0 ? (
            <>
              <span>{t.perDay(d.pace.perDay)}</span>
              <span className={d.pace.onTrack ? undefined : 'rail-warn'}>{d.pace.onTrack ? t.onTrack : t.heavier}</span>
            </>
          ) : undefined}
        >
          {d.forecastLoaded ? <ForecastStrip days={d.forecast} /> : <span className="sk sk-block" />}
        </Widget>

        {showRecall && <RecallQuality trend={d.recall} />}

        {d.courses.length > 0 && <CourseMomentum courses={d.courses} />}
      </aside>
    </div>
  )
}
