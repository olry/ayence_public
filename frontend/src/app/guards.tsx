import { lazy, Suspense, useEffect, type ReactElement } from 'react'
import { Navigate, useLocation } from 'react-router-dom'

import { useAuth } from '@/shared/auth'
import { TERMS_VERSION } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { clearReturn, rememberReturn } from '@/shared/lib/storage'

import { COPY } from './layout/copy'

const AcceptTermsPage = lazy(() => import('@/features/legal').then((m) => ({ default: m.AcceptTermsPage })))

export function RequireAuth({ children }: { children: ReactElement }) {
  const { status, reconnecting } = useAuth()
  const location = useLocation()
  const t = useCopy(COPY)
  if (status === 'loading') {
    return <div className="auth-wait" aria-busy="true">{reconnecting && <p className="auth-wait-note" role="status">{t.reconnecting}</p>}</div>
  }
  if (status === 'anonymous') {
    const from = location.pathname + location.search
    rememberReturn(from)
    return <Navigate to="/login" replace state={{ from }} />
  }
  return children
}

export function RequireTerms({ children }: { children: ReactElement }) {
  const { user } = useAuth()
  if (user && user.acceptedTermsVersion !== TERMS_VERSION) {
    return <Suspense fallback={<div className="auth-wait" aria-busy="true" />}><AcceptTermsPage /></Suspense>
  }
  return children
}

export function RequireOnboarded({ children }: { children: ReactElement }) {
  const { user } = useAuth()
  const location = useLocation()
  const onboarded = !user || user.onboarded
  useEffect(() => { if (onboarded) clearReturn() }, [onboarded])
  if (!onboarded) {
    rememberReturn(location.pathname + location.search)
    return <Navigate to="/welcome" replace />
  }
  return children
}
