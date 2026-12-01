import { useQueryClient } from '@tanstack/react-query'
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'

import { ApiError, identityApi, refreshOnce, setTokenSource } from '@/shared/api'
import type { RegisterInput, Session, User } from '@/shared/types'

type Status = 'loading' | 'anonymous' | 'authenticated'

interface AuthValue {
  status: Status
  user: User | null
  reconnecting: boolean
  login: (email: string, password: string) => Promise<void>
  register: (input: RegisterInput) => Promise<void>
  googleStart: (lang: string, termsVersion: string) => Promise<string>
  googleCallback: (code: string, state: string) => Promise<void>
  logout: () => Promise<void>
  updateUser: (user: User) => void
}

const AuthContext = createContext<AuthValue | null>(null)

const MAX_REFRESH_WAIT = 12 * 3600 * 1000
const MAX_RETRY_WAIT = 30_000

export function AuthProvider({ children }: { children: ReactNode }) {
  const qc = useQueryClient()
  const [status, setStatus] = useState<Status>('loading')
  const [user, setUser] = useState<User | null>(null)
  const token = useRef<string | null>(null)
  const expiresAt = useRef<number>(0)
  const started = useRef(false)
  const attempts = useRef(0)
  const retryTimer = useRef<number | undefined>(undefined)
  const [reconnecting, setReconnecting] = useState(false)

  const adopt = useCallback((s: Session) => {
    token.current = s.accessToken
    expiresAt.current = Date.parse(s.expiresAt)
    setUser(s.user)
    setStatus('authenticated')
  }, [])

  const drop = useCallback(() => {
    const hadSession = token.current !== null
    token.current = null
    setUser(null)
    setStatus('anonymous')
    if (hadSession) qc.clear()
  }, [qc])

  const refresh = useCallback(async () => {
    try {
      adopt(await identityApi.refresh())
      attempts.current = 0
      setReconnecting(false)
      return true
    } catch (err) {
      if (err instanceof ApiError && err.transient) {
        const wait = err.retryAfter ? err.retryAfter * 1000 : Math.min(MAX_RETRY_WAIT, 2000 * 2 ** attempts.current)
        attempts.current += 1
        window.clearTimeout(retryTimer.current)
        retryTimer.current = window.setTimeout(() => { void refreshOnce() }, wait)
        setReconnecting(true)
        return false
      }
      attempts.current = 0
      setReconnecting(false)
      drop()
      return false
    }
  }, [adopt, drop])
  useEffect(() => () => window.clearTimeout(retryTimer.current), [])

  useEffect(() => { setTokenSource({ get: () => token.current, refresh }) }, [refresh])
  useEffect(() => {
    if (started.current) return
    started.current = true
    void refreshOnce()
  }, [])

  useEffect(() => {
    if (status !== 'authenticated') return
    const delay = Math.min(MAX_REFRESH_WAIT, Math.max(5_000, expiresAt.current - Date.now() - 60_000))
    const timer = window.setTimeout(() => { void refreshOnce() }, delay)
    return () => window.clearTimeout(timer)
  }, [status, user])

  const value = useMemo<AuthValue>(() => ({
    status,
    user,
    reconnecting,
    login: async (email, password) => adopt(await identityApi.login(email, password)),
    register: async (input) => adopt(await identityApi.register(input)),
    googleStart: async (lang, termsVersion) => (await identityApi.googleStart(lang, termsVersion)).url,
    googleCallback: async (code, state) => adopt(await identityApi.googleCallback(code, state)),
    logout: async () => {
      try { await identityApi.logout() } finally { drop() }
    },
    updateUser: (u) => setUser(u),
  }), [status, user, reconnecting, adopt, drop])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthValue {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider')
  return ctx
}
