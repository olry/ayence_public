import { useId, useState } from 'react'

import { useConnections, useCreateConnection, useRevokeConnection } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { errorText, relativeTime } from '@/shared/lib/format'
import type { ConnectionCreated } from '@/shared/types'
import { Button, FormMessage, Section, TextField } from '@/shared/ui'

import { COPY } from '../copy'

export function Connections() {
  const t = useCopy(COPY)
  const list = useConnections()
  const create = useCreateConnection()
  const revoke = useRevokeConnection()
  const [name, setName] = useState('Claude')
  const [created, setCreated] = useState<ConnectionCreated | null>(null)
  const [error, setError] = useState<string | null>(null)
  const active = (list.data ?? []).filter((c) => c.active)

  async function submit(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    try {
      setCreated(await create.mutateAsync(name.trim()))
    } catch (err) {
      setError(errorText(err, t.generic))
    }
  }

  return (
    <Section title={t.connections}>
      <p className="small faint">{t.connectionsLead}</p>
      {active.length > 0 && (
        <ul className="connection-list stack-sm">
          {active.map((c) => (
            <li key={c.id} className="connection-row">
              <span className="dot ok" aria-hidden="true" />
              <span className="connection-text">
                <strong>{c.name}</strong>
                <small>
                  {c.lastUsedAt ? t.lastUsedAt(relativeTime(c.lastUsedAt, t.locale)) : t.neverUsed}
                  {c.client && <> · {c.client.slice(0, 40)}</>}
                  {' · '}{t.expires(new Date(c.expiresAt).toLocaleDateString(t.locale, { day: 'numeric', month: 'short', year: 'numeric' }))}
                </small>
              </span>
              <Button size="small" busy={revoke.isPending && revoke.variables === c.id} onClick={() => { setCreated(null); void revoke.mutateAsync(c.id) }}>{t.revoke}</Button>
            </li>
          ))}
        </ul>
      )}
      {created ? (
        <Setup created={created} onDone={() => setCreated(null)} />
      ) : (
        <form onSubmit={(e) => void submit(e)} noValidate className="stack">
          <div className="form-row">
            <TextField id="conn-name" label={t.connectionName} hint={t.connectionNameHint} value={name} onChange={(e) => setName(e.target.value)} maxLength={80} />
          </div>
          <div className="form-actions">
            <Button type="submit" variant="primary" disabled={name.trim().length === 0} busy={create.isPending}>{t.connect}</Button>
          </div>
          <FormMessage ok={false}>{error}</FormMessage>
        </form>
      )}
    </Section>
  )
}

function Setup({ created, onDone }: { created: ConnectionCreated; onDone: () => void }) {
  const t = useCopy(COPY)
  const id = useId()
  const [copied, setCopied] = useState<string | null>(null)
  const url = `${window.location.origin}/api/mcp/v1/mcp`
  const token = created.token
  const snippets = [
    { key: 'code', title: t.setupClaudeCode, text: `claude mcp add --transport http ayence ${url} --header "Authorization: Bearer ${token}"` },
    { key: 'desktop', title: t.setupDesktop, text: JSON.stringify({ mcpServers: { ayence: { command: 'npx', args: ['-y', 'mcp-remote', url, '--header', `Authorization: Bearer ${token}`] } } }, null, 2) },
    { key: 'ide', title: t.setupIde, text: JSON.stringify({ mcpServers: { ayence: { url, headers: { Authorization: `Bearer ${token}` } } } }, null, 2) },
  ]

  async function copy(key: string, text: string) {
    try { await navigator.clipboard.writeText(text); setCopied(key); window.setTimeout(() => setCopied(null), 2000) } catch { }
  }

  return (
    <div className="connection-setup stack">
      <p><strong>{t.createdTitle(created.connection.name)}</strong> {t.createdLead}</p>
      <label className="small faint" htmlFor={`${id}-token`}>{t.token}</label>
      <textarea id={`${id}-token`} readOnly rows={3} value={token} onFocus={(e) => e.currentTarget.select()} spellCheck={false} />
      <div className="form-actions"><Button size="small" onClick={() => void copy('token', token)}>{copied === 'token' ? t.copied : t.copyToken}</Button></div>
      {snippets.map((s) => (
        <div key={s.key} className="connection-snippet">
          <div className="connection-snippet__head">
            <span>{s.title}</span>
            <button type="button" className="btn text small" onClick={() => void copy(s.key, s.text)}>{copied === s.key ? t.copied : t.copy}</button>
          </div>
          <pre><code>{s.text}</code></pre>
        </div>
      ))}
      <div className="form-actions"><Button onClick={onDone}>{t.done}</Button></div>
    </div>
  )
}
