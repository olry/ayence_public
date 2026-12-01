import type { FocusEvent } from 'react'
import { Link } from 'react-router-dom'

import { useCopy } from '@/shared/i18n'
import { TextField } from '@/shared/ui'

import { COPY } from './copy'

interface EmailProps {
  id: string
  value: string
  onChange: (v: string) => void
  onBlur?: (e: FocusEvent<HTMLInputElement>) => void
  error?: string
}

export function EmailField({ id, value, onChange, onBlur, error }: EmailProps) {
  const t = useCopy(COPY)
  return (
    <TextField id={id} label={t.email} type="email" inputMode="email" autoComplete="email" value={value} onChange={(e) => onChange(e.target.value)} onBlur={onBlur} error={error} />
  )
}

interface PasswordProps extends EmailProps {
  label?: string
  autoComplete: 'current-password' | 'new-password'
  shown: boolean
  onToggleShown: () => void
  below?: 'hint' | 'forgot' | 'none'
}

export function PasswordField({ id, label, value, onChange, onBlur, error, autoComplete, shown, onToggleShown, below = 'none' }: PasswordProps) {
  const t = useCopy(COPY)
  const hint = below === 'hint' ? t.hint : below === 'forgot' ? <Link className="au-link" to="/forgot-password">{t.forgot}</Link> : undefined
  return (
    <TextField
      id={id}
      label={label ?? t.password}
      type={shown ? 'text' : 'password'}
      autoComplete={autoComplete}
      value={value}
      onChange={(e) => onChange(e.target.value)}
      onBlur={onBlur}
      error={error}
      hint={hint}
      action={
        <button type="button" className="field-action" onClick={onToggleShown} aria-pressed={shown} aria-controls={id}>
          {shown ? t.hide : t.show}
        </button>
      }
    />
  )
}
