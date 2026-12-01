import { useRevokeSession, useSessions } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { Button, Def, Defs, FormMessage, Section } from '@/shared/ui'

import { COPY } from '../copy'
import { describeAgent } from '../userAgent'

export function Devices() {
  const t = useCopy(COPY)
  const sessions = useSessions()
  const revoke = useRevokeSession()
  const list = sessions.data ?? []
  const others = list.filter((s) => !s.current).length

  return (
    <Section title={t.devices} aside={sessions.data ? t.signedIn(list.length) : undefined}>
      <FormMessage ok={false}>{sessions.error?.message ?? revoke.error?.message}</FormMessage>
      <Defs>
        {list.map((s) => (
          <Def
            key={s.id}
            term={
              <>
                {describeAgent(t, s.userAgent)}{s.current ? t.thisDevice : ''}
                <small className="faint">{s.ip ?? ''} · {t.lastUsed} {new Date(s.lastUsedAt ?? s.createdAt).toLocaleString(t.locale)}</small>
              </>
            }
          >
            {!s.current && <Button variant="text" onClick={() => revoke.mutate(s.id)} disabled={revoke.isPending}>{t.signOut}</Button>}
          </Def>
        ))}
      </Defs>
      {others > 0 && (
        <div className="form-actions">
          <Button onClick={() => revoke.mutate('others')} busy={revoke.isPending}>{t.signOutOthers}</Button>
        </div>
      )}
    </Section>
  )
}
