import { useCopy } from '@/shared/i18n'
import { dayLabel } from '@/shared/lib/format'
import { Widget } from '@/shared/ui'

import { COPY } from './copy'
import type { LastSession as Recap } from './useDashboard'

export function LastSession({ last }: { last: Recap | null }) {
  const t = useCopy(COPY)
  if (!last) return null
  const when = last.when === 'today' ? t.lastToday : last.when === 'yesterday' ? t.lastYesterday : dayLabel(last.when, t.locale, { weekday: 'short', day: 'numeric', month: 'short' })
  const facts = [
    last.accuracy !== null && t.correctPct(last.accuracy),
    last.minutes > 0 && `${last.minutes} ${t.min}`,
  ].filter(Boolean) as string[]
  return (
    <Widget title={t.lastSession} aside={when}>
      <div className="exam-now num">
        <span className="exam-n plain">{last.reviews}</span>
        <span className="exam-l">{t.reviewsWord(last.reviews)}</span>
      </div>
      {facts.length > 0 && <p className="exam-facts num">{facts.map((f, i) => <span key={i}>{f}</span>)}</p>}
    </Widget>
  )
}
