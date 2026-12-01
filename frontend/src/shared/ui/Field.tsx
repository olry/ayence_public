import type { InputHTMLAttributes, ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

interface FieldProps {
  id: string
  label: ReactNode
  action?: ReactNode
  hint?: ReactNode
  error?: string | null
  className?: string
  children: ReactNode
}

export function Field({ id, label, action, hint, error, className, children }: FieldProps) {
  return (
    <div className={cx('field', className)}>
      <div className="field-head">
        <label htmlFor={id}>{label}</label>
        {action}
      </div>
      {children}
      {hint && <small className="field-hint" id={`${id}-hint`}>{hint}</small>}
      <p className="field-err" id={`${id}-err`} aria-live="polite">{error ?? ''}</p>
    </div>
  )
}

type TextFieldProps = Omit<FieldProps, 'children'> & Omit<InputHTMLAttributes<HTMLInputElement>, 'id' | 'className'>

export function TextField({ id, label, action, hint, error, className, ...input }: TextFieldProps) {
  const describedBy = [hint ? `${id}-hint` : null, error ? `${id}-err` : null].filter(Boolean).join(' ') || undefined
  return (
    <Field id={id} label={label} action={action} hint={hint} error={error} className={className}>
      <input id={id} aria-invalid={error ? true : undefined} aria-describedby={describedBy} {...input} />
    </Field>
  )
}
