import { useMemo, useState } from 'react'

import { OPTION_KEYS } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { useHotkeys } from '@/shared/lib/useHotkeys'
import { Button, OptionButton, type OptionState } from '@/shared/ui'

import { COPY } from '../copy'
import { GradeBar } from '../GradeBar'
import { ItemFooter } from './ItemFooter'
import { Reveal } from './Reveal'
import type { ViewProps } from './shared'

function shuffled<T>(list: T[]): T[] {
  const out = list.slice()
  for (let i = out.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1))
    ;[out[i], out[j]] = [out[j]!, out[i]!]
  }
  return out
}

export function McqView({ item, onDone }: ViewProps) {
  const options = useMemo(() => shuffled((item.payload.options ?? []).map((o, i) => ({ ...o, i }))), [item.payload.options])
  const t = useCopy(COPY)
  const multi = !!item.payload.selectAll
  const [picked, setPicked] = useState<Set<number>>(new Set())
  const [revealed, setRevealed] = useState(false)

  const correctSet = new Set(options.map((o, n) => (o.correct ? n : -1)).filter((n) => n >= 0))
  const right = revealed && correctSet.size === picked.size && [...picked].every((n) => correctSet.has(n))

  function choose(n: number) {
    if (revealed) return
    if (multi) {
      const next = new Set(picked)
      if (next.has(n)) next.delete(n)
      else next.add(n)
      setPicked(next)
    } else {
      setPicked(new Set([n]))
      setRevealed(true)
    }
  }

  useHotkeys((e) => {
    const idx = OPTION_KEYS.indexOf(e.key.toUpperCase() as (typeof OPTION_KEYS)[number])
    if (idx >= 0 && idx < options.length) { choose(idx); e.preventDefault() }
    if (multi && e.key === 'Enter' && picked.size) { setRevealed(true); e.preventDefault() }
  }, !revealed)

  useHotkeys((e) => {
    if (e.key === 'Enter' || e.key === ' ') { onDone(1, false); e.preventDefault() }
  }, revealed && !right)

  function state(n: number): OptionState {
    if (!revealed) return picked.has(n) ? 'picked' : 'idle'
    if (correctSet.has(n)) return 'correct'
    if (picked.has(n)) return 'wrong'
    return 'dimmed'
  }

  return (
    <>
      <p className="study-kind">{multi ? t.views.selectAll : t.views.singleBest}</p>
      <h1 className="stem">{item.payload.stem}</h1>
      <div className="options">
        {options.map((o, n) => (
          <OptionButton key={o.i} letter={OPTION_KEYS[n] ?? String(n + 1)} state={state(n)} disabled={revealed} onClick={() => choose(n)} rationale={revealed ? o.rationale : undefined}>
            {o.text}
          </OptionButton>
        ))}
      </div>
      {!revealed && multi && (
        <div className="study-actions">
          <Button variant="primary" className="reveal-btn" disabled={!picked.size} onClick={() => setRevealed(true)}>{t.views.submit}</Button>
        </div>
      )}
      {revealed && (
        <>
          <p className={cx('verdict', right ? 'ok' : 'bad')} role="status">
            <svg className="verdict-mark" viewBox="0 0 24 24" width="22" height="22" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round">
              <circle cx="12" cy="12" r="10" />
              {right ? <path className="draw" d="M7 12.5l3.2 3.2L17 9" /> : <path className="draw" d="M8.5 8.5l7 7M15.5 8.5l-7 7" />}
            </svg>
            {right ? t.views.correct : t.views.incorrect}
          </p>
          {item.payload.teaching && (
            <div className="teaching reveal-in"><b>{t.views.keyPoint}</b>{item.payload.teaching}</div>
          )}
          {right ? (
            <GradeBar itemId={item.id} only={[2, 3, 4]} onGrade={(g) => onDone(g, true)} />
          ) : (
            <Reveal onClick={() => onDone(1, false)}>{t.views.next}</Reveal>
          )}
          <ItemFooter item={item} />
        </>
      )}
    </>
  )
}
