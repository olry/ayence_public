import type { ComponentType } from 'react'
import { NavLink, useLocation } from 'react-router-dom'

import { useSummary } from '@/shared/api'
import { BRAND } from '@/shared/brand'
import { feature } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { BrandLogo, IconCards, IconClose, IconExam, IconMaterials, IconStats, IconStudy, IconToday, IconTopics, StateIcon, type ReviewState } from '@/shared/ui'

import { COPY } from './copy'
import { UserMenu } from './UserMenu'

interface NavItem {
  to: string
  label: string
  Icon: ComponentType<{ size?: number }>
}

interface SidebarProps {
  open: boolean
  onClose: () => void
}

const STATES: ReviewState[] = ['overdue', 'due', 'new', 'learning', 'almost', 'known']

export function Sidebar({ open, onClose }: SidebarProps) {
  const t = useCopy(COPY)
  const { pathname, search } = useLocation()
  const summary = useSummary()
  const s = summary.data
  const counts: Record<ReviewState, number | null> = {
    overdue: s?.overdueCount ?? null,
    due: s?.dueCount ?? null,
    new: s?.newCount ?? null,
    learning: s?.learningItems ?? null,
    almost: s?.almostItems ?? null,
    known: s?.solidItems ?? null,
  }
  const activeState = pathname === '/study/session' ? new URLSearchParams(search).get('state') : null

  const assistant = feature('assistant')
  const work: NavItem[] = [
    { to: '/', label: t.today, Icon: IconToday },
    { to: '/study', label: t.study, Icon: IconStudy },
    { to: '/cards', label: t.cards, Icon: IconCards },
    ...(assistant ? [{ to: '/materials', label: t.materials, Icon: IconMaterials }] : []),
    { to: '/topics', label: t.topics, Icon: IconTopics },
    ...(assistant ? [{ to: '/exam', label: t.exam, Icon: IconExam }] : []),
  ]

  const link = ({ to, label, Icon }: NavItem) => (
    <NavLink key={to} to={to} end={to === '/'} className={({ isActive }) => cx('nav-link', isActive && 'active')} onClick={onClose}>
      <Icon size={15} />
      <span className="nav-label">{label}</span>
    </NavLink>
  )

  return (
    <>
      <button type="button" className={cx('scrim', open && 'open')} aria-label={t.closeMenu} tabIndex={-1} onClick={onClose} />
      <aside className={cx('sidebar', open && 'open')} aria-hidden={!open && window.matchMedia('(max-width: 860px)').matches ? true : undefined}>
        <button type="button" className="icon-btn sidebar-close" aria-label={t.closeMenu} onClick={onClose}><IconClose /></button>
        <NavLink to="/" className="brand" onClick={onClose}><span className="brand-mark" aria-hidden="true"><BrandLogo size={20} /></span>{BRAND.name}</NavLink>

        <div className="nav-groups">
          <nav className="nav">{work.map(link)}</nav>

          <nav className="nav states" aria-label={t.reviewState}>
            <div className="nav-heading">{t.reviewState}</div>
            {STATES.map((state) => {
              const n = counts[state]
              return (
                <NavLink
                  key={state}
                  to={`/study/session?state=${state}`}
                  className={() => cx('nav-link', 'state-link', `state-${state}`, n === 0 && 'zero', activeState === state && 'active')}
                  aria-current={activeState === state ? 'page' : undefined}
                  title={t.stateHint[state]}
                  onClick={onClose}
                >
                  <StateIcon state={state} />
                  <span className="nav-label">{t.states[state]}</span>
                  <span className="nav-count num">{n ?? ''}</span>
                </NavLink>
              )
            })}
          </nav>

          <nav className="nav">{link({ to: '/stats', label: t.progress, Icon: IconStats })}</nav>
        </div>

        <UserMenu onNavigate={onClose} />
      </aside>
    </>
  )
}
