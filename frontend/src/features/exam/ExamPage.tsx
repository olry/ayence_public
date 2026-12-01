import { useId } from 'react'
import { useSearchParams } from 'react-router-dom'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { dayLabel } from '@/shared/lib/format'
import { Button, Def, Defs, Field, Notice, Widget } from '@/shared/ui'

import { COPY } from './copy'
import './exam.css'
import { ExamResultView } from './ExamResultView'
import { ExamRunner } from './ExamRunner'
import { useExam } from './useExam'

export function ExamPage() {
  const t = useCopy(COPY)
  const [params, setParams] = useSearchParams()
  const x = useExam(params.get('course'))
  const ids = useId()

  if (x.run) return <ExamRunner run={x.run} onChange={x.setRun} onFinish={(r) => void x.finish(r)} failed={x.error === 'submit'} />
  if (x.result) return <ExamResultView result={x.result} onAgain={x.clearResult} />

  const examLabel = x.course?.examOn ? dayLabel(x.course.examOn, t.locale, { weekday: 'long', day: 'numeric', month: 'long' }) : null

  return (
    <div className="exam page fit">
      <div className="page-head">
        <div className="page-heading">
          <span className="eyebrow">{t.eyebrow}</span>
          <h1>{t.title}</h1>
          <p>{t.lead}</p>
        </div>
        {x.courses.length > 1 && (
          <div className="page-actions">
            <Field id={`${ids}-course`} label={t.course}>
              <select id={`${ids}-course`} value={x.course?.id ?? ''} onChange={(e) => setParams({ course: e.target.value })}>
                {x.courses.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </Field>
          </div>
        )}
      </div>

      {x.courses.length === 0 ? (
        <Notice>{t.noCourses}</Notice>
      ) : (
        <div className="exam-body page-body">
          <div className="col">
            <section className="exam-hero">
              <div>
                <span className="eyebrow">{t.next}</span>
                <h2>{x.course?.name}</h2>
                <p>{examLabel ?? <>{t.noDate}. <a href="/study">{t.setDate}</a></>}</p>
              </div>
              {x.examDays !== null && (
                <div className="exam-count num">
                  <strong>{x.examDays > 0 ? x.examDays : x.examDays === 0 ? '0' : ''}</strong>
                  <span>{x.examDays > 0 ? t.daysToGo : x.examDays === 0 ? t.today : t.past}</span>
                </div>
              )}
              <div className="exam-start">
                <Button variant="primary" disabled={!x.live} busy={x.starting} onClick={() => void x.begin()}>{x.starting ? t.starting : t.start}</Button>
                {!x.live && <span className="small faint">{t.needsMcq}</span>}
              </div>
            </section>
            {x.error && <Notice tone="bad" className="small">{x.error === 'start' ? t.error : t.submitError}</Notice>}
            <Widget title={t.blueprint} aside={t.blueprintAside} className="fill">
              {x.blueprint.length === 0 ? (
                <p className="small faint">{t.needsMcq}</p>
              ) : (
                <div className="blueprint">
                  {x.blueprint.map((r) => (
                    <div key={r.topicId} className="blueprint-row num">
                      <span className="blueprint-name">{r.name}</span>
                      <b>{r.items}</b>
                      <span className={cx('blueprint-pct', r.pct >= 80 ? 'ok' : r.pct < 50 ? 'bad-t' : '')}>{r.pct}%</span>
                      <i style={{ width: `${r.pct}%` }} className={r.pct >= 80 ? 'ok' : r.pct < 50 ? 'risk' : ''} />
                    </div>
                  ))}
                </div>
              )}
            </Widget>
          </div>
          <div className="col">
            <Widget title={t.readiness}>
              <div className={cx('readiness-score num', x.readiness >= 80 ? 'ok' : x.readiness < 50 ? 'bad-t' : '')}>{x.readiness}<small>%</small></div>
              <p className="readiness-lead">{t.readinessLead(x.readiness)}</p>
              <div className="exam-note num">
                {x.delta === 0 ? (
                  <div><strong>{t.noChange}</strong><br />{t.sinceFirst}</div>
                ) : x.delta !== null ? (
                  <>
                    <span className={x.delta >= 0 ? 'ok' : 'bad-t'} aria-hidden="true">{x.delta >= 0 ? '↑' : '↓'}</span>
                    <div><strong>{t.baseline(x.delta)}</strong><br />{t.sinceFirst}</div>
                  </>
                ) : (
                  <div>{t.firstAttempt}</div>
                )}
              </div>
            </Widget>
            {x.blocks.length > 0 && (
              <Widget title={t.block}>
                <div className="blocks" role="radiogroup" aria-label={t.block}>
                  {x.blocks.map((b, i) => (
                    <button key={b.n} type="button" role="radio" aria-checked={i === x.selected} className={cx('block-opt', i === x.selected && 'on')} onClick={() => x.setSelected(i)}>
                      <span className="n">{b.n}</span>
                      <span className="t">{b.kind === 'all' ? t.allName : t.blockNames[b.kind]}<small>{b.kind === 'all' ? t.allNote : t.blockNotes[b.kind]}</small></span>
                      <span className="mins">{t.minutes(b.minutes)}</span>
                    </button>
                  ))}
                </div>
              </Widget>
            )}

            {x.attempts.length > 0 && (
              <Widget title={t.pastAttempts} className="past fill">
                <Defs>
                  {x.attempts.map((e) => (
                    <Def key={e.id} term={new Date(e.startedAt).toLocaleDateString(t.locale, { day: 'numeric', month: 'short' })}>
                      {t.attemptLine(e.score, e.questions)} · {Math.round((e.score / e.questions) * 100)}%
                    </Def>
                  ))}
                </Defs>
              </Widget>
            )}
          </div>
        </div>
      )}
    </div>
  )
}
