import { useCopy } from '@/shared/i18n'

import { COPY } from '../copy'
import { GradeBar } from '../GradeBar'
import { ItemFooter } from './ItemFooter'
import { Reveal } from './Reveal'
import { useReveal, type ViewProps } from './shared'

export function CardView({ item, onDone }: ViewProps) {
  const t = useCopy(COPY)
  const [revealed, reveal] = useReveal()
  return (
    <>
      <p className="study-kind">{t.views.kinds.card}</p>
      <h1 className="stem">{item.payload.front}</h1>
      {revealed ? (
        <>
          <div className="answer reveal-in">{item.payload.back}</div>
          {item.payload.extra && <p className="muted answer-extra reveal-in">{item.payload.extra}</p>}
          <GradeBar itemId={item.id} onGrade={(g) => onDone(g)} />
          <ItemFooter item={item} />
        </>
      ) : (
        <Reveal onClick={reveal}>{t.views.showAnswer}</Reveal>
      )}
    </>
  )
}
