import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

import { PublicTop } from './PublicTop'

export function PublicFrame({ className, children }: { className?: string; children: ReactNode }) {
  return (
    <div className={cx('public', className)}>
      <div className="public-frame">
        <PublicTop className="public-top" />
        {children}
      </div>
    </div>
  )
}
