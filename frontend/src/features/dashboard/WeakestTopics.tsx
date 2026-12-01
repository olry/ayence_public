import { Link } from 'react-router-dom'

import { useCopy } from '@/shared/i18n'
import { Button, IconArrowRight, MasteryList, Widget } from '@/shared/ui'

import { COPY } from './copy'
import type { WeakTopic } from './useDashboard'

export function WeakestTopics({ topics }: { topics: WeakTopic[] }) {
  const t = useCopy(COPY)
  if (topics.length === 0) return null
  return (
    <Widget
      title={t.weakest}
      aside={t.weakestHint}
      footer={<><span>{t.weakestFoot}</span><Button variant="text" to="/topics">{t.allTopics}<IconArrowRight size={11} /></Button></>}
    >
      <MasteryList rows={topics.map((x) => ({ key: x.id, name: <Link to={`/study/session?topic=${x.id}`} className="weak-link">{x.name}</Link>, pct: x.pct }))} />
    </Widget>
  )
}
