import { useAuthEvents } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { Def, Defs, Section } from '@/shared/ui'

import { COPY } from '../copy'
import { describeAgent } from '../userAgent'

export function Activity() {
  const t = useCopy(COPY)
  const events = useAuthEvents(15)
  const shown = events.data ?? []
  return (
    <Section title={t.activity}>
      <Defs>
        {shown.map((e, i) => (
          <Def key={i} term={<>{t.kinds[e.kind] ?? e.kind}<small className="faint">{e.ip ?? ''} · {describeAgent(t, e.userAgent)}</small></>}>
            {new Date(e.at).toLocaleString(t.locale)}
          </Def>
        ))}
        {events.data && shown.length === 0 && <Def term={t.nothingYet} />}
      </Defs>
    </Section>
  )
}
