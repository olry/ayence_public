import { useId, useRef, useState, type DragEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { relativeTime } from '@/shared/lib/format'
import { UPLOAD_ACCEPT, type MaterialFile } from '@/shared/types'
import { Button, Field, FormMessage, IconUpload, Notice, Widget } from '@/shared/ui'

import { COPY } from './copy'
import './materials.css'
import { generationPrompt } from './prompt'
import { useMaterials, type ImportOutcome } from './useMaterials'

const STATE: Record<string, 'ready' | 'reading' | 'queued' | 'failed'> = { extracted: 'ready', extracting: 'reading', uploaded: 'queued', failed: 'failed' }

function fileType(name: string) {
  const ext = name.slice(name.lastIndexOf('.') + 1).toLowerCase()
  const family = ext === 'pdf' ? 'pdf' : ext === 'docx' || ext === 'doc' ? 'doc' : ext === 'pptx' || ext === 'ppt' ? 'slides' : 'text'
  return { label: ext.toUpperCase().slice(0, 4), family }
}

export function MaterialsPage() {
  const t = useCopy(COPY)
  const [params, setParams] = useSearchParams()
  const m = useMaterials(params.get('course'))
  const ids = useId()

  if (m.courses.length === 0) {
    return (
      <div className="materials page">
        <Heading />
        <Notice>{t.noCourses} <Link to="/study">{t.toCourses}</Link></Notice>
      </div>
    )
  }

  const pages = m.files.reduce((a, f) => a + f.pageCount, 0)
  const uploadError = m.uploadError === 'tooLarge' ? t.tooLarge : m.uploadError === 'wrongType' ? t.wrongType : m.uploadError === 'failed' ? t.uploadFailed : null
  const empty = m.filesLoaded && m.files.length === 0

  return (
    <div className="materials page fit">
      <div className="page-head">
        <Heading />
        {m.courses.length > 1 && (
          <div className="page-actions">
            <Field id={`${ids}-course`} label={t.course}>
              <select id={`${ids}-course`} value={m.course?.id ?? ''} onChange={(e) => setParams({ course: e.target.value })}>
                {m.courses.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </Field>
          </div>
        )}
      </div>

      <div className="materials-grid page-body">
        <Widget flush className="fill" title={t.materials} aside={m.files.length > 0 ? t.summary(m.files.length, pages) : undefined}>
          <DropZone empty={empty} busy={m.uploading} onFiles={(files) => void m.pickAll(files)} />
          {uploadError && <div className="materials-error"><FormMessage ok={false}>{uploadError}</FormMessage></div>}
          {m.files.length > 0 && (
            <ul className="file-list">
              {m.files.map((f) => <FileRow key={f.id} file={f} onRetry={() => void m.retry(f.id)} onRemove={() => void m.remove(f.id)} />)}
            </ul>
          )}
        </Widget>

        <div className="materials-side col scroll-y">
          <Widget title={t.assistant}>
            {m.connection ? (
              <>
                <span className="status-chip ready">{t.live}</span>
                <h2 className="materials-h2">{t.connected(m.connection.name)}</h2>
                <p className="materials-lead">{t.connectedLead}</p>
                <p className="materials-note">{m.connection.lastUsedAt ? t.lastUsed(relativeTime(m.connection.lastUsedAt, t.locale)) : t.neverUsed}</p>
                <Button to="/settings?tab=connections">{t.manage}</Button>
              </>
            ) : (
              <>
                <h2 className="materials-h2">{t.notConnected}</h2>
                <p className="materials-lead">{t.notConnectedLead}</p>
                <Button variant="primary" to="/settings?tab=connections">{t.connect}</Button>
              </>
            )}
          </Widget>

          <PasteImport prompt={generationPrompt(m.course?.name ?? '', m.topics, m.files.map((f) => f.fileName))} onImport={m.importJson} />
        </div>
      </div>
    </div>
  )
}

function Heading() {
  const t = useCopy(COPY)
  return (
    <div className="page-heading">
      <span className="eyebrow">{t.eyebrow}</span>
      <h1>{t.title}</h1>
      <p>{t.lead}</p>
    </div>
  )
}

function DropZone({ empty, busy, onFiles }: { empty: boolean; busy: boolean; onFiles: (files: File[]) => void }) {
  const t = useCopy(COPY)
  const input = useRef<HTMLInputElement>(null)
  const [over, setOver] = useState(false)

  function onDragOver(e: DragEvent) {
    if (!e.dataTransfer.types.includes('Files')) return
    e.preventDefault()
    e.dataTransfer.dropEffect = 'copy'
    setOver(true)
  }
  function onDragLeave(e: DragEvent) {
    if (!e.currentTarget.contains(e.relatedTarget as Node | null)) setOver(false)
  }
  function onDrop(e: DragEvent) {
    e.preventDefault()
    setOver(false)
    const files = [...e.dataTransfer.files]
    if (files.length) onFiles(files)
  }

  return (
    <div className={cx('dropzone', empty && 'is-empty', over && 'is-over')} onDragOver={onDragOver} onDragLeave={onDragLeave} onDrop={onDrop}>
      <input ref={input} type="file" accept={UPLOAD_ACCEPT} multiple hidden onChange={(e) => { const files = [...(e.target.files ?? [])]; e.target.value = ''; if (files.length) onFiles(files) }} />
      <span className="dropzone-icon" aria-hidden="true"><IconUpload size={empty ? 22 : 18} /></span>
      <span className="dropzone-text">
        <strong>{busy ? t.uploading : empty ? t.emptyTitle : t.dropTitle}</strong>
        <span>{empty ? t.emptyLead : t.cost}</span>
        {empty && <span className="dropzone-cost">{t.cost}</span>}
      </span>
      <Button variant={empty ? 'primary' : 'outline'} busy={busy} onClick={() => input.current?.click()}>{t.upload}</Button>
    </div>
  )
}

function FileRow({ file: f, onRetry, onRemove }: { file: MaterialFile; onRetry: () => void; onRemove: () => void }) {
  const t = useCopy(COPY)
  const type = fileType(f.fileName)
  const state = STATE[f.status] ?? 'queued'
  return (
    <li className={cx('file-row', state === 'failed' && 'is-failed')}>
      <span className={cx('file-badge', type.family)} aria-hidden="true">{type.label}</span>
      <span className="file-text">
        <span className="file-name" title={f.fileName}>{f.fileName}</span>
        <span className="file-meta">
          {f.pageCount > 0 && <>{t.pages(f.pageCount)} · </>}
          {t.added(relativeTime(f.uploadedAt, t.locale))}
          {f.error && <> · {f.error}</>}
        </span>
      </span>
      <span className={cx('status-chip', state)} title={t.status[state]}>
        {state === 'reading' && <i className="processing-dot" aria-hidden="true" />}
        {t.chip[state]}
      </span>
      <span className="file-actions">
        {state === 'failed' && <button type="button" className="btn text small" onClick={onRetry}>{t.retry}</button>}
        <button type="button" className="btn text small" onClick={onRemove} aria-label={t.removeFile(f.fileName)}>{t.remove}</button>
      </span>
    </li>
  )
}

function PasteImport({ prompt, onImport }: { prompt: string; onImport: (text: string) => Promise<ImportOutcome | 'notJson'> }) {
  const t = useCopy(COPY)
  const id = useId()
  const [text, setText] = useState('')
  const [copied, setCopied] = useState(false)
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState<{ ok: boolean; text: string; errors?: string[] } | null>(null)

  async function copy() {
    try { await navigator.clipboard.writeText(prompt); setCopied(true); window.setTimeout(() => setCopied(false), 2000) } catch { }
  }
  async function run() {
    setBusy(true); setResult(null)
    const r = await onImport(text)
    setBusy(false)
    if (r === 'notJson') { setResult({ ok: false, text: t.notJson }); return }
    if (r.ok) { setText(''); setResult({ ok: true, text: t.imported(r.items, r.topics) }); return }
    setResult({ ok: false, text: t.rejected(r.rejected.length), errors: r.rejected.map((x) => `${x.id ?? `#${x.index + 1}`}: ${x.errors.join('; ')}`) })
  }

  return (
    <Widget title={t.orPaste}>
      <p className="materials-lead">{t.pasteLead}</p>
      <Button onClick={() => void copy()}>{copied ? t.copied : t.copyPrompt}</Button>
      <Field id={id} label={t.pasteLabel} hint={t.pasteHint} className="stack">
        <textarea id={id} rows={5} value={text} onChange={(e) => setText(e.target.value)} spellCheck={false} aria-describedby={`${id}-hint`} />
      </Field>
      <div className="form-actions">
        <Button variant="primary" busy={busy} disabled={text.trim().length === 0} onClick={() => void run()}>{t.import}</Button>
      </div>
      {result && <FormMessage ok={result.ok}>{result.text}</FormMessage>}
      {result?.errors && <ul className="import-errors">{result.errors.map((e) => <li key={e}>{e}</li>)}</ul>}
    </Widget>
  )
}
