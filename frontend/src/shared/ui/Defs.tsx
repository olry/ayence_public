import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

export function Defs({ children, className }: { children: ReactNode; className?: string }) {
  return <dl className={cx('defs', className)}>{children}</dl>
}

export function Def({ term, children }: { term: ReactNode; children?: ReactNode }) {
  return (
    <div className="def">
      <dt>{term}</dt>
      <dd>{children}</dd>
    </div>
  )
}
