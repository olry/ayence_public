import { useId, useRef, useState } from 'react'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { errorText } from '@/shared/lib/format'
import { Button } from '@/shared/ui'

import { COPY } from './copy'
import { Steps } from './FirstSteps'
import { useFirstCourse } from './useFirstCourse'

export function FirstCards() {
  const t = useCopy(COPY)
  const ids = useId()
  const ankiInput = useRef<HTMLInputElement>(null)
  const first = useFirstCourse()
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null)

  async function onAnki(list: FileList | null) {
    const file = list?.[0]
    if (!file) return
    setMessage(null); setBusy(true)
    try {
      const r = await first.importAnki(file)
      setMessage({ ok: true, text: t.imported(r.items) })
    } catch (err) {
      setMessage({ ok: false, text: errorText(err, t.importFailed) })
    } finally {
      setBusy(false)
      if (ankiInput.current) ankiInput.current.value = ''
    }
  }

  return (
    <div className="first">
      <h1>{t.firstCardsTitle}</h1>

      <Steps steps={[
        { label: t.stepDone, done: true, now: false, dim: false },
        { label: t.stepCards, done: false, now: true, dim: false },
        { label: t.stepQuestions, done: false, now: false, dim: true },
      ]} />

      <div className="first-cta">
        <Button variant="primary" to="/cards">{t.writeCards}</Button>
        <p className="first-cost" id={`${ids}-lead`}>{t.firstCardsLead}</p>
      </div>

      <hr className="first-rule" />

      <p className="first-how">
        <input ref={ankiInput} type="file" accept=".apkg" hidden onChange={(e) => void onAnki(e.target.files)} />
        <Button busy={busy} onClick={() => ankiInput.current?.click()} aria-describedby={`${ids}-anki`}>{busy ? t.importing : t.importAnki}</Button>
      </p>
      <p className="first-cost" id={`${ids}-anki`}>{t.ankiNote}</p>
      {message && <p className={cx('form-msg', message.ok ? 'ok' : 'bad')} role={message.ok ? undefined : 'alert'}>{message.text}</p>}
    </div>
  )
}
