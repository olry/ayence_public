import { useState } from 'react'

import { OPTION_KEYS } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { Button, OptionButton } from '@/shared/ui'

import { COPY } from '../copy'
import { GradeBar } from '../GradeBar'
import { ItemFooter } from './ItemFooter'
import type { ViewProps } from './shared'

export function CaseView({ item, onDone }: ViewProps) {
  const t = useCopy(COPY)
  const steps = item.payload.steps ?? []
  const [step, setStep] = useState(0)
  const [shown, setShown] = useState(false)
  const finished = step >= steps.length

  return (
    <>
      <p className="study-kind">{t.views.clinicalCase}</p>
      <h1 className="stem case-stem">{item.payload.scenario}</h1>
      {item.payload.vitals && (
        <div className="vitals">
          {Object.entries(item.payload.vitals).map(([k, v]) => (
            <div key={k}><span>{k}</span><b>{String(v)}</b></div>
          ))}
        </div>
      )}
      {steps.slice(0, finished ? steps.length : step + 1).map((s, i) => {
        const isCurrent = i === step && !finished
        const revealed = i < step || (isCurrent && shown)
        return (
          <div key={i} className="step">
            <div className="prompt">{s.prompt}</div>
            {s.options && !revealed && (
              <div className="options stack-sm">
                {s.options.map((o, n) => (
                  <OptionButton key={o} letter={OPTION_KEYS[n] ?? String(n + 1)} onClick={() => setShown(true)}>{o}</OptionButton>
                ))}
              </div>
            )}
            {!s.options && !revealed && (
              <Button className="stack-sm" onClick={() => setShown(true)}>{t.views.reveal}</Button>
            )}
            {revealed && (
              <>
                <div className="answer step-answer reveal-in">{s.answer}</div>
                {s.rationale && <p className="muted small" style={{ marginTop: 6 }}>{s.rationale}</p>}
                {isCurrent && (
                  <Button className="stack-sm" onClick={() => { setStep(step + 1); setShown(false) }}>
                    {step + 1 >= steps.length ? t.views.finishCase : t.views.nextStep}
                  </Button>
                )}
              </>
            )}
          </div>
        )
      })}
      {finished && (
        <>
          <p className="muted stack">{t.views.caseGrade}</p>
          <GradeBar itemId={item.id} onGrade={(g) => onDone(g)} />
          <ItemFooter item={item} />
        </>
      )}
    </>
  )
}
