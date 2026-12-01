import { Suspense, useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'

import { BRAND } from '@/shared/brand'
import { useCopy, useLang } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { ErrorBoundary, IconMenu, IconStats, IconStudy, IconToday, IconTopics, LanguageSwitch, Notice, ThemeToggle } from '@/shared/ui'

import { COPY } from './copy'
import { Sidebar } from './Sidebar'
import './shell.css'
import { VerifyBar } from './VerifyBar'

export function AppShell() {
  const [menuOpen, setMenuOpen] = useState(false)
  const { pathname } = useLocation()
  const { lang } = useLang()
  const t = useCopy(COPY)

  const where: Record<string, string> = {
    '/': t.today, '/study': t.study, '/study/session': t.study, '/cards': t.cards, '/materials': t.materials, '/topics': t.topics, '/exam': t.exam, '/stats': t.progress, '/anatomy': t.anatomy, '/settings': t.settings,
  }
  const today = useMemo(
    () => new Intl.DateTimeFormat(t.locale, { weekday: 'long', day: 'numeric', month: 'long' }).format(new Date()),
    [t.locale],
  )
  const tabs = [
    { to: '/', label: t.today, Icon: IconToday },
    { to: '/study', label: t.study, Icon: IconStudy },
    { to: '/topics', label: t.topics, Icon: IconTopics },
    { to: '/stats', label: t.progress, Icon: IconStats },
  ]

  useEffect(() => { setMenuOpen(false) }, [pathname])
  useEffect(() => {
    if (!menuOpen) return
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') setMenuOpen(false) }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [menuOpen])

  return (
    <div className="shell">
      <Sidebar open={menuOpen} onClose={() => setMenuOpen(false)} />

      <div className="main">
        <header className="topbar">
          <button type="button" className="icon-btn menu-btn" aria-label={t.menu} aria-expanded={menuOpen} onClick={() => setMenuOpen((open) => !open)}>
            <IconMenu />
          </button>
          <span className="where">{where[pathname] ?? BRAND.name}</span>
          <span className="date">{today}</span>
          <span className="topbar-rule" aria-hidden="true" />
          <LanguageSwitch />
          <ThemeToggle size={14} />
        </header>

        <VerifyBar />
        <main className="content">
          <ErrorBoundary lang={lang} resetKey={pathname}>
            <Suspense fallback={<Notice>…</Notice>}>
              <Outlet />
            </Suspense>
          </ErrorBoundary>
        </main>
      </div>

      <nav className="mobile-nav" aria-label={t.menu}>
        {tabs.map(({ to, label, Icon }) => (
          <NavLink key={to} to={to} end={to === '/'} className={({ isActive }) => cx(isActive && 'active')}>
            <Icon size={16} />
            {label}
          </NavLink>
        ))}
      </nav>
    </div>
  )
}
