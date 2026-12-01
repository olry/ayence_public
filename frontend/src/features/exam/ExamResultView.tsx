import { OPTION_KEYS } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { Button, OptionButton, PageHead, Section } from '@/shared/ui'

import { COPY } from './copy'
import type { Marked } from './useExam'

export function ExamResultView({ result, onAgain }: { result: Marked; onAgain: () => void }) {
  const t = useCopy(COPY)
  const pct = Math.round((result.res.score / result.res.questions) * 100)
  return (
    <div className="exam-result">
      <PageHead
        title={`${pct}%`}
        numeric
        line={t.resultLine(result.res.score, result.res.questions)}
        actions={<Button variant="primary" onClick={onAgain}>{t.anotherBlock}</Button>}
      />
      {result.wrong.length > 0 && (
        <Section title={t.reviewMistakes(result.wrong.length)}>
          {result.wrong.map((it) => (
            <div key={it.id} className="step">
              <div className="prompt">{it.payload.stem}</div>
              <div className="options stack-sm">
                {(it.payload.options ?? []).map((o, n) => {
                  const picked = result.picks.get(it.id)?.has(n)
                  if (!o.correct && !picked) return null
                  return (
                    <OptionButton key={n} letter={OPTION_KEYS[n] ?? String(n + 1)} state={o.correct ? 'correct' : 'wrong'} rationale={o.rationale}>{o.text}</OptionButton>
                  )
                })}
              </div>
            </div>
          ))}
        </Section>
      )}
    </div>
  )
}
