import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { Link } from 'react-router-dom'

import { cx } from '@/shared/lib/cx'

type Variant = 'primary' | 'outline' | 'text'

interface Common {
  variant?: Variant
  size?: 'default' | 'small'
  busy?: boolean
  className?: string
  children: ReactNode
}

type ButtonProps = Common & Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'className' | 'children'> & { to?: undefined }
type LinkProps = Common & { to: string; replace?: boolean }

const CLASS: Record<Variant, string> = { primary: 'btn primary', outline: 'btn', text: 'btn text' }

export function Button(props: ButtonProps | LinkProps) {
  const { variant = 'outline', size = 'default', busy = false, className, children } = props
  const cls = cx(CLASS[variant], size === 'small' && 'small', busy && 'is-busy', className)
  if (props.to !== undefined) {
    const { to, replace } = props
    return <Link to={to} replace={replace} className={cls}>{children}</Link>
  }
  const { variant: _v, size: _s, busy: _b, className: _c, children: _ch, to: _t, disabled, ...rest } = props
  return (
    <button type="button" {...rest} className={cls} disabled={disabled || busy} aria-busy={busy || undefined}>
      {busy && <span className="spinner" aria-hidden="true" />}
      {children}
    </button>
  )
}
