import { useState } from 'react'

import { identityApi } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { MIN_PASSWORD } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { relativeTime } from '@/shared/lib/format'
import { Button, FormMessage, Section, TextField } from '@/shared/ui'

import { COPY } from '../copy'
import { useSubmit } from '../useSubmit'

export function PasswordChange() {
  const t = useCopy(COPY)
  const { user, updateUser } = useAuth()
  const has = user?.hasPassword ?? true
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const s = useSubmit(async () => {
    await identityApi.changePassword(current, next)
    setCurrent(''); setNext('')
    if (user) updateUser({ ...user, hasPassword: true, passwordChangedAt: new Date().toISOString() })
    return has ? t.passwordChanged : t.passwordSet
  }, t.generic)

  return (
    <Section title={has ? t.password : t.setPassword} aside={has && user?.passwordChangedAt ? t.passwordChangedAt(relativeTime(user.passwordChangedAt, t.locale)) : undefined}>
      {!has && <p>{t.noPassword}</p>}
      <form onSubmit={(e) => void s.run(e)} noValidate>
        <div className="form-row">
          {has && <TextField id="acct-pw-current" label={t.currentPassword} type="password" value={current} onChange={(e) => setCurrent(e.target.value)} autoComplete="current-password" />}
          <TextField id="acct-pw-next" label={t.newPassword} hint={t.passwordHint} type="password" value={next} onChange={(e) => setNext(e.target.value)} autoComplete="new-password" minLength={MIN_PASSWORD} />
        </div>
        <div className="form-actions">
          <Button type="submit" disabled={(has && current.length === 0) || next.length < MIN_PASSWORD} busy={s.busy}>{has ? t.change : t.set}</Button>
        </div>
        <FormMessage ok={s.message?.ok ?? true}>{s.message?.text}</FormMessage>
      </form>
    </Section>
  )
}
