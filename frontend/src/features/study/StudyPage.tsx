import { useSearchParams } from 'react-router-dom'

import { useCopy } from '@/shared/i18n'
import { useCountUp } from '@/shared/lib/useCountUp'
import { Button, Notice, ProgressRail } from '@/shared/ui'

import { COPY } from './copy'
import './study.css'
import { useStudySession, type SessionTally } from './useStudySession'
import { ItemView } from './views/ItemView'

export function StudyPage() {
  const t = useCopy(COPY)
  const [params] = useSearchParams()
  const limit = Math.min(50, Math.max(1, Number(params.get('limit')) || 50))
  const s = useStudySession(limit, { overdue: params.get('overdue') === '1', item: params.get('item'), course: params.get('course'), topic: params.get('topic'), dueOnly: params.get('due') === '1', state: params.get('state') })

  if (s.phase === 'loading') return <div className="session"><div className="study-card study-card--wait" aria-busy="true"><span className="sk sk-block" /></div></div>
  if (s.phase === 'error') return <div className="session"><Notice tone="bad">{t.session.error}</Notice></div>

  if (s.phase === 'empty') {
    return (
      <div className="session">
        <div className="study-card study-end">
          <span className="study-kind">{t.session.nothingDue}</span>
          <h2 className="session-h2">{t.session.nothingDueTitle}</h2>
          <p className="session-lead">{t.session.nothingDueLead}</p>
          <div className="study-actions">
            <Button to="/" variant="primary">{t.session.backToToday}</Button>
            <Button variant="text" to="/topics">{t.session.browseTopics}</Button>
            <Button variant="text" onClick={() => void s.reload()}>{t.session.checkAgain}</Button>
          </div>
        </div>
      </div>
    )
  }

  if (s.phase === 'done') return <Done tally={s.tally} onAgain={() => void s.reload()} />

  return (
    <div className="session">
      <ProgressRail value={s.index / s.total} left={`${s.index + 1} / ${s.total}`} right={`${s.topic}${s.entry?.isNew ? ` · ${t.session.newItem}` : ''}`} />
      {s.reviewError !== null && (
        <div role="alert"><Notice tone="bad">{t.session.reviewFailed} {s.reviewError || t.session.reviewGeneric}</Notice></div>
      )}
      {!s.item ? (
        <div className="study-card study-card--wait" aria-busy="true"><span className="sk sk-block" /></div>
      ) : (
        <div className="study-card" key={s.item.id}><ItemView item={s.item} onDone={s.grade} /></div>
      )}
    </div>
  )
}

function Done({ tally, onAgain }: { tally: SessionTally; onAgain: () => void }) {
  const t = useCopy(COPY)
  const minutes = Math.max(1, Math.round(tally.seconds / 60))
  const accuracy = tally.marked ? Math.round((tally.correct / tally.marked) * 100) : null
  const topics = [...tally.topics.entries()].sort((a, b) => b[1] - a[1])
  const reviewed = useCountUp(tally.reviewed)
  const correct = useCountUp(accuracy ?? 0)
  const mins = useCountUp(minutes)

  return (
    <div className="session">
      <div className="study-card study-end">
        <svg className="done-mark" viewBox="0 0 52 52" width="56" height="56" aria-hidden="true">
          <circle cx="26" cy="26" r="24" />
          <path d="M15 27l7.5 7.5L37.5 19" />
        </svg>
        <span className="study-kind">{t.session.complete}</span>
        <h2 className="session-h2">{t.session.doneTitle(minutes)}</h2>
        <div className="done-stats">
          <div><strong className="num">{reviewed}</strong><span>{t.session.statReviewed}</span></div>
          {accuracy !== null && <div><strong className="num">{correct}%</strong><span>{t.session.statCorrect}</span></div>}
          <div><strong className="num">{mins}</strong><span>{t.session.statMinutes}</span></div>
        </div>
        {(accuracy !== null || tally.again > 0) && (
          <p className="session-lead">
            {accuracy !== null && t.session.doneAccuracy(tally.correct, tally.marked, accuracy)}
            {accuracy !== null && tally.again > 0 && ' '}
            {tally.again > 0 && t.session.doneAgain(tally.again)}
          </p>
        )}
        {topics.length > 0 && (
          <p className="session-topics">
            {topics.map(([name, n]) => <span key={name}>{name} <b>{n}</b></span>)}
          </p>
        )}
        <div className="study-actions">
          <Button to="/" variant="primary">{t.session.backToToday}</Button>
          <Button variant="text" onClick={onAgain}>{t.session.again}</Button>
        </div>
      </div>
    </div>
  )
}
