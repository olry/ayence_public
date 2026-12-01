import { useCopy } from '@/shared/i18n'
import { Widget } from '@/shared/ui'

import { COPY } from './copy'
import type { RecallTrend } from './useDashboard'

const W = 260
const H = 56
const BASE = 50
const TOP = 8

export function RecallQuality({ trend }: { trend: RecallTrend }) {
  const t = useCopy(COPY)
  const pts = trend.weeks
  const lo = Math.min(50, ...pts)
  const y = (v: number) => BASE - ((v - lo) / (100 - lo)) * (BASE - TOP)
  const x = (i: number) => (pts.length === 1 ? W : (i * W) / (pts.length - 1))
  const points = pts.map((v, i) => `${x(i)},${y(v)}`).join(' ')
  const last = pts[pts.length - 1] ?? 0
  const delta = trend.delta

  return (
    <Widget
      title={t.recallQuality}
      aside={delta !== null && delta !== 0 ? `${delta > 0 ? '↑' : '↓'} ${Math.abs(delta)}% ${t.vsLastWeek}` : t.recallHint}
    >
      <div className="recall-now num">
        <span className="recall-n">{trend.current}%</span>
        <span className="recall-l">{t.avgThisWeek}</span>
      </div>
      <svg className="recall-chart" viewBox={`0 0 ${W} ${H}`} width="100%" height={H} preserveAspectRatio="none" role="img" aria-label={t.recallLabel(pts[0] ?? last, last)}>
        <path d={`M0 ${BASE}H${W}`} className="recall-guide" />
        <path d={`M0 ${(BASE + TOP) / 2}H${W}`} className="recall-guide faint" />
        <polyline points={points} className="recall-line" />
        <circle cx={W} cy={y(last)} r="3" className="recall-dot" />
      </svg>
      <div className="recall-axis">
        <span>{t.weeksAgo(pts.length - 1)}</span>
        <span>{t.thisWeek}</span>
      </div>
    </Widget>
  )
}
