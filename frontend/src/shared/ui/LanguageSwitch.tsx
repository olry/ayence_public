import { LANGS, useLang, type Lang } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'

const NAME: Record<Lang, string> = { en: 'English', fr: 'Français' }

export function LanguageSwitch({ className }: { className?: string }) {
  const { lang, setLang } = useLang()
  return (
    <div className={cx('ls', className)} role="group" aria-label="Language">
      {LANGS.map((l) => (
        <button key={l} type="button" aria-pressed={lang === l} aria-label={NAME[l]} lang={l} onClick={() => setLang(l)}>
          {l.toUpperCase()}
        </button>
      ))}
    </div>
  )
}
