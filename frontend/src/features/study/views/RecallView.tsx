import { useCopy } from '@/shared/i18n'

import { COPY } from '../copy'
import { GradeBar } from '../GradeBar'
import { ItemFooter } from './ItemFooter'
import { Reveal } from './Reveal'
import { useReveal, type ViewProps } from './shared'

export function RecallView({ item, onDone }: ViewProps) {
  const t = useCopy(COPY)
  const [revealed, reveal] = useReveal()
  return (
    <>
      <p className="study-kind">{t.views.freeRecall}</p>
      <h1 className="stem">{item.payload.prompt}</h1>
      {revealed ? (
        <div className="reveal-in">
          <p className="muted center">{t.views.gotAll}</p>
          <ul className="keypoints">{(item.payload.keyPoints ?? []).map((k) => <li key={k}>{k}</li>)}</ul>
          <GradeBar itemId={item.id} onGrade={(g) => onDone(g)} />
          <ItemFooter item={item} />
        </div>
      ) : (
        <>
          <p className="muted center">{t.views.recallLead}</p>
          <Reveal onClick={reveal}>{t.views.checkMyself}</Reveal>
        </>
      )}
    </>
  )
}
