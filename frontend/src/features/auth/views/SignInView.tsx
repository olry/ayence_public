import { useState, type FocusEvent, type FormEvent } from 'react'
import { Link } from 'react-router-dom'

import { useAuthConfig } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { TERMS_VERSION } from '@/shared/config'
import { useCopy, useLang } from '@/shared/i18n'
import { useTheme } from '@/shared/theme'
import { Button, GoogleMark, TextField, Turnstile } from '@/shared/ui'

import { COPY } from '../copy'
import { EmailField, PasswordField } from '../fields'
import { describeError, validate, type Errors, type Field, type Mode } from '../validate'

interface Props {
  ids: string
  mode: Mode
  onMode: (mode: Mode) => void
}

export function SignInView({ ids, mode, onMode }: Props) {
  const t = useCopy(COPY)
  const { lang } = useLang()
  const { scheme } = useTheme()
  const { login, register, googleStart } = useAuth()
  const config = useAuthConfig().data

  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [errors, setErrors] = useState<Errors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [captcha, setCaptcha] = useState<string | null>(null)
  const [captchaReset, setCaptchaReset] = useState(0)

  const captchaOn = mode === 'register' && config?.captcha.provider === 'turnstile'
  const registrationOpen = config?.registrationOpen !== false
  const values: Record<Field, string> = { name, email, password }

  function switchMode(next: Mode) {
    onMode(next); setErrors({}); setFormError(null)
  }

  function onBlur(field: Field) {
    return (e: FocusEvent<HTMLInputElement>) => setErrors((prev) => ({ ...prev, [field]: validate(t, mode, field, e.target.value) }))
  }

  function onEdit(field: Field, set: (value: string) => void) {
    return (value: string) => {
      set(value)
      setErrors((prev) => (prev[field] && !validate(t, mode, field, value) ? { ...prev, [field]: undefined } : prev))
    }
  }

  async function submit(e: FormEvent) {
    e.preventDefault()
    const fields: Field[] = mode === 'register' ? ['name', 'email', 'password'] : ['email', 'password']
    const next: Errors = {}
    for (const f of fields) {
      const message = validate(t, mode, f, values[f])
      if (message) next[f] = message
    }
    setErrors(next)
    const first = fields.find((f) => next[f])
    if (first) { setFormError(null); document.getElementById(`${ids}-${first}`)?.focus(); return }
    if (captchaOn && !captcha) { setFormError(t.vCaptcha); return }
    setFormError(null); setBusy(true)
    try {
      if (mode === 'login') await login(email.trim(), password)
      else await register({ email: email.trim(), password, displayName: name.trim(), termsVersion: TERMS_VERSION, lang, captchaToken: captcha ?? undefined })
    } catch (err) {
      if (captchaOn) { setCaptcha(null); setCaptchaReset((k) => k + 1) }
      setFormError(describeError(err, t, t.generic))
    } finally {
      setBusy(false)
    }
  }

  async function google() {
    if (!config?.google) { setFormError(t.googleOff); return }
    setFormError(null); setBusy(true)
    try { window.location.assign(await googleStart(lang, TERMS_VERSION)) }
    catch { setFormError(t.googleFailed); setBusy(false) }
  }

  const submitLabel = busy ? (mode === 'login' ? t.signingIn : t.creating) : (mode === 'login' ? t.signIn : t.createAccount)

  return (
    <>
      <h2 id={`${ids}-h2`}>{mode === 'login' ? t.signIn : t.createTitle}</h2>

      <Button className="wide au-google" onClick={() => void google()} disabled={busy}>
        <GoogleMark />
        {t.google}
      </Button>

      <div className="au-divider" role="separator" aria-label={t.orEmail}>
        <span>{t.orEmail}</span>
      </div>

      <form onSubmit={(e) => void submit(e)} noValidate aria-busy={busy}>
        {mode === 'register' && (
          <TextField id={`${ids}-name`} label={t.name} autoComplete="name" value={name} onChange={(e) => onEdit('name', setName)(e.target.value)} onBlur={onBlur('name')} error={errors.name} />
        )}
        <EmailField id={`${ids}-email`} value={email} onChange={onEdit('email', setEmail)} onBlur={onBlur('email')} error={errors.email} />
        <PasswordField
          id={`${ids}-password`}
          value={password}
          onChange={onEdit('password', setPassword)}
          onBlur={onBlur('password')}
          error={errors.password}
          autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
          shown={showPassword}
          onToggleShown={() => setShowPassword((s) => !s)}
          below={mode === 'register' ? 'hint' : 'forgot'}
        />

        {captchaOn && config && (
          <Turnstile siteKey={config.captcha.siteKey} theme={scheme} lang={lang} onToken={setCaptcha} resetKey={captchaReset} />
        )}

        <div className="form-err" role="alert" aria-live="assertive">{formError}</div>

        <Button type="submit" variant="primary" className="wide" busy={busy}>{submitLabel}</Button>

        <p className="au-legal">
          {t.legal1}<Link to="/terms" target="_blank" rel="noopener noreferrer">{t.terms}</Link>{t.legalAnd}<Link to="/privacy" target="_blank" rel="noopener noreferrer">{t.privacy}</Link>{t.legal2}
        </p>
      </form>

      {(registrationOpen || mode === 'register') && <p className="au-switch">
        {mode === 'login' ? (
          <>{t.newHere} <button type="button" className="au-link" onClick={() => switchMode('register')}>{t.createLink}</button></>
        ) : (
          <>{t.haveOne} <button type="button" className="au-link" onClick={() => switchMode('login')}>{t.signInLink}</button></>
        )}
      </p>}
    </>
  )
}
