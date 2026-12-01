import { useEffect, useState } from 'react'

import { useCopy, useLang } from '@/shared/i18n'

import { COPY } from './copy'
import { SLIDES, type Slide } from './slides'

const SLIDE_MS = 7000

function SlideView({ slide, from, className, hidden }: { slide: Slide; from: string; className: string; hidden?: boolean }) {
  return (
    <div className={`au-layer ${className}`} aria-hidden={hidden || undefined}>
      <div className="au-sample-head">
        <span className="au-kind">{slide.course} <span aria-hidden="true">·</span> <span className="au-kind-type">{slide.kind}</span></span>
        <span className="au-source">{from} {slide.source}</span>
      </div>
      {slide.body}
    </div>
  )
}

export function Slideshow() {
  const { lang } = useLang()
  const t = useCopy(COPY)
  const slides = SLIDES[lang]
  const count = slides.length
  const [state, setState] = useState<{ index: number; leaving: number | null }>({ index: 0, leaving: null })

  useEffect(() => {
    const timer = window.setInterval(() => setState((s) => ({ index: (s.index + 1) % count, leaving: s.index })), SLIDE_MS)
    return () => window.clearInterval(timer)
  }, [count])

  useEffect(() => {
    if (state.leaving === null) return
    const timer = window.setTimeout(() => setState((s) => ({ ...s, leaving: null })), 600)
    return () => window.clearTimeout(timer)
  }, [state.leaving, state.index])

  const current = slides[state.index]
  const leaving = state.leaving !== null ? slides[state.leaving] : undefined
  return (
    <section className="au-sample" aria-label={t.examples}>
      <div className="au-stage" aria-live="off">
        {leaving && <SlideView key={`out-${lang}-${state.leaving}`} slide={leaving} from={t.from} className="is-out" hidden />}
        {current && <SlideView key={`in-${lang}-${state.index}`} slide={current} from={t.from} className="is-in" />}
      </div>
      <div className="au-timer" aria-hidden="true"><span key={state.index} /></div>
    </section>
  )
}
