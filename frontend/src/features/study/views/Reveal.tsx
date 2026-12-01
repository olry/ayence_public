import type { ReactNode } from 'react'

import { useCopy } from '@/shared/i18n'
import { Button } from '@/shared/ui'

import { COPY } from '../copy'

export function Reveal({ onClick, children }: { onClick: () => void; children: ReactNode }) {
  const t = useCopy(COPY)
  return (
    <div className="study-actions">
      <Button variant="primary" className="reveal-btn" onClick={onClick}>
        {children}
        <kbd aria-hidden="true">{t.views.spaceKey}</kbd>
      </Button>
    </div>
  )
}
