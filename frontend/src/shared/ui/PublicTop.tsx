import { Link } from 'react-router-dom'
import { BRAND } from '@/shared/brand'

import { defineCopy, useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'

import { BrandLogo } from './Icons'
import { LanguageSwitch } from './LanguageSwitch'
import { ThemeToggle } from './ThemeToggle'

const COPY = defineCopy({
  en: { home: `${BRAND.name} home` },
  fr: { home: `Accueil ${BRAND.name}` },
})

export function PublicTop({ className }: { className?: string }) {
  const t = useCopy(COPY)
  return (
    <div className={cx('pt', className)}>
      <Link className="pt-brand" to="/" aria-label={t.home}>
        <BrandLogo />
        <span className="pt-wordmark">{BRAND.name}</span>
      </Link>
      <div className="pt-prefs">
        <LanguageSwitch className="pt-lang" />
        <ThemeToggle className="pt-theme" />
      </div>
    </div>
  )
}
