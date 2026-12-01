import { CardView } from './CardView'
import { CaseView } from './CaseView'
import { ClozeView } from './ClozeView'
import { McqView } from './McqView'
import { RecallView } from './RecallView'
import type { ViewProps } from './shared'

export function ItemView(props: ViewProps) {
  switch (props.item.type) {
    case 'cloze': return <ClozeView {...props} />
    case 'mcq': return <McqView {...props} />
    case 'case': return <CaseView {...props} />
    case 'recall': return <RecallView {...props} />
    case 'card':
    default: return <CardView {...props} />
  }
}
