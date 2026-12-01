import { useCopy, defineCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { useTheme } from '@/shared/theme'

const COPY = defineCopy({
  en: { toLight: 'Switch to light theme', toDark: 'Switch to dark theme' },
  fr: { toLight: 'Passer au thème clair', toDark: 'Passer au thème sombre' },
})

export function ThemeToggle({ size = 20, className }: { size?: number; className?: string }) {
  const { scheme, pair, toggle } = useTheme()
  const t = useCopy(COPY)
  if (!pair) return null
  return (
    <button type="button" className={cx('tt-btn', className)} onClick={toggle} aria-label={scheme === 'dark' ? t.toLight : t.toDark} aria-pressed={scheme === 'light'}>
      <svg className={`tt is-${scheme}`} viewBox="0 0 24 24" width={size} height={size} aria-hidden="true" focusable="false">
        <g className="tt-sun">
          <circle cx="12" cy="12" r="4.2" fill="currentColor" />
          <g stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" fill="none">
            <line x1="12" y1="2.5" x2="12" y2="5" />
            <line x1="12" y1="19" x2="12" y2="21.5" />
            <line x1="2.5" y1="12" x2="5" y2="12" />
            <line x1="19" y1="12" x2="21.5" y2="12" />
            <line x1="5.3" y1="5.3" x2="7.1" y2="7.1" />
            <line x1="16.9" y1="16.9" x2="18.7" y2="18.7" />
            <line x1="18.7" y1="5.3" x2="16.9" y2="7.1" />
            <line x1="7.1" y1="16.9" x2="5.3" y2="18.7" />
          </g>
        </g>
        <path className="tt-moon" fill="currentColor" d="M20.6 14.2A9 9 0 1 1 9.8 3.4 7.2 7.2 0 0 0 20.6 14.2z" />
      </svg>
    </button>
  )
}
