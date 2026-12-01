import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { ApiError, request, setTokenSource } from './client'

function reply(status: number, body?: unknown) {
  return new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
}

describe('request', () => {
  const fetchMock = vi.fn<typeof fetch>()
  beforeEach(() => { vi.stubGlobal('fetch', fetchMock); fetchMock.mockReset() })
  afterEach(() => { vi.unstubAllGlobals(); setTokenSource({ get: () => null, refresh: async () => false }) })

  it('sends the bearer token and parses JSON', async () => {
    setTokenSource({ get: () => 'tok', refresh: async () => false })
    fetchMock.mockResolvedValueOnce(reply(200, { ok: 1 }))
    await expect(request<{ ok: number }>('/api/x')).resolves.toEqual({ ok: 1 })
    const init = fetchMock.mock.calls[0]?.[1] as RequestInit
    expect((init.headers as Record<string, string>).Authorization).toBe('Bearer tok')
    expect(init.credentials).toBe('include')
  })

  it('refreshes once on 401 and retries', async () => {
    const refresh = vi.fn(async () => true)
    setTokenSource({ get: () => 'old', refresh })
    fetchMock.mockResolvedValueOnce(reply(401)).mockResolvedValueOnce(reply(200, { fresh: true }))
    await expect(request('/api/x')).resolves.toEqual({ fresh: true })
    expect(refresh).toHaveBeenCalledTimes(1)
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('shares one refresh between concurrent 401s', async () => {
    let resolveRefresh: (ok: boolean) => void = () => {}
    const refresh = vi.fn(() => new Promise<boolean>((r) => { resolveRefresh = r }))
    setTokenSource({ get: () => 'old', refresh })
    fetchMock.mockResolvedValueOnce(reply(401)).mockResolvedValueOnce(reply(401)).mockResolvedValueOnce(reply(401))
      .mockResolvedValueOnce(reply(200, { a: 1 })).mockResolvedValueOnce(reply(200, { b: 2 })).mockResolvedValueOnce(reply(200, { c: 3 }))
    const all = Promise.all([request('/api/a'), request('/api/b'), request('/api/c')])
    await Promise.resolve(); await Promise.resolve(); await Promise.resolve()
    resolveRefresh(true)
    await expect(all).resolves.toEqual([{ a: 1 }, { b: 2 }, { c: 3 }])
    expect(refresh).toHaveBeenCalledTimes(1)
  })

  it('does not refresh for anonymous calls', async () => {
    const refresh = vi.fn(async () => true)
    setTokenSource({ get: () => null, refresh })
    fetchMock.mockResolvedValueOnce(reply(401, { message: 'no', code: 'invalid_credentials' }))
    await expect(request('/api/login', { anonymous: true, method: 'POST', body: {} })).rejects.toMatchObject({ status: 401, code: 'invalid_credentials' })
    expect(refresh).not.toHaveBeenCalled()
  })

  it('serialises the query string and drops undefined', async () => {
    fetchMock.mockResolvedValueOnce(reply(200, []))
    await request('/api/q', { query: { course: undefined, limit: 8 } })
    expect(fetchMock.mock.calls[0]?.[0]).toBe('/api/q?limit=8')
  })

  it('turns a network failure into status 0', async () => {
    fetchMock.mockRejectedValueOnce(new TypeError('offline'))
    await expect(request('/api/x')).rejects.toBeInstanceOf(ApiError)
    await expect(request('/api/x')).rejects.toMatchObject({ status: 0 })
  })

  it('returns undefined for 204', async () => {
    fetchMock.mockResolvedValueOnce(new Response(null, { status: 204 }))
    await expect(request('/api/x', { method: 'DELETE' })).resolves.toBeUndefined()
  })
})
