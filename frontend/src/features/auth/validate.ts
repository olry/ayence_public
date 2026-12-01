import { ApiError } from '@/shared/api'
import { MIN_PASSWORD } from '@/shared/config'
import { errorText } from '@/shared/lib/format'
import { isEmail } from '@/shared/lib/validation'

import type { AuthStrings } from './copy'

export type Mode = 'login' | 'register'
export type Field = 'name' | 'email' | 'password'
export type Errors = Partial<Record<Field, string>>

export function validate(t: AuthStrings, mode: Mode, field: Field, value: string): string | undefined {
  const v = value.trim()
  switch (field) {
    case 'name':
      return mode === 'register' && v.length === 0 ? t.vName : undefined
    case 'email':
      if (v.length === 0) return t.vEmail
      return isEmail(v) ? undefined : t.vEmailValid
    case 'password':
      if (value.length === 0) return t.vPassword
      if (mode === 'register' && value.length < MIN_PASSWORD) return t.vShort
      return undefined
  }
}

export function describeError(err: unknown, t: AuthStrings, fallback: string): string {
  const known = err instanceof ApiError && err.code ? t.codes[err.code] : undefined
  if (known) return known
  if (err instanceof ApiError && err.status === 0) return fallback
  return errorText(err, fallback)
}
