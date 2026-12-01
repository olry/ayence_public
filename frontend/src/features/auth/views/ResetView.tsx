import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'

import { identityApi } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { Button } from '@/shared/ui'

import { COPY } from '../copy'
import { PasswordField } from '../fields'
import { describeError, validate } from '../validate'

export function ResetView({ ids }: { ids: string }) {
  const t = useCopy(COPY)
  const [params] = useSearchParams()
  const linkEmail = params.get('email') ?? ''
  const linkToken = params.get('token') ?? ''
  const [password, setPassword] = useState('')
  const [shown, setShown] = useState(false)
  const [error, setError] = useState<string | undefined>()
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [done, setDone] = useState(false)

  async function submit(e: FormEvent) {
    e.preventDefault()
    const message = validate(t, 'register', 'password', password)
    setError(message)
    if (message) { document.getElementById(`${ids}-password`)?.focus(); return }
    setFormError(null); setBusy(true)
    try { await identityApi.resetPassword(linkEmail, linkToken, password); setDone(true) }
    catch (err) { setFormError(describeError(err, t, t.generic)) }
    finally { setBusy(false) }
  }

  let body
  if (!linkEmail || !linkToken) body = <p className="au-lead" role="alert">{t.badLink}</p>
  else if (done) body = <p className="au-lead" role="status">{t.resetDone}</p>
  else body = (
    <>
      <p className="au-lead">{t.resetBody}</p>
      <form onSubmit={(e) => void submit(e)} noValidate aria-busy={busy}>
        <input type="email" autoComplete="username" value={linkEmail} readOnly hidden />
        <PasswordField
          id={`${ids}-password`}
          label={t.newPassword}
          value={password}
          onChange={(v) => { setPassword(v); if (error && !validate(t, 'register', 'password', v)) setError(undefined) }}
          onBlur={(e) => setError(validate(t, 'register', 'password', e.target.value))}
          error={error}
          autoComplete="new-password"
          shown={shown}
          onToggleShown={() => setShown((s) => !s)}
        />
        <div className="form-err" role="alert" aria-live="assertive">{formError}</div>
        <Button type="submit" variant="primary" className="wide" busy={busy}>{busy ? t.resetting : t.resetButton}</Button>
      </form>
    </>
  )

  return (
    <>
      <h2 id={`${ids}-h2`}>{t.resetTitle}</h2>
      {body}
      <p className="au-switch"><Link className="au-link" to="/login">{t.back}</Link></p>
    </>
  )
}
