import { useSearchParams } from 'react-router-dom'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { relativeTime } from '@/shared/lib/format'
import { Button, Def, Defs, Notice, SampleBar } from '@/shared/ui'

import { COPY } from './copy'
import './topics.css'
import { useTopicsOverview } from './useTopicsOverview'

export function TopicsPage() {
  const t = useCopy(COPY)
  const { live, rows } = useTopicsOverview()
  const [params, setParams] = useSearchParams()
  const selected = rows.find((r) => r.key === params.get('topic')) ?? rows[0]

  const multiCourse = new Set(rows.map((r) => r.courseName)).size > 1

  return (
    <div className="topics page fit">
      {!live && <SampleBar />}
      <div className="topics-head">
        <div className="page-heading">
          <span className="eyebrow">{t.eyebrow}</span>
          <h1>{t.title}</h1>
          <p>{t.lead}</p>
        </div>
      </div>

      {rows.length === 0 ? (
        <Notice>{t.empty}</Notice>
      ) : (
        <div className="topics-layout page-body">
          <div className="topic-list scroll-y" role="list">
            {rows.map((r) => (
              <button
                key={r.key}
                type="button"
                role="listitem"
                className={cx('topic-row', selected?.key === r.key && 'active')}
                aria-current={selected?.key === r.key ? 'true' : undefined}
                onClick={() => setParams({ topic: r.key })}
              >
                <span className="topic-row__name">
                  {r.name}
                  <small>{multiCourse && <>{r.courseName} · </>}{t.items(r.items)}{r.due > 0 && <> · {t.due(r.due)}</>}</small>
                </span>
                <strong className="num">{r.pct}%</strong>
              </button>
            ))}
          </div>

          {selected && (
            <section className="topic-detail">
              <span className="eyebrow">{t.focus}</span>
              <h2>{selected.name}</h2>
              <div className="mastery-number num">{selected.pct}%<small> {t.mastery}</small></div>
              <div className="mastery-track" aria-hidden="true">{selected.pct > 0 && <i style={{ width: `${selected.pct}%` }} />}</div>
              <Defs>
                {selected.courseName && <Def term={t.course}>{selected.courseName}</Def>}
                <Def term={t.lastReviewed}>{selected.lastReviewedAt ? relativeTime(selected.lastReviewedAt, t.locale) : t.never}</Def>
                <Def term={t.dueNow}>{selected.due > 0 ? t.prompts(selected.due) : t.nothing}</Def>
                <Def term={t.readiness}>
                  {selected.pct < 50 ? t.build : selected.pct < 80 ? t.nearly : t.ready}
                  {selected.examDays !== null && selected.examDays >= 0 && t.examIn(selected.examDays)}
                </Def>
              </Defs>
              {live && selected.items > 0 && (
                <Button variant="primary" to={`/study/session?topic=${selected.key}`}>{t.review}</Button>
              )}
            </section>
          )}
        </div>
      )}
    </div>
  )
}
