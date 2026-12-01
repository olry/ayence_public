import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

export function Notice({ children, tone = 'muted', className }: { children: ReactNode; tone?: 'muted' | 'bad'; className?: string }) {
  return <p className={cx(tone === 'bad' ? 'notice bad-t' : 'notice muted', className)} role={tone === 'bad' ? 'alert' : undefined}>{children}</p>
}
