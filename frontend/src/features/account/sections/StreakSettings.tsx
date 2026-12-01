import { useEffect, useState } from 'react'

import { useSaveStreak, useStreak } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { Button, Field, FormMessage, Section, TextField } from '@/shared/ui'

import { COPY } from '../copy'
import { useSubmit } from '../useSubmit'

const WEEK = [3, 4, 5, 6, 7]

export function StreakSettings() {
  const t = useCopy(COPY)
  const streak = useStreak()
  const save = useSaveStreak()
  const [target, setTarget] = useState(5)
  const [from, setFrom] = useState('')
  const [until, setUntil] = useState('')

  useEffect(() => {
    if (!streak.data) return
    setTarget(streak.data.weeklyTarget); setFrom(streak.data.pausedFrom ?? ''); setUntil(streak.data.pausedUntil ?? '')
  }, [streak.data])

  const paused = !!streak.data?.pausedFrom
  const unchanged = !!streak.data && target === streak.data.weeklyTarget && from === (streak.data.pausedFrom ?? '') && until === (streak.data.pausedUntil ?? '')

  const s = useSubmit(async () => {
    await save.mutateAsync(from && until ? { weeklyTarget: target, pausedFrom: from, pausedUntil: until } : { weeklyTarget: target, clearPause: true })
    return t.saved
  }, t.generic)

  return (
    <Section title={t.streakTitle}>
      <p className="small faint">{t.streakLead}</p>
      <form onSubmit={(e) => void s.run(e)} noValidate>
        <div className="form-row stack-sm">
          <Field id="streak-target" label={t.weeklyTarget} hint={t.weeklyTargetHint}>
            <select id="streak-target" value={target} onChange={(e) => setTarget(Number(e.target.value))}>
              {WEEK.map((n) => <option key={n} value={n}>{t.daysAWeek(n)}</option>)}
            </select>
          </Field>
          <TextField id="streak-from" label={t.breakFrom} type="date" value={from} onChange={(e) => setFrom(e.target.value)} hint={t.breakHint} />
          <TextField id="streak-until" label={t.breakUntil} type="date" value={until} onChange={(e) => setUntil(e.target.value)} />
        </div>
        <div className="form-actions">
          <Button type="submit" disabled={unchanged || !streak.data} busy={s.busy}>{t.save}</Button>
          {paused && <Button variant="text" onClick={() => { setFrom(''); setUntil('') }} disabled={s.busy}>{t.endBreak}</Button>}
        </div>
        <FormMessage ok={s.message?.ok ?? true}>{s.message?.text}</FormMessage>
      </form>
    </Section>
  )
}
