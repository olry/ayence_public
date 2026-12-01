import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

interface Props {
  title?: ReactNode
  aside?: ReactNode
  flush?: boolean
  footer?: ReactNode
  className?: string
  children: ReactNode
}

export function Widget({ title, aside, flush, footer, className, children }: Props) {
  return (
    <section className={cx('widget', flush && 'flush', className)}>
      {(title || aside) && (
        <header className="widget-head">
          <span className="widget-title">{title}</span>
          {aside && <span className="widget-aside">{aside}</span>}
        </header>
      )}
      <div className="widget-body">{children}</div>
      {footer && <footer className="widget-foot">{footer}</footer>}
    </section>
  )
}
