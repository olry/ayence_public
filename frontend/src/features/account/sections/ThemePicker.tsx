import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { useTheme } from '@/shared/theme'
import { Section } from '@/shared/ui'

import { COPY } from '../copy'

export function ThemePicker() {
  const t = useCopy(COPY)
  const { theme: current, themes, setTheme } = useTheme()

  return (
    <Section title={t.theme}>
      {themes.map((th) => th.fontsHref && <link key={th.id} rel="stylesheet" href={th.fontsHref} />)}
      <div className="themes" role="radiogroup" aria-label={t.theme}>
        {themes.map((th) => (
          <button key={th.id} type="button" role="radio" aria-checked={th.id === current.id} className={cx('theme-opt', th.id === current.id && 'on')} onClick={() => setTheme(th.id)}>
            <span className="theme-preview" aria-hidden="true" style={{ background: th.swatch.bg, borderRadius: th.vars['radius-card'] }}>
              <span className="theme-sample" style={{ color: th.swatch.text, fontFamily: th.vars['font-heading'], fontWeight: Number(th.vars['heading-weight']) }}>Aa</span>
              <span className="theme-panel" style={{ background: th.swatch.surface, borderRadius: th.vars['radius-control'] }}>
                <i style={{ background: th.swatch.text }} />
                <i style={{ background: th.swatch.muted }} />
              </span>
              <span className="theme-accent" style={{ background: th.swatch.accent, borderRadius: th.vars['radius-control'] }} />
            </span>
            <span className="theme-name">{th.name}</span>
            <span className="theme-meta">{th.id === current.id ? t.inUse : t.schemes[th.scheme]}</span>
          </button>
        ))}
      </div>
    </Section>
  )
}
