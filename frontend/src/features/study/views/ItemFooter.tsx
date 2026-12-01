import { useCopy } from '@/shared/i18n'
import type { StudyItem } from '@/shared/types'

import { COPY } from '../copy'

export function ItemFooter({ item }: { item: StudyItem }) {
  const t = useCopy(COPY)
  return (
    <>
      {item.verify && <p className="sample stack center">{t.views.unverified}</p>}
      <p className="item-source">{t.views.source} {item.source}</p>
    </>
  )
}
