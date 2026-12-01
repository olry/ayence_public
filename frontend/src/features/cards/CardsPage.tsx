import { useId, useState, type ChangeEvent, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'

import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { errorText } from '@/shared/lib/format'
import type { ItemPatch, StudyItem, Topic } from '@/shared/types'
import { Button, Field, FormMessage, Notice, TextField, Widget } from '@/shared/ui'

import { AnkiActions } from './AnkiActions'
import './cards.css'
import { COPY } from './copy'
import { parseMany, useCards } from './useCards'

const NEW = '__new__'

export function CardsPage() {
  const t = useCopy(COPY)
  const [params, setParams] = useSearchParams()
  const c = useCards(params.get('course'))
  const ids = useId()
  const topicNames = [...new Set(c.topics.map((x) => x.name))]
  const [mode, setMode] = useState<'one' | 'many'>('one')
  const [query, setQuery] = useState('')
  const q = query.trim().toLowerCase()
  const groups = q ? c.groups.map((g) => ({ ...g, items: g.items.filter((it) => searchText(it).includes(q)) })).filter((g) => g.items.length > 0) : c.groups

  if (c.coursesLoaded && c.courses.length === 0) {
    return (
      <div className="cards page">
        <Heading />
        <Notice>{t.noCourses} <Link to="/study">{t.toCourses}</Link></Notice>
      </div>
    )
  }

  return (
    <div className="cards page fit">
      <div className="page-head">
        <Heading />
        <div className="page-actions">
          {c.courses.length > 1 && (
            <Field id={`${ids}-course`} label={t.course}>
              <select id={`${ids}-course`} value={c.course?.id ?? ''} onChange={(e) => setParams({ course: e.target.value })}>
                {c.courses.map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}
              </select>
            </Field>
          )}
          <AnkiActions key={c.course?.id} course={c.course} />
        </div>
      </div>

      <div className="cards-layout page-body">
        <Widget title={t.addCards} className="fill cards-add">
          <div className="segmented" role="group" aria-label={t.addCards}>
            <button type="button" aria-pressed={mode === 'one'} onClick={() => setMode('one')}>{t.oneCard}</button>
            <button type="button" aria-pressed={mode === 'many'} onClick={() => setMode('many')}>{t.many}</button>
          </div>
          {mode === 'one' ? (
            <CardForm key={`${c.course?.id}:${c.topics.length > 0 ? 1 : 0}`} ids={ids} topics={topicNames} busy={c.adding} onAdd={c.add} />
          ) : (
            <ManyForm ids={ids} topics={topicNames} busy={c.adding} onAdd={c.add} />
          )}
        </Widget>

        <Widget flush title={t.list} aside={c.total > 0 ? t.count(c.total) : undefined} className="fill cards-deck">
          {c.total > 0 && (
            <div className="cards-search">
              <input type="search" value={query} onChange={(e) => setQuery(e.target.value)} placeholder={t.search} aria-label={t.search} />
            </div>
          )}
          {!c.itemsLoaded ? (
            <span className="sk sk-block" />
          ) : c.groups.length === 0 ? (
            <Notice className="q-empty">{t.empty}</Notice>
          ) : groups.length === 0 ? (
            <p className="cards-none">{t.noMatch(query.trim())}</p>
          ) : (
            groups.map((g) => (
              <section key={g.topic?.id ?? g.name} className="card-group">
                <h3>{g.name}<span>{g.items.length}</span></h3>
                {g.items.map((it) => (
                  <CardRow key={it.id} ids={ids} item={it} topics={c.topics} busy={c.saving} onUpdate={c.update} onRemove={c.remove} />
                ))}
              </section>
            ))
          )}
        </Widget>
      </div>
    </div>
  )
}

function searchText(it: StudyItem) {
  const p = it.payload
  return [p.front, p.back, p.extra, p.text, p.stem, p.prompt, p.scenario].filter(Boolean).join(' ').replace(/\{\{|\}\}/g, '').toLowerCase()
}

function draftOf(item: StudyItem) {
  return { front: item.payload.front ?? '', back: item.payload.back ?? '', extra: item.payload.extra ?? '', text: item.payload.text ?? '', topic: item.topic }
}
type Draft = ReturnType<typeof draftOf>

interface RowProps {
  ids: string
  item: StudyItem
  topics: Topic[]
  busy: boolean
  onUpdate: (itemId: string, patch: ItemPatch) => Promise<unknown>
  onRemove: (itemId: string) => Promise<unknown>
}

function CardRow({ ids, item, topics, busy, onUpdate, onRemove }: RowProps) {
  const t = useCopy(COPY)
  const [mode, setMode] = useState<'view' | 'edit' | 'confirm'>('view')
  const [draft, setDraft] = useState(() => draftOf(item))
  const [error, setError] = useState<string | null>(null)
  const raw = item.payload.front ?? item.payload.text ?? item.payload.stem ?? item.payload.prompt ?? item.payload.scenario ?? item.key
  const title = raw.replace(BLANK, (_, answer: string) => answer)
  const editable = item.type === 'card' || item.type === 'cloze'
  const rowId = `${ids}-row-${item.id}`

  const edit = (field: keyof Draft) => (e: ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) =>
    setDraft((d) => ({ ...d, [field]: e.target.value }))

  function open() {
    setDraft(draftOf(item)); setError(null); setMode('edit')
  }

  async function save(e: FormEvent) {
    e.preventDefault()
    setError(null)
    const patch: ItemPatch = { topic: draft.topic }
    if (item.type === 'card') { patch.front = draft.front.trim(); patch.back = draft.back.trim(); patch.extra = draft.extra.trim() }
    if (item.type === 'cloze') { patch.text = draft.text.trim(); patch.extra = draft.extra.trim() }
    try { await onUpdate(item.id, patch); setMode('view') } catch (err) { setError(errorText(err, t.failed)) }
  }

  async function remove() {
    setError(null)
    try { await onRemove(item.id) } catch (err) { setError(errorText(err, t.failed)); setMode('view') }
  }

  if (mode === 'edit') {
    return (
      <form className="card-row editing" onSubmit={(e) => void save(e)} noValidate aria-busy={busy} aria-label={t.rowActions(title)}>
        {item.type === 'card' && (
          <>
            <TextField id={`${rowId}-front`} label={t.front} value={draft.front} onChange={edit('front')} />
            <Field id={`${rowId}-back`} label={t.back}>
              <textarea id={`${rowId}-back`} value={draft.back} onChange={edit('back')} />
            </Field>
          </>
        )}
        {item.type === 'cloze' && (
          <Field id={`${rowId}-text`} label={t.text} hint={t.textHint}>
            <textarea id={`${rowId}-text`} value={draft.text} onChange={edit('text')} aria-describedby={`${rowId}-text-hint`} />
          </Field>
        )}
        {editable && <TextField id={`${rowId}-extra`} label={t.extra} value={draft.extra} onChange={edit('extra')} />}
        <Field id={`${rowId}-topic`} label={t.topic}>
          <select id={`${rowId}-topic`} value={draft.topic} onChange={edit('topic')}>
            {topics.map((x) => <option key={x.id} value={x.slug}>{x.name}</option>)}
          </select>
        </Field>
        <div className="form-actions">
          <Button type="submit" variant="primary" size="small" busy={busy}>{t.save}</Button>
          <Button variant="text" size="small" onClick={() => setMode('view')} disabled={busy}>{t.cancel}</Button>
        </div>
        <FormMessage ok={false}>{error}</FormMessage>
      </form>
    )
  }

  return (
    <div className={cx('card-row', mode === 'confirm' && 'confirming')} aria-label={t.rowActions(title)}>
      <span className="t">{raw.split(BLANK_SPLIT).map((part, i) => (i % 2 ? <span key={i} className="blank">{part}</span> : part))}</span>
      {mode === 'confirm' ? (
        <span className="card-actions">
          <span className="card-confirm">{t.confirmDelete}</span>
          <Button variant="primary" size="small" busy={busy} onClick={() => void remove()}>{t.confirm}</Button>
          <Button variant="text" size="small" onClick={() => setMode('view')} disabled={busy}>{t.cancel}</Button>
        </span>
      ) : (
        <span className="card-actions">
          <span className="kind">{t.kinds[item.type]}</span>
          {editable && <Button variant="text" size="small" onClick={open}>{t.edit}</Button>}
          <Button variant="text" size="small" onClick={() => setMode('confirm')}>{t.del}</Button>
        </span>
      )}
      {error && <FormMessage ok={false}>{error}</FormMessage>}
    </div>
  )
}

const BLANK = /\{\{(.*?)(?:::.*?)?\}\}/g
const BLANK_SPLIT = /\{\{(.*?)(?:::.*?)?\}\}/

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

interface FormProps {
  ids: string
  topics: string[]
  busy: boolean
  onAdd: (topicName: string, cards: { front: string; back: string; extra?: string }[], source: string) => Promise<unknown>
}

function CardForm({ ids, topics, busy, onAdd }: FormProps) {
  const t = useCopy(COPY)
  const [topic, setTopic] = useState(topics[0] ?? NEW)
  const [topicName, setTopicName] = useState('')
  const [front, setFront] = useState('')
  const [back, setBack] = useState('')
  const [extra, setExtra] = useState('')
  const [errors, setErrors] = useState<{ topic?: string; front?: string; back?: string }>({})
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null)
  const chosen = topic === NEW ? topicName.trim() : topic

  async function submit(e: FormEvent) {
    e.preventDefault()
    const next = { topic: chosen ? undefined : t.needTopic, front: front.trim() ? undefined : t.needFront, back: back.trim() ? undefined : t.needBack }
    setErrors(next); setMessage(null)
    if (next.topic || next.front || next.back) return
    try {
      await onAdd(chosen, [{ front: front.trim(), back: back.trim(), extra: extra.trim() || undefined }], t.source)
      if (topic === NEW && topics.length === 0) setTopic(NEW)
      setFront(''); setBack(''); setExtra('')
      setMessage({ ok: true, text: t.added })
      document.getElementById(`${ids}-front`)?.focus()
    } catch (err) {
      setMessage({ ok: false, text: errorText(err, t.failed) })
    }
  }

  return (
    <form className="cards-form" onSubmit={(e) => void submit(e)} noValidate aria-busy={busy}>
      <Field id={`${ids}-topic`} label={t.topic} error={topic === NEW ? undefined : errors.topic}>
        <select id={`${ids}-topic`} value={topic} onChange={(e) => setTopic(e.target.value)}>
          {topics.map((name) => <option key={name} value={name}>{name}</option>)}
          <option value={NEW}>{t.newTopic}</option>
        </select>
      </Field>
      {topic === NEW && (
        <TextField id={`${ids}-topic-name`} label={t.topicName} placeholder={t.topicHint} value={topicName} onChange={(e) => setTopicName(e.target.value)} error={errors.topic} />
      )}
      <TextField id={`${ids}-front`} label={t.front} placeholder={t.frontHint} value={front} onChange={(e) => setFront(e.target.value)} error={errors.front} />
      <Field id={`${ids}-back`} label={t.back} error={errors.back}>
        <textarea id={`${ids}-back`} rows={3} value={back} onChange={(e) => setBack(e.target.value)} placeholder={t.backHint} aria-invalid={errors.back ? true : undefined} />
      </Field>
      <TextField id={`${ids}-extra`} label={t.extra} placeholder={t.extraHint} value={extra} onChange={(e) => setExtra(e.target.value)} />
      <div className="form-actions">
        <Button type="submit" variant="primary" busy={busy}>{t.add}</Button>
      </div>
      <FormMessage ok={message?.ok ?? true}>{message?.text}</FormMessage>
    </form>
  )
}

function ManyForm({ ids, topics, busy, onAdd }: FormProps) {
  const t = useCopy(COPY)
  const [topic, setTopic] = useState('')
  const [text, setText] = useState('')
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null)

  async function submit(e: FormEvent) {
    e.preventDefault()
    setMessage(null)
    const { cards, rejected } = parseMany(text)
    if (!topic.trim()) { setMessage({ ok: false, text: t.needTopic }); return }
    if (cards.length === 0) { setMessage({ ok: false, text: t.nothingParsed }); return }
    try {
      await onAdd(topic, cards, t.source)
      setText(rejected.join('\n'))
      setMessage(rejected.length ? { ok: false, text: t.addedSome(cards.length, rejected.length) } : { ok: true, text: t.addedMany(cards.length) })
    } catch (err) {
      setMessage({ ok: false, text: errorText(err, t.failed) })
    }
  }

  return (
    <div className="cards-many">
      <p>{t.manyLead}</p>
      <form onSubmit={(e) => void submit(e)} noValidate aria-busy={busy}>
        <TextField id={`${ids}-many-topic`} label={t.topic} list={`${ids}-topics`} value={topic} onChange={(e) => setTopic(e.target.value)} />
        <datalist id={`${ids}-topics`}>{topics.map((name) => <option key={name} value={name} />)}</datalist>
        <Field id={`${ids}-many`} label={t.front + ' ; ' + t.back}>
          <textarea id={`${ids}-many`} value={text} onChange={(e) => setText(e.target.value)} placeholder={t.manyPlaceholder} />
        </Field>
        <div className="form-actions">
          <Button type="submit" busy={busy}>{t.addMany}</Button>
        </div>
        <FormMessage ok={message?.ok ?? true}>{message?.text}</FormMessage>
      </form>
    </div>
  )
}
