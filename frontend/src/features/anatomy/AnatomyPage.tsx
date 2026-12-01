import { defineCopy, useCopy } from '@/shared/i18n'

import './anatomy.css'

const COPY = defineCopy({
  en: {
    eyebrow: 'Coming soon', title: 'Anatomy, connected to what you are learning.',
    lead: 'Interactive systems and clinical landmarks will appear here once your course material supports them. The viewer is the step after the assistant connection.',
  },
  fr: {
    eyebrow: 'Bientôt', title: 'L’anatomie, reliée à ce que vous apprenez.',
    lead: 'Les systèmes interactifs et les repères cliniques apparaîtront ici dès que vos documents de cours le permettront. La visionneuse vient après la connexion de l’assistant.',
  },
})

export function AnatomyPage() {
  const t = useCopy(COPY)
  return (
    <div className="coming-soon">
      <div className="page-heading">
        <span className="eyebrow">{t.eyebrow}</span>
        <h1>{t.title}</h1>
        <p>{t.lead}</p>
      </div>
      <div className="coming-orbit" aria-hidden="true"><i /><i /><i /><b>○</b></div>
    </div>
  )
}
