import { useEffect, useState } from 'react'

import { useLearningSettings, useSaveLearningSettings } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { Button, Def, Defs, Field, FormMessage, Section } from '@/shared/ui'

import { COPY } from '../copy'
import { useSubmit } from '../useSubmit'

const TARGETS = [15, 20, 30, 45, 60, 90]
const RETENTIONS = [0.8, 0.85, 0.9, 0.95]
const NEW_PER_DAY = [0, 5, 10, 15, 25, 40, 60]

export function StudySettings() {
  const t = useCopy(COPY)
  const settings = useLearningSettings()
  const save = useSaveLearningSettings()
  const [target, setTarget] = useState(30)
  const [retention, setRetention] = useState(0.9)
  const [fresh, setFresh] = useState(25)

  useEffect(() => {
    if (!settings.data) return
    setTarget(settings.data.dailyTargetMinutes); setRetention(settings.data.requestedRetention); setFresh(settings.data.newPerDay)
  }, [settings.data])

  const unchanged = !!settings.data && target === settings.data.dailyTargetMinutes && retention === settings.data.requestedRetention && fresh === settings.data.newPerDay
  const s = useSubmit(async () => {
    await save.mutateAsync({ dailyTargetMinutes: target, requestedRetention: retention, newPerDay: fresh })
    return t.saved
  }, t.generic)

  return (
    <Section title={t.studyDefaults}>
      <p className="small faint">{t.studyLead}</p>
      <form onSubmit={(e) => void s.run(e)} noValidate>
        <div className="form-row stack-sm">
          <Field id="study-target" label={t.dailyTarget} hint={t.dailyTargetHint}>
            <select id="study-target" value={target} onChange={(e) => setTarget(Number(e.target.value))}>
              {TARGETS.map((m) => <option key={m} value={m}>{t.minutes(m)}</option>)}
            </select>
          </Field>
          <Field id="study-retention" label={t.retention} hint={t.retentionHint}>
            <select id="study-retention" value={retention} onChange={(e) => setRetention(Number(e.target.value))}>
              {RETENTIONS.map((r) => <option key={r} value={r}>{Math.round(r * 100)}%</option>)}
            </select>
          </Field>
          <Field id="study-new" label={t.newPerDay} hint={t.newPerDayHint}>
            <select id="study-new" value={fresh} onChange={(e) => setFresh(Number(e.target.value))}>
              {NEW_PER_DAY.map((n) => <option key={n} value={n}>{n}</option>)}
            </select>
          </Field>
        </div>
        <div className="form-actions">
          <Button type="submit" disabled={unchanged || !settings.data} busy={s.busy}>{t.save}</Button>
        </div>
        <FormMessage ok={s.message?.ok ?? true}>{s.message?.text}</FormMessage>
      </form>
      <Defs className="stack">
        <Def term={t.algorithm}>FSRS-4.5</Def>
        <Def term={t.maxReviews}>200</Def>
        <Def term={t.maxInterval}>{t.days(365)}</Def>
      </Defs>
    </Section>
  )
}
