import { useQueryClient } from '@tanstack/react-query'
import { useRef, useState } from 'react'

import { keys, libraryApi } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { download } from '@/shared/lib/download'
import { errorText } from '@/shared/lib/format'
import type { Course } from '@/shared/types'
import { Button, FormMessage } from '@/shared/ui'

import { COPY } from './copy'

export function AnkiActions({ course }: { course: Course | undefined }) {
  const t = useCopy(COPY)
  const qc = useQueryClient()
  const input = useRef<HTMLInputElement>(null)
  const [busy, setBusy] = useState<'import' | 'export' | null>(null)
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null)

  async function onPick(list: FileList | null) {
    const file = list?.[0]
    if (!file || !course) return
    setMessage(null); setBusy('import')
    try {
      const r = await libraryApi.importAnki(course.id, file)
      await qc.invalidateQueries({ queryKey: keys.library.all })
      setMessage({ ok: true, text: t.anki.imported(r.items, r.topics, r.rejected.length) })
    } catch (err) {
      setMessage({ ok: false, text: errorText(err, t.anki.importFailed) })
    } finally {
      setBusy(null)
      if (input.current) input.current.value = ''
    }
  }

  async function onExport() {
    if (!course) return
    setMessage(null); setBusy('export')
    try {
      download(await libraryApi.exportAnki(course.id), `${course.name}.apkg`)
    } catch (err) {
      setMessage({ ok: false, text: errorText(err, t.anki.exportFailed) })
    } finally {
      setBusy(null)
    }
  }

  if (!course) return null
  return (
    <div className="anki">
      <input ref={input} type="file" accept=".apkg" hidden onChange={(e) => void onPick(e.target.files)} />
      <div className="form-actions">
        <Button busy={busy === 'import'} disabled={busy !== null} onClick={() => input.current?.click()}>{t.anki.import}</Button>
        <Button variant="text" busy={busy === 'export'} disabled={busy !== null} onClick={() => void onExport()}>{t.anki.export}</Button>
      </div>
      <FormMessage ok={message?.ok ?? true}>{message?.text}</FormMessage>
    </div>
  )
}
