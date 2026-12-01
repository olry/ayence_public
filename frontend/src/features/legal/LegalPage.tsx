import { useEffect, useRef, useState, type MouseEvent } from 'react'
import { Link } from 'react-router-dom'

import { useAuth } from '@/shared/auth'
import { TERMS_VERSION } from '@/shared/config'
import { useCopy, useLang } from '@/shared/i18n'
import { dayLabel } from '@/shared/lib/format'
import { PublicFrame } from '@/shared/ui'

import { COPY } from './copy'
import { PRIVACY, TERMS, type Doc, type DocKey } from './documents'
import './legal.css'

const number = (i: number) => String(i + 1).padStart(2, '0')

function words(doc: Doc): number {
  const text = [doc.lead, ...doc.short, ...doc.sections.flatMap((s) => [s.title, ...s.blocks.flatMap((b) => (typeof b === 'string' ? [b] : b.list))])]
  return text.join(' ').split(/\s+/).filter(Boolean).length
}

export function LegalPage({ doc: key }: { doc: DocKey }) {
  const { lang } = useLang()
  const { status } = useAuth()
  const ui = useCopy(COPY)
  const doc = (key === 'terms' ? TERMS : PRIVACY)[lang]
  const other: DocKey = key === 'terms' ? 'privacy' : 'terms'

  const updated = dayLabel(TERMS_VERSION, ui.locale, { day: 'numeric', month: 'long', year: 'numeric' })
  const minutes = Math.max(1, Math.round(words(doc) / 200))

  const [active, setActive] = useState(doc.sections[0]?.id ?? '')
  const sectionEls = useRef(new Map<string, HTMLElement>())
  useEffect(() => {
    setActive(doc.sections[0]?.id ?? '')
    const io = new IntersectionObserver((entries) => {
      for (const e of entries) if (e.isIntersecting) setActive((e.target as HTMLElement).id)
    }, { rootMargin: '-12% 0px -78% 0px' })
    for (const el of sectionEls.current.values()) io.observe(el)
    return () => io.disconnect()
  }, [doc])

  function jump(id: string) {
    return (e: MouseEvent) => {
      const el = sectionEls.current.get(id)
      if (!el) return
      e.preventDefault()
      el.scrollIntoView({ behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth', block: 'start' })
      history.replaceState(null, '', `#${id}`)
    }
  }

  return (
    <PublicFrame className="lg">
      <header className="lg-head">
        <nav className="lg-docs" aria-label={ui.documents}>
          <Link to="/terms" aria-current={key === 'terms' ? 'page' : undefined}>{ui.terms}</Link>
          <Link to="/privacy" aria-current={key === 'privacy' ? 'page' : undefined}>{ui.privacy}</Link>
        </nav>
        <h1>{doc.title}</h1>
        <p className="lg-lead">{doc.lead}</p>
        <p className="lg-meta">
          <span>{ui.version} {TERMS_VERSION}</span>
          <span>{ui.updated} {updated}</span>
          <span>{ui.read(minutes)}</span>
        </p>
      </header>

      <div className="lg-body">
        <aside className="lg-toc">
          <p className="lg-toc-title">{ui.contents}</p>
          <ol>
            {doc.sections.map((s, i) => (
              <li key={s.id}>
                <a href={`#${s.id}`} className={active === s.id ? 'is-active' : undefined} aria-current={active === s.id ? 'true' : undefined} onClick={jump(s.id)}>
                  <span className="lg-n">{number(i)}</span>{s.title}
                </a>
              </li>
            ))}
          </ol>
        </aside>

        <article className="lg-article">
          <section className="lg-short" aria-label={ui.inShort}>
            <p className="lg-short-title">{ui.inShort}</p>
            <ul>{doc.short.map((line) => <li key={line}>{line}</li>)}</ul>
          </section>

          {doc.sections.map((s, i) => (
            <section
              key={s.id}
              id={s.id}
              className="lg-section"
              ref={(el) => { if (el) sectionEls.current.set(s.id, el); else sectionEls.current.delete(s.id) }}
            >
              <h2><span className="lg-n">{number(i)}</span>{s.title}</h2>
              {s.blocks.map((b, j) => typeof b === 'string'
                ? <p key={j}>{b}</p>
                : <ul key={j}>{b.list.map((line) => <li key={line}>{line}</li>)}</ul>)}
            </section>
          ))}

          <footer className="lg-foot">
            <Link to={`/${other}`}>{ui.other[key]}</Link>
            {status === 'authenticated' ? <Link to="/">{ui.backApp}</Link> : <Link to="/login">{ui.backLogin}</Link>}
          </footer>
        </article>
      </div>
    </PublicFrame>
  )
}
