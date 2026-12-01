import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { ActivityGraph, Notice, SampleBar, Widget } from '@/shared/ui'

import { COPY } from './copy'
import './stats.css'
import { useStats, WEEKS_SHOWN } from './useStats'

export function StatsPage() {
  const t = useCopy(COPY)
  const s = useStats()
  const peak = Math.max(s.target, ...s.weekly, 1)

  const stats = [
    s.streak > 0 && { value: String(s.streak), label: t.streak(s.streak) },
    s.recallNow !== null && { value: `${s.recallNow}%`, label: t.recall },
    s.weekMinutes > 0 && { value: t.hours(s.weekMinutes), label: t.thisWeek },
    s.trend !== null && s.trend !== 0 && { value: `${s.trend > 0 ? '+' : ''}${s.trend}%`, label: t.vsLastWeek, tone: s.trend > 0 ? 'ok' : 'bad-t' },
  ].filter((x): x is { value: string; label: string; tone?: string } => Boolean(x))

  return (
    <div className="progress-page page fit">
      {!s.live && <SampleBar />}
      <div className="page-heading">
        <span className="eyebrow">{t.eyebrow}</span>
        <h1>{t.title}</h1>
        <p>{t.lead}</p>
      </div>

      {!s.hasReviews ? (
        <Notice>{t.nothingYet}</Notice>
      ) : (
        <div className="progress-body page-body">
          {stats.length > 0 && (
            <div className="progress-stats num" role="group">
              {stats.map((x) => (
                <div key={x.label}>
                  <strong className={x.tone}>{x.value}</strong>
                  <span>{x.label}</span>
                </div>
              ))}
            </div>
          )}

          <Widget title={t.weekly} aside={t.target(t.hours(s.target))} className="fill progress-weekly">
            <div className="progress-bars num" role="img" aria-label={`${t.weekly}: ${s.weekly.map((m) => t.hours(m)).join(', ')}`}>
              <i className="progress-target" style={{ bottom: `${(s.target / peak) * 100}%` }} aria-hidden="true" />
              {s.weekly.map((m, i) => (
                <div key={i}>
                  <span className="progress-val">{m > 0 ? t.hours(m) : ''}</span>
                  <i className={cx(m >= s.target && 'ok')} style={{ height: `${(m / peak) * 100}%` }} />
                  <span>{i === WEEKS_SHOWN - 1 ? t.now : t.week(i + 1)}</span>
                </div>
              ))}
            </div>
          </Widget>

          <div className="progress-side col scroll-y">
            <Widget title={t.strongest}>
              {s.strongest.map((r) => (
                <div className="rank-row num" key={r.key}>
                  <span>{r.name}</span>
                  <strong>{r.pct}%</strong>
                </div>
              ))}
            </Widget>
            <Widget title={t.milestones}>
              {s.longestStreak > 0 && <div className="milestone num"><b>{s.longestStreak}</b><span>{t.longest}</span></div>}
              {s.totalReviews > 0 && <div className="milestone num"><b>{s.totalReviews}</b><span>{t.prompts}</span></div>}
              {s.stable > 0 && <div className="milestone num"><b>{s.stable}</b><span>{t.stable}</span></div>}
              {s.courses > 0 && <div className="milestone num"><b>{s.onTrack}</b><span>{t.onTrack}</span></div>}
            </Widget>
          </div>

          <Widget title={t.activity} aside={t.pastYear} className="progress-year">
            <ActivityGraph year={s.year} label={t.graphLabel(s.year.totalReviews, s.year.activeDays, s.year.longestStreak)} />
          </Widget>
        </div>
      )}
    </div>
  )
}
