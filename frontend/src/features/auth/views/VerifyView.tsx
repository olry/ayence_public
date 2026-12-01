import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'

import { identityApi } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy } from '@/shared/i18n'

import { COPY } from '../copy'

export function VerifyView({ ids }: { ids: string }) {
  const t = useCopy(COPY)
  const { status } = useAuth()
  const [params] = useSearchParams()
  const email = params.get('email') ?? ''
  const token = params.get('token') ?? ''
  const [state, setState] = useState<'working' | 'ok' | 'failed'>('working')
  const sent = useRef<string | null>(null)

  useEffect(() => {
    if (!email || !token) { setState('failed'); return }
    if (sent.current === token) return
    sent.current = token
    setState('working')
    identityApi.verifyEmail(email, token).then(() => setState('ok')).catch(() => setState('failed'))
  }, [email, token])

  return (
    <>
      <h2 id={`${ids}-h2`}>{t.verifyTitle}</h2>
      <p className="au-lead" role="status">{state === 'working' ? t.verifying : state === 'ok' ? t.verifyDone : t.verifyFailed}</p>
      <p className="au-switch">
        {status === 'authenticated' ? <Link className="au-link" to="/">{t.continueLink}</Link> : <Link className="au-link" to="/login">{t.back}</Link>}
      </p>
    </>
  )
}
