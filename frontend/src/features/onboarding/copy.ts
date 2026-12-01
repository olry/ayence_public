import { defineCopy } from '@/shared/i18n'

export const COPY = defineCopy({
  en: {
    step: (n: number) => `Step ${n} of 2`,
    title1: 'About you', lead1: 'Questions matched to your subject and your level.',
    name: 'What should we call you?',
    domain: 'What do you study?',
    other: 'Which field?', otherHint: 'In your own words.',
    school: 'Where do you study?', schoolHint: 'Optional.', schoolPlaceholder: 'University or college',
    continue: 'Continue',
    title2: 'Your first course', lead2: 'Material and questions live in a course. Rename it or add more later.',
    course: 'Course name',
    commit: 'Commit and start', starting: 'Setting up', skip: 'Skip for now', back: 'Back',
    commitLabel: 'I commit to studying', commitHint: 'A day counts when you clear what is due. The other days are rest. You can change this any time.', daysAWeek: (n: number) => `${n} days a week`,
    vName: 'Enter a name.', vDomain: 'Choose a field of study.', vOther: 'Say which field.', generic: 'Something went wrong. Try again.',
  },
  fr: {
    step: (n: number) => `Étape ${n} sur 2`,
    title1: 'À propos de vous', lead1: 'Des questions adaptées à votre matière et à votre niveau.',
    name: 'Comment doit-on vous appeler ?',
    domain: 'Qu’étudiez-vous ?',
    other: 'Quel domaine ?', otherHint: 'Dans vos mots.',
    school: 'Où étudiez-vous ?', schoolHint: 'Facultatif.', schoolPlaceholder: 'Université ou cégep',
    continue: 'Continuer',
    title2: 'Votre premier cours', lead2: 'Les documents et les questions vivent dans un cours. Renommez-le ou ajoutez-en d’autres plus tard.',
    course: 'Nom du cours',
    commit: 'Je m’engage et je commence', starting: 'Préparation', skip: 'Passer pour l’instant', back: 'Retour',
    commitLabel: 'Je m’engage à étudier', commitHint: 'Un jour compte quand vous revoyez ce qui est dû. Les autres jours sont du repos. Modifiable à tout moment.', daysAWeek: (n: number) => `${n} jours par semaine`,
    vName: 'Saisissez un nom.', vDomain: 'Choisissez un domaine d’études.', vOther: 'Précisez le domaine.', generic: 'Une erreur est survenue. Réessayez.',
  },
})
