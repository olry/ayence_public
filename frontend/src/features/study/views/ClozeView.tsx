import { Fragment, useMemo } from 'react'

import { useCopy } from '@/shared/i18n'

import { COPY } from '../copy'
import { GradeBar } from '../GradeBar'
import { ItemFooter } from './ItemFooter'
import { Reveal } from './Reveal'
import { useReveal, type ViewProps } from './shared'

export function ClozeView({ item, onDone }: ViewProps) {
  const t = useCopy(COPY)
  const [revealed, reveal] = useReveal()
  const parts = useMemo(() => (item.payload.text ?? '').split(/(\{\{[^}]+\}\})/g), [item.payload.text])
  return (
    <>
      <p className="study-kind">{t.views.kinds.cloze}</p>
      <h1 className="stem">
        {parts.map((p, i) =>
          p.startsWith('{{') ? (
            <span key={i} className={revealed ? 'blank shown' : 'blank'}>{p.slice(2, -2)}</span>
          ) : (
            <Fragment key={i}>{p}</Fragment>
          ),
        )}
      </h1>
      {revealed ? (
        <>
          {item.payload.extra && <p className="muted answer-extra reveal-in">{item.payload.extra}</p>}
          <GradeBar itemId={item.id} onGrade={(g) => onDone(g)} />
          <ItemFooter item={item} />
        </>
      ) : (
        <Reveal onClick={reveal}>{t.views.reveal}</Reveal>
      )}
    </>
  )
}
