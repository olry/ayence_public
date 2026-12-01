import { useState } from 'react'
import { useNavigate } from 'react-router-dom'

import { identityApi } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy } from '@/shared/i18n'
import { Button, FormMessage, Section, TextField } from '@/shared/ui'

import { COPY } from '../copy'
import { useSubmit } from '../useSubmit'

export function DeleteAccount() {
  const t = useCopy(COPY)
  const { logout, user } = useAuth()
  const navigate = useNavigate()
  const [password, setPassword] = useState('')
  const s = useSubmit(async () => {
    await identityApi.deleteAccount(password)
    await logout()
    navigate('/login', { replace: true })
    return t.deleted
  }, t.generic)

  return (
    <Section title={t.deleteTitle}>
      <p className="small faint">{t.deleteBody}</p>
      {user && !user.hasPassword ? <p>{t.needsPassword}</p> : (
        <form onSubmit={(e) => void s.run(e)} noValidate>
          <div className="form-row">
            <TextField id="acct-del-pw" label={t.confirmPassword} type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" />
          </div>
          <div className="form-actions">
            <Button type="submit" className="danger" disabled={password.length === 0} busy={s.busy}>{t.deleteButton}</Button>
          </div>
          <FormMessage ok={s.message?.ok ?? true}>{s.message?.text}</FormMessage>
        </form>
      )}
    </Section>
  )
}
