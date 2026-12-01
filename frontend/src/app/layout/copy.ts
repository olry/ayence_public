import { defineCopy } from '@/shared/i18n'
import { BRAND } from '@/shared/brand'

export const COPY = defineCopy({
  en: {
    today: 'Today', study: 'Study', cards: 'Cards', materials: 'Materials', topics: 'Topics', exam: 'Exam', progress: 'Progress', anatomy: 'Anatomy', settings: 'Settings',
    reviewState: 'Review state',
    states: { overdue: 'Overdue', due: 'Due today', new: 'New', learning: 'Learning', almost: 'Almost', known: 'Known' },
    stateHint: {
      overdue: 'Due before today; part of Due today. Click to review them first.',
      due: 'Everything due now, overdue included. Click to clear it.',
      new: 'Never seen. Click to meet them.',
      learning: 'Seen, but not yet holding a week. Click to drill them.',
      almost: 'Holding one to three weeks. Click to firm them up.',
      known: 'Holding three weeks or more. Click to check them.',
    },
    field: 'Field', signOut: 'Sign out', account: 'Account menu', menu: 'Open navigation', closeMenu: 'Close navigation',
    verify: 'Your email is not confirmed yet. ', sent: 'Link sent. Check the spam folder too.', resend: 'Resend the link',
    reconnecting: `Cannot reach ${BRAND.name} right now. Trying again.`,
    locale: 'en-GB',
  },
  fr: {
    today: 'Aujourd’hui', study: 'Étudier', cards: 'Cartes', materials: 'Documents', topics: 'Sujets', exam: 'Examen', progress: 'Progression', anatomy: 'Anatomie', settings: 'Paramètres',
    reviewState: 'État des révisions',
    states: { overdue: 'En retard', due: 'Dus aujourd’hui', new: 'Nouveaux', learning: 'En cours', almost: 'Presque', known: 'Acquis' },
    stateHint: {
      overdue: 'Dus avant aujourd’hui ; inclus dans les dus du jour. Cliquez pour les revoir d’abord.',
      due: 'Tout ce qui est dû maintenant, retards compris. Cliquez pour tout revoir.',
      new: 'Jamais vus. Cliquez pour les découvrir.',
      learning: 'Vus, mais pas encore tenus une semaine. Cliquez pour les travailler.',
      almost: 'Tenus d’une à trois semaines. Cliquez pour les consolider.',
      known: 'Tenus trois semaines ou plus. Cliquez pour les vérifier.',
    },
    field: 'Domaine', signOut: 'Se déconnecter', account: 'Menu du compte', menu: 'Ouvrir la navigation', closeMenu: 'Fermer la navigation',
    verify: 'Votre e-mail n’est pas encore confirmé. ', sent: 'Lien envoyé. Vérifiez aussi les indésirables.', resend: 'Renvoyer le lien',
    reconnecting: `${BRAND.name} est injoignable pour le moment. Nouvel essai en cours.`,
    locale: 'fr-FR',
  },
})
