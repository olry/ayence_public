import { useState } from 'react'

import { learningApi } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { download } from '@/shared/lib/download'
import { errorText } from '@/shared/lib/format'
import { Button, FormMessage, Section } from '@/shared/ui'

import { COPY } from '../copy'

export function DataExport() {
  const t = useCopy(COPY)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function save() {
    setBusy(true); setError(null)
    try {
      download(await learningApi.exportCsv(), 'ayence-reviews.csv')
    } catch (err) {
      setError(errorText(err, t.generic))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Section title={t.exportTitle}>
      <p className="small faint">{t.exportLead}</p>
      <div className="form-actions"><Button busy={busy} onClick={() => void save()}>{t.exportButton}</Button></div>
      <FormMessage ok={false}>{error}</FormMessage>
    </Section>
  )
}
