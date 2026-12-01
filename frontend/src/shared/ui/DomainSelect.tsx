import { defineCopy, useCopy, useLang } from '@/shared/i18n'
import { DOMAIN_GROUPS } from '@/shared/lib/domains'

const COPY = defineCopy({ en: { empty: 'Choose one' }, fr: { empty: 'Choisissez' } })

interface Props {
  id: string
  value: string
  onChange: (code: string) => void
  required?: boolean
  invalid?: boolean
}

export function DomainSelect({ id, value, onChange, required, invalid }: Props) {
  const { lang } = useLang()
  const t = useCopy(COPY)
  return (
    <select id={id} value={value} onChange={(e) => onChange(e.target.value)} required={required} aria-invalid={invalid || undefined}>
      <option value="">{t.empty}</option>
      {DOMAIN_GROUPS.map((g) => (
        <optgroup key={g.label.en} label={g.label[lang]}>
          {g.domains.map((d) => <option key={d.code} value={d.code}>{d.label[lang]}</option>)}
        </optgroup>
      ))}
    </select>
  )
}
