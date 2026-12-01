import type { ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

export type OptionState = 'idle' | 'picked' | 'correct' | 'wrong' | 'dimmed'

interface Props {
  letter: string
  state?: OptionState
  disabled?: boolean
  onClick?: () => void
  children: ReactNode
  rationale?: ReactNode
}

export function OptionButton({ letter, state = 'idle', disabled, onClick, children, rationale }: Props) {
  const cls = cx('option', state !== 'idle' && state)
  const body = (
    <>
      <span className="key">{letter}</span>
      <span className="option-text">
        {children}
        {rationale && <span className="rationale">{rationale}</span>}
      </span>
      {(state === 'correct' || state === 'wrong') && (
        <span className="mark" aria-hidden="true">
          <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round">
            {state === 'correct' ? <path d="M5 12.5l4.5 4.5L19 7.5" /> : <path d="M6.5 6.5l11 11M17.5 6.5l-11 11" />}
          </svg>
        </span>
      )}
    </>
  )
  if (!onClick) return <div className={cls}>{body}</div>
  return <button type="button" className={cls} disabled={disabled} onClick={onClick}>{body}</button>
}
