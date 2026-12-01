import { useId, useRef, useState } from 'react'

import { useFiles, useUploadFile } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy, useLang } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { errorText } from '@/shared/lib/format'
import { exampleQuestion } from '@/shared/sample/questions'
import { UPLOAD_ACCEPT, UPLOAD_MAX_BYTES } from '@/shared/types'
import { Button, FormMessage } from '@/shared/ui'

import { COPY } from './copy'
import { Steps } from './FirstSteps'
import { useFirstCourse } from './useFirstCourse'

const ACCEPTED = UPLOAD_ACCEPT.split(',')

export function FirstUpload() {
  const t = useCopy(COPY)
  const { lang } = useLang()
  const { user } = useAuth()
  const ids = useId()
  const input = useRef<HTMLInputElement>(null)
  const ankiInput = useRef<HTMLInputElement>(null)

  const first = useFirstCourse()
  const files = useFiles(first.course?.id)
  const upload = useUploadFile()
  const [error, setError] = useState<string | null>(null)
  const [showHow, setShowHow] = useState(false)

  const uploaded = files.data ?? []
  const busy = first.creating || upload.isPending
  const example = exampleQuestion(user?.domain, lang)
  const hasFile = uploaded.length > 0

  async function onPick(list: FileList | null) {
    const file = list?.[0]
    if (!file) return
    setError(null)
    const ext = file.name.slice(file.name.lastIndexOf('.')).toLowerCase()
    if (!ACCEPTED.includes(ext)) { setError(t.wrongType); return }
    if (file.size > UPLOAD_MAX_BYTES) { setError(t.tooLarge); return }
    try {
      await upload.mutateAsync({ courseId: (await first.ensure()).id, file })
    } catch {
      setError(t.uploadFailed)
    } finally {
      if (input.current) input.current.value = ''
    }
  }

  async function onAnki(list: FileList | null) {
    const file = list?.[0]
    if (!file) return
    setError(null)
    try {
      await first.importAnki(file)
    } catch (err) {
      setError(errorText(err, t.uploadFailed))
    } finally {
      if (ankiInput.current) ankiInput.current.value = ''
    }
  }

  return (
    <div className="first">
      <h1>{hasFile ? t.uploadedTitle : t.firstTitle}</h1>

      <Steps steps={[
        { label: t.stepDone, done: true, now: false, dim: false },
        { label: t.stepUpload, done: hasFile, now: !hasFile, dim: false },
        { label: t.stepQuestions, done: false, now: hasFile, dim: !hasFile },
      ]} />

      {hasFile && (
        <ul className="files">
          {uploaded.map((f) => (
            <li key={f.id}>
              <span className="name">{f.fileName}</span>
              <span className="meta">{f.status === 'extracted' ? t.pages(f.pageCount) : f.status === 'failed' ? t.failed : t.reading}</span>
            </li>
          ))}
        </ul>
      )}

      <div className="first-cta">
        <input ref={input} id={`${ids}-file`} type="file" accept={UPLOAD_ACCEPT} hidden onChange={(e) => void onPick(e.target.files)} />
        <Button variant="primary" busy={busy} onClick={() => input.current?.click()} aria-describedby={`${ids}-cost`}>
          {busy ? t.uploading : hasFile ? t.addAnother : t.upload}
        </Button>
        <p className="first-cost" id={`${ids}-cost`}>{t.cost}</p>
        <FormMessage ok={false}>{error}</FormMessage>
      </div>

      <hr className="first-rule" />

      <figure className="example">
        <figcaption>
          <span className="example-badge">{t.exampleLabel}</span>
          <span className="example-kind">SBA · {example.course}</span>
        </figcaption>
        <p className="stem">{example.stem}</p>
        <ol className="opts">
          {example.options.map((o, i) => (
            <li key={o.text} className={cx(o.correct && 'is-correct')}>
              <span className="letter">{String.fromCharCode(65 + i)}</span>
              <span className="opt">{o.text}</span>
            </li>
          ))}
        </ol>
      </figure>

      <p className="first-how">
        <button type="button" className="btn text" aria-expanded={showHow} aria-controls={`${ids}-how`} onClick={() => setShowHow((s) => !s)}>{showHow ? t.hide : t.how}</button>
        <input ref={ankiInput} type="file" accept=".apkg" hidden onChange={(e) => void onAnki(e.target.files)} />
        <button type="button" className="btn text" onClick={() => ankiInput.current?.click()}>{t.anki}</button>
      </p>
      {showHow && (
        <ol id={`${ids}-how`} className="how">
          <li>{t.how1}</li>
          <li>{t.how2}</li>
          <li>{t.how3}</li>
        </ol>
      )}
    </div>
  )
}
