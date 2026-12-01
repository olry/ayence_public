import { useState } from 'react'

import { useCreateInvite, useInvites, useMembers, useRemoveMember, useRevokeInvite } from '@/shared/api'
import { useCopy } from '@/shared/i18n'
import { errorText } from '@/shared/lib/format'
import type { Course } from '@/shared/types'
import { Button, FormMessage } from '@/shared/ui'

import { COPY } from './copy'

export function SharePanel({ course, userId, onDone }: { course: Course; userId: string; onDone: () => void }) {
  const t = useCopy(COPY)
  const owner = course.role === 'Owner'
  const invites = useInvites(owner ? course.id : undefined)
  const members = useMembers(course.id)
  const create = useCreateInvite()
  const revoke = useRevokeInvite()
  const remove = useRemoveMember()
  const [days, setDays] = useState<'' | '7' | '30'>('')
  const [copied, setCopied] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  const link = (code: string) => `${window.location.origin}/join/${code}`
  async function copy(code: string) {
    try { await navigator.clipboard.writeText(link(code)); setCopied(code); window.setTimeout(() => setCopied(null), 2000) } catch { }
  }
  async function run(action: Promise<unknown>) {
    setError(null)
    try { await action } catch (err) { setError(errorText(err, t.couldNotSave)) }
  }

  return (
    <div className="share">
      <p className="share-lead">{owner ? t.shareLead : ''}</p>
      {owner && (
        <>
          <div className="share-new">
            <label className="small faint" htmlFor={`share-${course.id}`}>{t.linkFor}</label>
            <select id={`share-${course.id}`} value={days} onChange={(e) => setDays(e.target.value as '' | '7' | '30')}>
              <option value="">{t.forever}</option>
              <option value="7">{t.days7}</option>
              <option value="30">{t.days30}</option>
            </select>
            <Button size="small" busy={create.isPending} onClick={() => void run(create.mutateAsync({ courseId: course.id, expiresInDays: days ? Number(days) : undefined }))}>{t.newLink}</Button>
          </div>
          {(invites.data ?? []).map((i) => (
            <div key={i.code} className="share-row num">
              <code title={link(i.code)}>{link(i.code)}</code>
              <span className="meta">{t.uses(i.uses)}{i.expiresAt && <> · {t.expires(new Date(i.expiresAt).toLocaleDateString(t.locale, { day: 'numeric', month: 'short' }))}</>}</span>
              <button type="button" className="btn text" onClick={() => void copy(i.code)}>{copied === i.code ? t.copied : t.copyLink}</button>
              <button type="button" className="btn text" onClick={() => void run(revoke.mutateAsync({ courseId: course.id, code: i.code }))}>{t.endLink}</button>
            </div>
          ))}
        </>
      )}

      <h3>{t.members}</h3>
      {(members.data ?? []).map((m) => (
        <div key={m.userId} className="share-row num">
          <span className="share-name">{m.userId === userId ? t.you : m.name ?? t.unnamed}</span>
          <span className="meta">{m.role === 'Owner' ? t.owner : t.member} · {new Date(m.joinedAt).toLocaleDateString(t.locale, { day: 'numeric', month: 'short' })}</span>
          {owner && m.role !== 'Owner' && <button type="button" className="btn text" onClick={() => void run(remove.mutateAsync({ courseId: course.id, userId: m.userId }))}>{t.remove}</button>}
        </div>
      ))}

      <FormMessage ok={false}>{error}</FormMessage>
      <div className="form-actions">
        <Button variant="text" onClick={onDone}>{t.close}</Button>
        {!owner && <Button variant="text" className="bad-t" busy={remove.isPending} onClick={() => void run(remove.mutateAsync({ courseId: course.id, userId }))}>{t.leave}</Button>}
      </div>
    </div>
  )
}
