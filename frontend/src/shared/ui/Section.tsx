import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

interface Props {
  title: ReactNode
  aside?: ReactNode
  className?: string
  children: ReactNode
}

export function Section({ title, aside, className, children }: Props) {
  return (
    <section className={cx('section', className)}>
      <h2>
        {title}
        {aside && <span className="aside">{aside}</span>}
      </h2>
      {children}
    </section>
  )
}
