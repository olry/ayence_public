import { useState } from 'react'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { Button, IconArrowRight, IconChevronDown, Notice, Widget } from '@/shared/ui'

import { COPY } from './copy'
import type { QueueRow, QueueStatus } from './useDashboard'

const ORDER: QueueStatus[] = ['overdue', 'new', 'due']
const SHOW = 6

interface Props {
  rows: QueueRow[]
  counts: Record<QueueStatus, number>
}

interface TopicLine { id: string; name: string; overdue: number; fresh: number; due: number; total: number }

function byTopic(rows: QueueRow[]): TopicLine[] {
  const m = new Map<string, TopicLine>()
  for (const r of rows) {
    const t = m.get(r.topicId) ?? { id: r.topicId, name: r.topic, overdue: 0, fresh: 0, due: 0, total: 0 }
    if (r.status === 'overdue') t.overdue++
    else if (r.status === 'new') t.fresh++
    else t.due++
    t.total++
    m.set(r.topicId, t)
  }
  return [...m.values()].sort((a, b) => b.overdue - a.overdue || b.total - a.total)
}

export function UpNext({ rows, counts }: Props) {
  const t = useCopy(COPY)
  const [items, setItems] = useState(false)
  const [open, setOpen] = useState<Record<QueueStatus, boolean>>({ overdue: true, new: false, due: false })
  const group = { overdue: t.groupOverdue, new: t.groupNew, due: t.groupDue }

  const toggle = rows.length > 0 && (
    <button type="button" className="q-toggle" onClick={() => setItems((v) => !v)}>{items ? t.showTopics : t.showItems}</button>
  )

  if (rows.length === 0) {
    return (
      <Widget flush title={t.upNext}>
        <Notice className="q-empty">{t.queueEmpty}</Notice>
      </Widget>
    )
  }

  if (!items) {
    const topics = byTopic(rows)
    const shown = topics.slice(0, SHOW)
    return (
      <Widget flush title={t.upNext} aside={toggle}>
        <div className="queue">
          {shown.map((x) => {
            const parts = [
              x.overdue > 0 && <span key="o" className="overdue">{x.overdue} {t.overdueWord}</span>,
              x.fresh > 0 && <span key="n">{x.fresh} {t.newItems}</span>,
              x.due > 0 && <span key="d">{x.due} {t.dueWord}</span>,
            ].filter(Boolean)
            return (
              <div key={x.id} className={cx('q-row', x.overdue > 0 && 'overdue')}>
                <div className="q-text">
                  <span className="t">{x.name}</span>
                  <span className="q-sub num">{parts}</span>
                </div>
                <Button variant={x.overdue > 0 ? 'primary' : 'outline'} size="small" to={`/study/session?topic=${x.id}`} className="q-review">
                  {t.reviewTopic}
                  <IconArrowRight size={11} />
                </Button>
              </div>
            )
          })}
          {topics.length > shown.length && (
            <Button variant="text" to="/topics" className="q-more">{t.moreTopics(topics.length - shown.length)}<IconArrowRight size={11} /></Button>
          )}
        </div>
      </Widget>
    )
  }

  const groups = ORDER
    .map((s) => {
      const list = rows.filter((r) => r.status === s)
      return { key: s, count: Math.max(counts[s], list.length), items: list.slice(0, SHOW) }
    })
    .filter((g) => g.count > 0)

  return (
    <Widget flush title={t.upNext} aside={toggle}>
      <div className="queue">
        {groups.map((g) => (
          <div key={g.key}>
            <button type="button" className={cx('group-label group-toggle num', open[g.key] && 'open')} aria-expanded={open[g.key]} onClick={() => setOpen((o) => ({ ...o, [g.key]: !o[g.key] }))}>
              <span>{group[g.key]} · {g.count}</span>
              <IconChevronDown size={12} />
            </button>
            {open[g.key] && g.items.map((r) => (
              <div key={r.id} className={cx('q-row', r.status, `kind-${r.kind.toLowerCase()}`)}>
                <div className="q-text">
                  <span className="t">{r.topic}</span>
                  <span className="q-sub">
                    <span className="kind">{r.kind}</span>
                    {r.status === 'overdue' ? t.daysLate(r.daysLate) : r.status === 'new' ? t.notSeen : t.dueNow}
                  </span>
                </div>
                <Button variant={r.status === 'overdue' ? 'primary' : 'outline'} size="small" to={`/study/session?item=${r.id}`} className="q-review">
                  {t.review}
                  <IconArrowRight size={11} />
                </Button>
              </div>
            ))}
            {open[g.key] && g.count > g.items.length && <div className="q-more num">{t.more(g.count - g.items.length)}</div>}
          </div>
        ))}
      </div>
    </Widget>
  )
}
