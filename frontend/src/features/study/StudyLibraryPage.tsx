import { useState } from 'react'
import { useNavigate } from 'react-router-dom'

import { useCreateCourse } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy, useLang } from '@/shared/i18n'
import { Button, FormMessage, TextField } from '@/shared/ui'

import { COPY } from './copy'
import { CourseCard } from './CourseCard'
import './study.css'
import { addContentPath, useStudyLibrary } from './useStudyLibrary'

export function StudyLibraryPage() {
  const t = useCopy(COPY)
  const lib = useStudyLibrary()

  return (
    <div className="library">
      <div className="library-head">
        <div className="page-heading">
          <span className="eyebrow">{t.eyebrow}</span>
          <h1>{lib.rows.length ? t.title : t.noCoursesTitle}</h1>
          <p>{lib.rows.length ? t.lead : t.noCoursesLead}</p>
        </div>
        {lib.rows.length > 0 && (
          <div className="term-snapshot num" role="group">
            <div><strong>{lib.rows.length}</strong><span>{t.activeCourses}</span></div>
            {lib.attention > 0 && <div><strong className="bad-t">{lib.attention}</strong><span>{t.needsAttention}</span></div>}
            {lib.nextExamDays !== null && <div><strong>{t.days(lib.nextExamDays)}</strong><span>{t.toNextExam}</span></div>}
          </div>
        )}
      </div>

      {lib.rows.length > 0 && (
        <div className="course-toolbar num">
          <span>{t.allCourses} <b>{lib.rows.length}</b></span>
          <span>{t.sortedBy}</span>
        </div>
      )}

      <div className="course-grid">
        {lib.rows.map((row) => <CourseCard key={row.course.id} row={row} />)}
        <AddCourse />
      </div>
    </div>
  )
}

function AddCourse() {
  const t = useCopy(COPY)
  const { lang } = useLang()
  const { user } = useAuth()
  const navigate = useNavigate()
  const create = useCreateCourse()
  const [open, setOpen] = useState(false)
  const [name, setName] = useState('')
  const [error, setError] = useState<string | null>(null)

  async function submit() {
    setError(null)
    try {
      const course = await create.mutateAsync({ name: name.trim(), subject: user?.domain ?? 'other', language: lang })
      navigate(addContentPath(course.id))
    } catch {
      setError(t.couldNotSave)
    }
  }

  if (!open) {
    return (
      <button type="button" className="add-course" onClick={() => setOpen(true)}>
        <b aria-hidden="true">+</b>
        <span>{t.addCourse}</span>
        <small>{t.addCourseHint}</small>
      </button>
    )
  }
  return (
    <form className="add-course is-open" onSubmit={(e) => { e.preventDefault(); void submit() }}>
      <TextField id="new-course-name" label={t.courseName} value={name} onChange={(e) => setName(e.target.value)} required maxLength={200} autoFocus />
      <FormMessage ok={false}>{error}</FormMessage>
      <div className="form-actions">
        <Button variant="primary" type="submit" busy={create.isPending} disabled={name.trim().length === 0}>{t.create}</Button>
        <Button variant="text" onClick={() => { setOpen(false); setName('') }}>{t.cancel}</Button>
      </div>
    </form>
  )
}
