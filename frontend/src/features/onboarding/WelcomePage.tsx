import { useId, useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'

import { identityApi, learningApi, useCreateCourse } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy, useLang } from '@/shared/i18n'
import { domainCourse } from '@/shared/lib/domains'
import { pendingReturn } from '@/shared/lib/storage'
import type { ProfilePatch } from '@/shared/types'
import { Button, DomainSelect, Field, FormMessage, Grow, PublicFrame, TextField } from '@/shared/ui'

import { COPY } from './copy'
import './welcome.css'

type Step = 1 | 2

export function WelcomePage() {
  const { user, updateUser } = useAuth()
  const { lang } = useLang()
  const t = useCopy(COPY)
  const navigate = useNavigate()
  const ids = useId()
  const createCourse = useCreateCourse()

  const [step, setStep] = useState<Step>(1)
  const [name, setName] = useState(user?.displayName ?? '')
  const [domain, setDomain] = useState(user?.domain ?? '')
  const [field, setField] = useState(user?.field ?? '')
  const [school, setSchool] = useState(user?.school ?? '')
  const [course, setCourse] = useState('')
  const [days, setDays] = useState(5)
  const [courseTouched, setCourseTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  if (user?.onboarded) return <Navigate to={pendingReturn() ?? '/'} replace />

  const other = domain === 'other'
  const courseValue = courseTouched ? course : (domainCourse(domain, lang) || field.trim())

  function next(e: FormEvent) {
    e.preventDefault()
    if (name.trim().length === 0) { setError(t.vName); document.getElementById(`${ids}-name`)?.focus(); return }
    if (!domain) { setError(t.vDomain); document.getElementById(`${ids}-domain`)?.focus(); return }
    if (other && field.trim().length === 0) { setError(t.vOther); document.getElementById(`${ids}-field`)?.focus(); return }
    setError(null); setStep(2)
  }

  async function finish(skip: boolean) {
    setError(null); setBusy(true)
    try {
      if (!skip && courseValue.trim().length > 0) await createCourse.mutateAsync({ name: courseValue.trim(), subject: domain, language: lang })
      try { await learningApi.saveStreak({ weeklyTarget: days }) } catch { }
      const patch: ProfilePatch = { domain, field: field.trim(), school: school.trim(), onboarded: true }
      if (name.trim().length > 0) patch.displayName = name.trim()
      updateUser(await identityApi.updateProfile(patch))
      navigate(pendingReturn() ?? '/', { replace: true })
    } catch (err) {
      setError(err instanceof Error ? err.message : t.generic)
      setBusy(false)
    }
  }

  return (
    <PublicFrame className="wl">
      <main className="wl-main">
        <div className="wl-rule" aria-hidden="true" />
        <Grow swapKey={`step-${step}`}>
          <div className="wl-progress">
            <p className="wl-step">{t.step(step)}</p>
            <div className="wl-bar" role="progressbar" aria-valuemin={0} aria-valuemax={2} aria-valuenow={step} aria-label={t.step(step)}>
              <span style={{ width: `${(step / 2) * 100}%` }} />
            </div>
          </div>

          {step === 1 && (
            <>
              <h1>{t.title1}</h1>
              <p className="wl-lead">{t.lead1}</p>

              <form onSubmit={next} noValidate>
                <div className="wl-group">
                  <TextField id={`${ids}-name`} label={t.name} value={name} onChange={(e) => setName(e.target.value)} autoComplete="name" maxLength={80} aria-invalid={error === t.vName || undefined} />
                </div>

                <div className="wl-group">
                  <Field id={`${ids}-domain`} label={t.domain}>
                    <DomainSelect id={`${ids}-domain`} value={domain} onChange={(code) => { setDomain(code); if (error === t.vDomain) setError(null) }} required invalid={error === t.vDomain} />
                  </Field>
                  {other && (
                    <TextField id={`${ids}-field`} className="wl-other" label={t.other} hint={t.otherHint} value={field} onChange={(e) => setField(e.target.value)} maxLength={80} aria-invalid={error === t.vOther || undefined} autoFocus />
                  )}
                </div>

                <div className="wl-group">
                  <TextField id={`${ids}-school`} label={t.school} hint={t.schoolHint} value={school} onChange={(e) => setSchool(e.target.value)} maxLength={120} placeholder={t.schoolPlaceholder} autoComplete="organization" />
                </div>

                <FormMessage ok={false} className="wl-err">{error}</FormMessage>

                <Button type="submit" variant="primary" className="wide wl-primary">{t.continue}</Button>
                <p className="wl-skip"><Button variant="text" onClick={() => void finish(true)} disabled={busy}>{t.skip}</Button></p>
              </form>
            </>
          )}

          {step === 2 && (
            <>
              <h1>{t.title2}</h1>
              <p className="wl-lead">{t.lead2}</p>
              <form onSubmit={(e) => { e.preventDefault(); void finish(false) }} noValidate aria-busy={busy}>
                <div className="wl-group">
                  <TextField id={`${ids}-course`} label={t.course} value={courseValue} onChange={(e) => { setCourseTouched(true); setCourse(e.target.value) }} maxLength={120} />
                  <Field id={`${ids}-days`} label={t.commitLabel} hint={t.commitHint}>
                    <select id={`${ids}-days`} value={days} onChange={(e) => setDays(Number(e.target.value))}>
                      {[3, 4, 5, 6, 7].map((n) => <option key={n} value={n}>{t.daysAWeek(n)}</option>)}
                    </select>
                  </Field>
                </div>
                <FormMessage ok={false} className="wl-err">{error}</FormMessage>
                <Button type="submit" variant="primary" className="wide wl-primary" busy={busy}>{busy ? t.starting : t.commit}</Button>
                <p className="wl-skip">
                  <Button variant="text" onClick={() => void finish(true)} disabled={busy}>{t.skip}</Button>
                  <Button variant="text" onClick={() => { setError(null); setStep(1) }} disabled={busy}>{t.back}</Button>
                </p>
              </form>
            </>
          )}
        </Grow>
        <div className="wl-rule" aria-hidden="true" />
      </main>
    </PublicFrame>
  )
}
