import { useEffect, useRef, useState } from 'react'

import { OPTION_KEYS } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { useHotkeys } from '@/shared/lib/useHotkeys'
import { Button, Notice, OptionButton, ProgressRail } from '@/shared/ui'

import { COPY } from './copy'
import type { Running } from './useExam'

interface Props {
  run: Running
  onChange: (r: Running) => void
  onFinish: (r: Running) => void
  failed: boolean
}

function Clock({ ms }: { ms: number }) {
  const s = Math.ceil(ms / 1000)
  return <span className="clock"><span className="num">{Math.floor(s / 60)}</span>:<span className="num">{String(s % 60).padStart(2, '0')}</span></span>
}

export function ExamRunner({ run, onChange, onFinish, failed }: Props) {
  const t = useCopy(COPY)
  const it = run.items[run.i]
  const picked = (it && run.picks.get(it.id)) ?? new Set<number>()
  const multi = !!it?.payload.selectAll
  const last = run.i + 1 >= run.items.length
  const [now, setNow] = useState(() => Date.now())
  const handedIn = useRef(false)
  const left = Math.max(0, run.deadline - now)

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [])

  useEffect(() => {
    if (left > 0 || handedIn.current) return
    handedIn.current = true
    onFinish(run)
  }, [left, run, onFinish])

  function pick(n: number) {
    if (!it || left === 0) return
    const next = new Map(run.picks)
    const set = new Set(multi ? picked : [])
    if (multi && set.has(n)) set.delete(n)
    else set.add(n)
    next.set(it.id, set)
    onChange({ ...run, picks: next })
  }

  function next() {
    if (last || left === 0) onFinish(run)
    else onChange({ ...run, i: run.i + 1 })
  }

  useHotkeys((e) => {
    const idx = OPTION_KEYS.indexOf(e.key.toUpperCase() as (typeof OPTION_KEYS)[number])
    if (it && idx >= 0 && idx < (it.payload.options?.length ?? 0)) { pick(idx); e.preventDefault() }
    if (e.key === 'Enter' && picked.size) { next(); e.preventDefault() }
  })

  if (!it) return null
  return (
    <div className="session">
      <ProgressRail value={run.i / run.items.length} left={`${run.i + 1} / ${run.items.length}`} right={<>{multi ? t.multi : t.single} · <Clock ms={left} /> {t.timeLeft}</>} />
      <div className="study-card" key={it.id}>
        <h1 className="stem">{it.payload.stem}</h1>
        <div className="options">
          {(it.payload.options ?? []).map((o, n) => (
            <OptionButton key={n} letter={OPTION_KEYS[n] ?? String(n + 1)} state={picked.has(n) ? 'picked' : 'idle'} onClick={() => pick(n)}>{o.text}</OptionButton>
          ))}
        </div>
        {left === 0 && !failed && <Notice className="small">{t.timeUp}</Notice>}
        {failed && <Notice tone="bad" className="small">{t.submitError}</Notice>}
        <div className="study-actions">
          <Button variant="primary" className="reveal-btn" disabled={!picked.size && left > 0 && !failed} onClick={next}>{last || left === 0 ? t.finishMark : t.nextQ}</Button>
        </div>
      </div>
    </div>
  )
}
