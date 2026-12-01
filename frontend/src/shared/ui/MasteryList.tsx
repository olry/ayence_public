import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

interface MasteryRow {
  key: string
  name: ReactNode
  pct: number
}

export function MasteryList({ rows }: { rows: MasteryRow[] }) {
  return (
    <div className="plist">
      {rows.map((row, index) => (
        <div key={row.key} className={cx('pitem', index === 0 && 'worst')}>
          <div className="top">
            <span className="name">{row.name}</span>
            <span className="pct">{row.pct}%</span>
          </div>
          <div className={cx('bar', index === 0 && 'worst', !row.pct && 'zero')}>
            {row.pct ? <i style={{ width: `${row.pct}%` }} /> : null}
          </div>
        </div>
      ))}
    </div>
  )
}
