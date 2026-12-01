import { useState, type FormEvent } from 'react'

import { errorText } from '@/shared/lib/format'

export function useSubmit(action: () => Promise<string>, generic: string) {
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null)
  async function run(e: FormEvent) {
    e.preventDefault()
    setBusy(true); setMessage(null)
    try { setMessage({ ok: true, text: await action() }) }
    catch (err) { setMessage({ ok: false, text: errorText(err, generic) }) }
    finally { setBusy(false) }
  }
  return { busy, run, message }
}
