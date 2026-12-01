import { defineCopy } from '@/shared/i18n'

export const COPY = defineCopy({
  en: {
    eyebrow: 'Knowledge map', title: 'Topics that need your attention.', lead: 'Mastery reflects recall strength, not just recent completion.',
    focus: 'Focus topic', mastery: 'mastery', items: (n: number) => `${n} ${n === 1 ? 'item' : 'items'}`, due: (n: number) => `${n} due`,
    lastReviewed: 'Last reviewed', never: 'not yet', dueNow: 'Due now', prompts: (n: number) => `${n} ${n === 1 ? 'prompt' : 'prompts'}`, nothing: 'nothing',
    readiness: 'Exam readiness', build: 'Build the foundation', nearly: 'Nearly ready', ready: 'Ready', examIn: (n: number) => ` · exam in ${n} ${n === 1 ? 'day' : 'days'}`,
    course: 'Course', review: 'Review this topic', empty: 'No topics yet. Add cards and each topic appears here with its mastery.',
    locale: 'en-GB',
  },
  fr: {
    eyebrow: 'Carte des connaissances', title: 'Les sujets qui demandent votre attention.', lead: 'La maîtrise reflète la force du rappel, pas seulement ce qui a été fait récemment.',
    focus: 'Sujet en cours', mastery: 'de maîtrise', items: (n: number) => `${n} élément${n > 1 ? 's' : ''}`, due: (n: number) => `${n} à revoir`,
    lastReviewed: 'Dernière révision', never: 'pas encore', dueNow: 'À revoir maintenant', prompts: (n: number) => `${n} question${n > 1 ? 's' : ''}`, nothing: 'rien',
    readiness: 'Préparation à l’examen', build: 'Poser les bases', nearly: 'Presque prêt', ready: 'Prêt', examIn: (n: number) => ` · examen dans ${n} jour${n > 1 ? 's' : ''}`,
    course: 'Cours', review: 'Réviser ce sujet', empty: 'Pas encore de sujets. Ajoutez des cartes et chaque sujet apparaît ici avec sa maîtrise.',
    locale: 'fr-FR',
  },
})
