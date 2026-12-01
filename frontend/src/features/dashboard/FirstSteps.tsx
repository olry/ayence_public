import { cx } from '@/shared/lib/cx'

export interface Step { label: string; done: boolean; now: boolean; dim: boolean }

function StepIcon({ done }: { done: boolean }) {
  return (
    <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <circle cx="8" cy="8" r="7" stroke="currentColor" strokeWidth="1.25" />
      {done && <path d="M5 8l2 2 4-4" stroke="currentColor" strokeWidth="1.25" strokeLinecap="square" strokeLinejoin="round" />}
    </svg>
  )
}

export function Steps({ steps }: { steps: Step[] }) {
  return (
    <ol className="steps" aria-label={steps.map((s) => s.label).join(', ')}>
      {steps.map((s) => (
        <li key={s.label} className={cx(s.done && 'done', s.now && 'now', s.dim && 'dim')}>
          <StepIcon done={s.done} />
          <span>{s.label}</span>
        </li>
      ))}
    </ol>
  )
}
