import { useCopy } from '@/shared/i18n'
import { dayLabel } from '@/shared/lib/format'
import { Button, IconArrowRight, Widget } from '@/shared/ui'

import { COPY } from './copy'
import type { NextExam } from './useDashboard'

export function ExamCountdown({ exam }: { exam: NextExam | null }) {
  const t = useCopy(COPY)
  if (!exam) {
    return (
      <Widget title={t.nextExam} footer={<><span>{t.noExamHint}</span><Button variant="text" to="/study">{t.setExam}<IconArrowRight size={11} /></Button></>}>
        <p className="exam-none">{t.noExam}</p>
      </Widget>
    )
  }
  const when = dayLabel(exam.on, t.locale, { weekday: 'short', day: 'numeric', month: 'short' })
  const facts = [
    exam.mastery !== null && t.known(exam.mastery),
    exam.unseen > 0 && t.unseen(exam.unseen),
  ].filter(Boolean) as string[]
  return (
    <Widget title={t.nextExam} aside={when} footer={<><span>{t.examFrom(exam.name)}</span><Button variant="text" to="/exam">{t.practiceExam}<IconArrowRight size={11} /></Button></>}>
      <div className="exam-now num">
        <span className="exam-n">{exam.days === 0 ? t.examToday : exam.days === 1 ? t.examTomorrow : exam.days}</span>
        {exam.days > 1 && <span className="exam-l">{t.daysLeft}</span>}
      </div>
      <div className="exam-course">{exam.name}</div>
      {facts.length > 0 && <p className="exam-facts num">{facts.map((f, i) => <span key={i}>{f}</span>)}</p>}
    </Widget>
  )
}
