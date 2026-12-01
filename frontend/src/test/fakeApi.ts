import { vi } from 'vitest'

import { TERMS_VERSION } from '@/shared/config'
import type { Session, User } from '@/shared/types'

export const USER: User = {
  id: 'u1', email: 'a@b.co', displayName: 'Sam', plan: 'free', createdAt: '2026-01-01T00:00:00Z',
  emailConfirmed: true, hasPassword: true, domain: 'nursing', field: null, school: null, onboarded: true, passwordChangedAt: '2026-06-01T00:00:00Z', acceptedTermsVersion: TERMS_VERSION,
}
export const SESSION: Session = { accessToken: 'tok', expiresAt: '2099-01-01T00:00:00Z', user: USER }

type Handler = (init: RequestInit | undefined) => { status?: number; body?: unknown }

export function fakeApi(routes: Record<string, Handler | unknown>) {
  const calls: string[] = []
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const path = new URL(String(input), 'http://localhost').pathname
    calls.push(`${init?.method ?? 'GET'} ${path}`)
    const route = routes[path]
    if (route === undefined) return new Response(JSON.stringify({ message: `no route for ${path}` }), { status: 404 })
    const out = typeof route === 'function' ? (route as Handler)(init) : { body: route }
    const status = out.status ?? 200
    return new Response(status === 204 ? null : JSON.stringify(out.body ?? null), { status, headers: { 'Content-Type': 'application/json' } })
  })
  vi.stubGlobal('fetch', fetchMock)
  return { calls, fetchMock }
}
