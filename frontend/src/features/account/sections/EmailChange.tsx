import { useState } from 'react'

import { identityApi } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy, useLang } from '@/shared/i18n'
import { isEmail } from '@/shared/lib/validation'
import { Button, FormMessage, Section, TextField } from '@/shared/ui'

import { COPY } from '../copy'
import { useSubmit } from '../useSubmit'

export function EmailChange() {
  const t = useCopy(COPY)
  const { lang } = useLang()
  const { user, updateUser } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const s = useSubmit(async () => {
    updateUser(await identityApi.changeEmail(password, email.trim(), lang))
    setEmail(''); setPassword('')
    return t.emailChanged
  }, t.generic)

  return (
    <Section title={t.email} aside={<>{user?.email} · {user?.emailConfirmed ? t.verified : t.unverified}</>}>
      {user && !user.hasPassword ? <p>{t.needsPassword}</p> : (
        <form onSubmit={(e) => void s.run(e)} noValidate>
          <div className="form-row">
            <TextField id="acct-email" label={t.newEmail} type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="email" />
            <TextField id="acct-email-pw" label={t.currentPassword} type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" />
          </div>
          <div className="form-actions">
            <Button type="submit" disabled={!isEmail(email) || password.length === 0} busy={s.busy}>{t.change}</Button>
          </div>
          <FormMessage ok={s.message?.ok ?? true}>{s.message?.text}</FormMessage>
        </form>
      )}
    </Section>
  )
}
