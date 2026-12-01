import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'

import { identityApi } from '@/shared/api'
import { useCopy, useLang } from '@/shared/i18n'
import { Button } from '@/shared/ui'

import { COPY } from '../copy'
import { EmailField } from '../fields'
import { describeError, validate } from '../validate'

export function ForgotView({ ids }: { ids: string }) {
  const t = useCopy(COPY)
  const { lang } = useLang()
  const [email, setEmail] = useState('')
  const [error, setError] = useState<string | undefined>()
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [sent, setSent] = useState(false)

  async function submit(e: FormEvent) {
    e.preventDefault()
    const message = validate(t, 'login', 'email', email)
    setError(message)
    if (message) { document.getElementById(`${ids}-email`)?.focus(); return }
    setFormError(null); setBusy(true)
    try { await identityApi.forgotPassword(email.trim(), lang); setSent(true) }
    catch (err) { setFormError(describeError(err, t, t.generic)) }
    finally { setBusy(false) }
  }

  return (
    <>
      <h2 id={`${ids}-h2`}>{t.forgotTitle}</h2>
      {sent ? <p className="au-lead" role="status">{t.forgotDone}</p> : (
        <>
          <p className="au-lead">{t.forgotBody}</p>
          <form onSubmit={(e) => void submit(e)} noValidate aria-busy={busy}>
            <EmailField id={`${ids}-email`} value={email} onChange={(v) => { setEmail(v); if (error && !validate(t, 'login', 'email', v)) setError(undefined) }} onBlur={(e) => setError(validate(t, 'login', 'email', e.target.value))} error={error} />
            <div className="form-err" role="alert" aria-live="assertive">{formError}</div>
            <Button type="submit" variant="primary" className="wide" busy={busy}>{busy ? t.sending : t.send}</Button>
          </form>
        </>
      )}
      <p className="au-switch"><Link className="au-link" to="/login">{t.back}</Link></p>
    </>
  )
}
