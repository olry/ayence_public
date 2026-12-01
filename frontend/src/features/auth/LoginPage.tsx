import { useId, useState } from 'react'
import { Navigate, useLocation } from 'react-router-dom'

import { useAuth } from '@/shared/auth'
import { feature } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { pendingReturn } from '@/shared/lib/storage'
import { Grow, PublicTop } from '@/shared/ui'

import './auth.css'
import { COPY } from './copy'
import { Slideshow } from './Slideshow'
import type { Mode } from './validate'
import { ForgotView } from './views/ForgotView'
import { GoogleReturnView } from './views/GoogleReturnView'
import { ResetView } from './views/ResetView'
import { SignInView } from './views/SignInView'
import { VerifyView } from './views/VerifyView'

type AuthView = 'auth' | 'forgot' | 'reset' | 'verify' | 'google'

export function LoginPage({ view = 'auth' }: { view?: AuthView }) {
  const { status } = useAuth()
  const location = useLocation()
  const t = useCopy(COPY)
  const ids = useId()
  const [mode, setMode] = useState<Mode>('login')

  if (status === 'authenticated' && (view === 'auth' || view === 'google')) {
    const to = (location.state as { from?: string } | null)?.from ?? pendingReturn() ?? '/'
    return <Navigate to={to} replace />
  }

  return (
    <div className="public au">
      <div className="public-frame au-frame">
        <PublicTop className="au-top" />

        <section className="au-pitch" aria-labelledby={`${ids}-h1`}>
          <h1 id={`${ids}-h1`}>{t.h1}</h1>
          <p className="au-sub">{t.sub}</p>
          <p>{t.body}</p>
          {feature('assistant') && <p className="au-byo">{t.byo}</p>}
          <Slideshow />
        </section>

        <section className="au-panel" aria-labelledby={`${ids}-h2`}>
          <div className="au-card">
            <Grow swapKey={`${view}-${mode}`}>
              {view === 'auth' && <SignInView ids={ids} mode={mode} onMode={setMode} />}
              {view === 'forgot' && <ForgotView ids={ids} />}
              {view === 'reset' && <ResetView ids={ids} />}
              {view === 'verify' && <VerifyView ids={ids} />}
              {view === 'google' && <GoogleReturnView ids={ids} />}
            </Grow>
          </div>
        </section>
      </div>
    </div>
  )
}
