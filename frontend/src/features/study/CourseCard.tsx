import { useState } from 'react'

import { useUpdateCourse } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { feature } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { dayLabel } from '@/shared/lib/format'
import { Button, FormMessage, TextField } from '@/shared/ui'

import { COPY } from './copy'
import { SharePanel } from './SharePanel'
import { addContentPath, type CourseRow } from './useStudyLibrary'

export function CourseCard({ row }: { row: CourseRow }) {
  const t = useCopy(COPY)
  const [editing, setEditing] = useState(false)
  const [sharing, setSharing] = useState(false)
  const { user } = useAuth()
  const { course, pct, due, days, state } = row
  const s = t.states[state]
  const examLabel = course.examOn ? dayLabel(course.examOn, t.locale, { day: 'numeric', month: 'short' }) : ''
  const advice = state === 'urgent' ? t.states.urgent.copy(due) : state === 'focus' ? t.states.focus.copy(examLabel) : (s.copy as string)

  return (
    <article className={cx('course-card', `course-card--${state}`)}>
      <div className="course-card__top">
        <span className="course-code">{course.code || ' '}</span>
        <em className="course-state">{s.label}</em>
      </div>
      <h2>{course.name}</h2>

      {editing ? (
        <CourseEdit row={row} onDone={() => setEditing(false)} />
      ) : sharing ? (
        <SharePanel course={course} userId={user?.id ?? ''} onDone={() => setSharing(false)} />
      ) : (
        <>
          <div className="course-exam num">
            {course.examOn ? (
              <>
                <span>{t.exam}</span>
                <strong>{examLabel}</strong>
                {days !== null && days >= 0 && <b>{t.days(days)}</b>}
              </>
            ) : (
              <button type="button" className="btn text" onClick={() => setEditing(true)}>{t.setExam}</button>
            )}
          </div>
          <div className="course-progress" aria-hidden="true">{pct > 0 && <i style={{ width: `${Math.min(100, pct)}%` }} />}</div>
          <div className="course-mastery num">
            <strong>{pct}%</strong>
            <span>{t.mastered} · {t.topics(course.topicCount)}</span>
          </div>
          <p className="course-alert">{advice}</p>
          <div className="course-card__bottom">
            <span className="num">{course.itemCount === 0 ? t.noItems : due > 0 ? t.dueNow(due) : t.nothingDue}</span>
            <span className="course-actions">
              {course.role === 'Owner' && <button type="button" className="btn text small" onClick={() => setEditing(true)}>{t.edit}</button>}
              <button type="button" className="btn text small" onClick={() => setSharing(true)}>{course.role === 'Owner' ? t.share : t.members}</button>
              {course.itemCount === 0 ? (
                <Button variant="text" to={addContentPath(course.id)}>{feature('assistant') ? t.addMaterial : t.addCards}</Button>
              ) : (
                <Button variant="text" to={`/study/session?course=${course.id}`}>{state === 'complete' ? t.maintain : t.study}</Button>
              )}
            </span>
          </div>
        </>
      )}
    </article>
  )
}

function CourseEdit({ row, onDone }: { row: CourseRow; onDone: () => void }) {
  const t = useCopy(COPY)
  const update = useUpdateCourse()
  const [name, setName] = useState(row.course.name)
  const [code, setCode] = useState(row.course.code)
  const [examOn, setExamOn] = useState(row.course.examOn ?? '')
  const [error, setError] = useState<string | null>(null)

  async function save() {
    setError(null)
    try {
      await update.mutateAsync({ courseId: row.course.id, patch: { name: name.trim(), code: code.trim(), examOn } })
      onDone()
    } catch {
      setError(t.couldNotSave)
    }
  }

  return (
    <form className="course-edit" onSubmit={(e) => { e.preventDefault(); void save() }}>
      <TextField id={`course-${row.course.id}-name`} label={t.name} value={name} onChange={(e) => setName(e.target.value)} required maxLength={200} />
      <TextField id={`course-${row.course.id}-code`} label={t.code} value={code} onChange={(e) => setCode(e.target.value)} hint={t.codeHint} maxLength={40} />
      <TextField id={`course-${row.course.id}-exam`} label={t.examOn} type="date" value={examOn} onChange={(e) => setExamOn(e.target.value)} />
      <FormMessage ok={false}>{error}</FormMessage>
      <div className="form-actions">
        <Button variant="primary" type="submit" busy={update.isPending}>{t.save}</Button>
        <Button variant="text" onClick={onDone}>{t.cancel}</Button>
      </div>
    </form>
  )
}
