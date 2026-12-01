import { useEffect, useRef } from 'react'

interface TurnstileApi {
  render: (el: HTMLElement, options: Record<string, unknown>) => string
  reset: (id: string) => void
  remove: (id: string) => void
}

declare global {
  interface Window { turnstile?: TurnstileApi; __turnstileReady?: () => void }
}

const SRC = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit&onload=__turnstileReady'
let loading: Promise<TurnstileApi> | null = null

function load(): Promise<TurnstileApi> {
  if (window.turnstile) return Promise.resolve(window.turnstile)
  loading ??= new Promise((resolve, reject) => {
    window.__turnstileReady = () => resolve(window.turnstile!)
    const s = document.createElement('script')
    s.src = SRC
    s.async = true
    s.referrerPolicy = 'strict-origin-when-cross-origin'
    s.onerror = () => { loading = null; reject(new Error('turnstile failed to load')) }
    document.head.appendChild(s)
  })
  return loading
}

interface Props {
  siteKey: string
  theme: 'dark' | 'light'
  lang: string
  onToken: (token: string | null) => void
  resetKey?: number
  className?: string
}

export function Turnstile({ siteKey, theme, lang, onToken, resetKey = 0, className = 'captcha' }: Props) {
  const host = useRef<HTMLDivElement>(null)
  const widget = useRef<string | null>(null)
  const latest = useRef(onToken)
  latest.current = onToken

  useEffect(() => {
    let cancelled = false
    void load().then((ts) => {
      if (cancelled || !host.current) return
      widget.current = ts.render(host.current, {
        sitekey: siteKey,
        theme,
        language: lang,
        size: 'flexible',
        appearance: 'interaction-only',
        callback: (token: string) => latest.current(token),
        'expired-callback': () => latest.current(null),
        'error-callback': () => latest.current(null),
      })
    }).catch(() => latest.current(null))
    return () => {
      cancelled = true
      if (widget.current && window.turnstile) { try { window.turnstile.remove(widget.current) } catch { } }
      widget.current = null
    }
  }, [siteKey, theme, lang])

  useEffect(() => {
    if (resetKey > 0 && widget.current && window.turnstile) { window.turnstile.reset(widget.current); latest.current(null) }
  }, [resetKey])

  return <div ref={host} className={className} />
}
