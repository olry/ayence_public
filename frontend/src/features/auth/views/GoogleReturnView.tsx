import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'

import { useAuth } from '@/shared/auth'
import { useCopy } from '@/shared/i18n'

import { COPY } from '../copy'
import { describeError } from '../validate'

export function GoogleReturnView({ ids }: { ids: string }) {
  const t = useCopy(COPY)
  const { googleCallback } = useAuth()
  const [params] = useSearchParams()
  const [error, setError] = useState<string | null>(null)
  const started = useRef(false)

  useEffect(() => {
    if (started.current) return
    started.current = true
    const code = params.get('code')
    const state = params.get('state')
    if (params.get('error') === 'access_denied') { setError(t.googleDenied); return }
    if (!code || !state) { setError(t.googleGeneric); return }
    googleCallback(code, state).catch((err: unknown) => setError(describeError(err, t, t.googleGeneric)))
  }, [params, googleCallback, t])

  return (
    <>
      <h2 id={`${ids}-h2`}>{t.googleTitle}</h2>
      {error ? <p className="form-err" role="alert">{error}</p> : <p className="au-lead" role="status">{t.googleWait}</p>}
      <p className="au-switch"><Link className="au-link" to="/login">{t.back}</Link></p>
    </>
  )
}
