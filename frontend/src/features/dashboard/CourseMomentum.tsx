import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { Widget } from '@/shared/ui'

import { COPY } from './copy'
import type { CourseMomentumRow } from './useDashboard'

function tone(pct: number) {
  return pct >= 80 ? 'ok' : pct < 40 ? 'risk' : 'mid'
}

export function CourseMomentum({ courses }: { courses: CourseMomentumRow[] }) {
  const t = useCopy(COPY)
  return (
    <Widget
      title={t.momentum}
      aside={t.courses(courses.length)}
      footer={<span>{t.masteryHint}</span>}
    >
      <div className="momentum">
        {courses.map((c) => (
          <div key={c.id} className="momentum-row">
            <div className="momentum-head">
              <span className="momentum-name">{c.name}</span>
              <span className={cx('momentum-pct num', tone(c.pct))}>{c.pct}%</span>
            </div>
            <div className="momentum-track" aria-hidden="true">
              {c.pct > 0 && <i className={tone(c.pct)} style={{ width: `${Math.min(100, c.pct)}%` }} />}
            </div>
          </div>
        ))}
      </div>
    </Widget>
  )
}
