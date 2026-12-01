import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

interface Props {
  title: ReactNode
  line?: ReactNode
  actions?: ReactNode
  numeric?: boolean
}

export function PageHead({ title, line, actions, numeric }: Props) {
  return (
    <div className="head">
      <h1 className={cx(numeric && 'num')}>{title}</h1>
      {line && <p className={cx('line', numeric && 'num')}>{line}</p>}
      {actions && <div className="actions">{actions}</div>}
    </div>
  )
}
