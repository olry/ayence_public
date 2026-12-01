export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly code?: string,
    readonly details?: Record<string, unknown>,
    readonly retryAfter?: number,
  ) {
    super(message)
    this.name = 'ApiError'
  }

  get transient(): boolean {
    return this.status === 0 || this.status === 408 || this.status === 429 || this.status >= 500
  }
}

interface TokenSource {
  get: () => string | null
  refresh: () => Promise<boolean>
}

let tokens: TokenSource = { get: () => null, refresh: async () => false }
let inflight: Promise<boolean> | null = null

export function setTokenSource(source: TokenSource) {
  tokens = source
  inflight = null
}

export function refreshOnce(): Promise<boolean> {
  inflight ??= tokens.refresh().finally(() => { inflight = null })
  return inflight
}

type Query = Record<string, string | number | boolean | undefined>

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PATCH' | 'PUT' | 'DELETE'
  body?: unknown
  form?: FormData
  query?: Query
  anonymous?: boolean
  blob?: boolean
}

function withQuery(path: string, query?: Query) {
  if (!query) return path
  const s = new URLSearchParams()
  for (const [k, v] of Object.entries(query)) if (v !== undefined) s.set(k, String(v))
  const str = s.toString()
  return str ? `${path}?${str}` : path
}

async function send(path: string, options: RequestOptions): Promise<Response> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  const token = options.anonymous ? null : tokens.get()
  if (token) headers.Authorization = `Bearer ${token}`
  return fetch(withQuery(path, options.query), {
    method: options.method ?? 'GET',
    credentials: 'include',
    headers,
    body: options.form ?? (options.body === undefined ? undefined : JSON.stringify(options.body)),
  })
}

async function readError(response: Response, fallback: string): Promise<ApiError> {
  let message = fallback
  let code: string | undefined
  let details: Record<string, unknown> | undefined
  try {
    const body = (await response.json()) as { message?: string; code?: string } & Record<string, unknown>
    if (body.message) message = body.message
    code = body.code
    details = body
  } catch {
  }
  const after = Number(response.headers.get('Retry-After'))
  return new ApiError(message, response.status, code, details, Number.isFinite(after) && after > 0 ? after : undefined)
}

export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  let response: Response
  try {
    response = await send(path, options)
    if (response.status === 401 && !options.anonymous && (await refreshOnce())) response = await send(path, options)
  } catch {
    throw new ApiError(`Could not reach ${path}`, 0)
  }
  if (!response.ok) throw await readError(response, `${options.method ?? 'GET'} ${path} failed`)
  if (response.status === 204 || response.status === 202) return undefined as T
  if (options.blob) return (await response.blob()) as T
  return (await response.json()) as T
}
