import { useState } from 'react'

import { identityApi } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy } from '@/shared/i18n'
import { Button, Def, Defs, DomainSelect, Field, FormMessage, Section, TextField } from '@/shared/ui'

import { COPY } from '../copy'
import { useSubmit } from '../useSubmit'

export function Profile() {
  const t = useCopy(COPY)
  const { user, updateUser } = useAuth()
  const [name, setName] = useState(user?.displayName ?? '')
  const [domain, setDomain] = useState(user?.domain ?? '')
  const [field, setField] = useState(user?.field ?? '')
  const [school, setSchool] = useState(user?.school ?? '')
  const unchanged = name.trim() === user?.displayName && domain === (user?.domain ?? '') && field.trim() === (user?.field ?? '') && school.trim() === (user?.school ?? '')
  const s = useSubmit(async () => {
    updateUser(await identityApi.updateProfile({ displayName: name.trim(), domain, field: field.trim(), school: school.trim() }))
    return t.saved
  }, t.generic)

  return (
    <Section title={t.profile}>
      <form onSubmit={(e) => void s.run(e)} noValidate>
        <div className="form-row">
          <TextField id="acct-name" label={t.name} value={name} onChange={(e) => setName(e.target.value)} autoComplete="name" required maxLength={80} />
        </div>
        <div className="form-row stack-sm">
          <Field id="acct-domain" label={t.domain}><DomainSelect id="acct-domain" value={domain} onChange={setDomain} /></Field>
          <TextField id="acct-field" label={t.field} hint={t.fieldHint} value={field} onChange={(e) => setField(e.target.value)} maxLength={80} />
          <TextField id="acct-school" label={t.school} value={school} onChange={(e) => setSchool(e.target.value)} maxLength={120} />
        </div>
        <div className="form-actions">
          <Button type="submit" disabled={name.trim().length === 0 || unchanged} busy={s.busy}>{t.save}</Button>
        </div>
        <FormMessage ok={s.message?.ok ?? true}>{s.message?.text}</FormMessage>
      </form>
      <Defs className="stack">
        <Def term={t.plan}>{user?.plan}</Def>
        <Def term={t.memberSince}>{user ? new Date(user.createdAt).toLocaleDateString(t.locale) : ''}</Def>
      </Defs>
    </Section>
  )
}
