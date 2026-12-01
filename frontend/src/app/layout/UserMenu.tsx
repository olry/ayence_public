import { useEffect, useId, useRef, useState } from 'react'
import { NavLink } from 'react-router-dom'

import { useAuth } from '@/shared/auth'
import { useCopy, useLang } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { domainLabel } from '@/shared/lib/domains'
import { IconChevronDown, IconSettings, IconSignOut } from '@/shared/ui'

import { COPY } from './copy'

function initials(name: string | null | undefined) {
  return (name ?? '').split(/\s+/).filter(Boolean).slice(0, 2).map((p) => p[0]!.toUpperCase()).join('') || '·'
}

export function UserMenu({ onNavigate }: { onNavigate: () => void }) {
  const { user, logout } = useAuth()
  const { lang } = useLang()
  const t = useCopy(COPY)
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  const id = useId()

  useEffect(() => {
    if (!open) return
    const onDown = (e: MouseEvent) => { if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false) }
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') setOpen(false) }
    document.addEventListener('mousedown', onDown)
    document.addEventListener('keydown', onKey)
    return () => { document.removeEventListener('mousedown', onDown); document.removeEventListener('keydown', onKey) }
  }, [open])

  const field = domainLabel(user?.domain, lang) || user?.field

  return (
    <div className="who" ref={ref}>
      {open && (
        <div className="who-menu" role="menu" id={id}>
          <div className="who-menu-head">
            <span className="who-menu-name">{user?.displayName}</span>
            <span className="who-menu-mail">{user?.email}</span>
          </div>
          <NavLink to="/settings" role="menuitem" className="who-item" onClick={() => { setOpen(false); onNavigate() }}>
            <IconSettings size={14} />
            {t.settings}
          </NavLink>
          <button type="button" role="menuitem" className="who-item danger" onClick={() => void logout()}>
            <IconSignOut size={14} />
            {t.signOut}
          </button>
        </div>
      )}
      <button type="button" className={cx('who-btn', open && 'open')} aria-haspopup="menu" aria-expanded={open} aria-controls={open ? id : undefined} aria-label={t.account} onClick={() => setOpen((o) => !o)}>
        <span className="avatar" aria-hidden="true">{initials(user?.displayName)}</span>
        <span className="who-name">
          {user?.displayName}
          {field && <span className="who-field">{t.field}: {field}</span>}
        </span>
        <IconChevronDown size={12} className="who-chevron" />
      </button>
    </div>
  )
}
