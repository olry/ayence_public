import { defineCopy } from '@/shared/i18n'
import { BRAND } from '@/shared/brand'

export const COPY = defineCopy({
  en: {
    eyebrow: 'Your deck', title: 'Cards, written by you.', lead: `A question on the front, the answer on the back. ${BRAND.name} decides when each one comes back.`,
    course: 'Course', noCourses: 'Create a course first.', toCourses: 'Go to courses',
    newCard: 'New card', addCards: 'Add cards', oneCard: 'One card', search: 'Search cards', noMatch: (q: string) => `No card matches “${q}”.`, topic: 'Topic', newTopic: 'New topic', topicName: 'Topic name', topicHint: 'A chapter, a lecture, a theme. Cards are grouped and scored by topic.',
    front: 'Front', frontHint: 'The question, a term, a prompt.', back: 'Back', backHint: 'The answer. Keep it short enough to check at a glance.', extra: 'Extra', extraHint: 'Optional. A note shown with the answer.',
    add: 'Add card', added: 'Card added.', addedMany: (n: number) => `${n} ${n === 1 ? 'card' : 'cards'} added.`, failed: 'Could not save. Try again.',
    needTopic: 'Name the topic.', needFront: 'Write the front.', needBack: 'Write the back.',
    many: 'Several at once', manyLead: 'One card per line: the front, a tab or a semicolon, then the back.', manyPlaceholder: 'Tidal volume; the air moved in one normal breath',
    addMany: 'Add these', nothingParsed: 'No line had both a front and a back.',
    addedSome: (n: number, left: number) => `${n} ${n === 1 ? 'card' : 'cards'} added. ${left === 1 ? 'The line left in the box has' : `The ${left} lines left in the box have`} no front and back to split: put a tab or a semicolon between them.`,
    source: 'Written by hand',
    list: 'In this course', count: (n: number) => `${n} ${n === 1 ? 'card' : 'cards'}`, empty: 'No cards yet. The first one goes in on the left.',
    kinds: { card: 'card', cloze: 'cloze', mcq: 'question', case: 'case', recall: 'recall' },
    edit: 'Edit', del: 'Delete', confirmDelete: 'Delete this card? Its reviews stay in your history.', confirm: 'Delete', cancel: 'Cancel',
    save: 'Save', text: 'Text', textHint: 'Blanks go in double braces: {{like this}}.', rowActions: (front: string) => `Actions for “${front}”`,
    anki: {
      import: 'Import Anki deck', export: 'Export to Anki',
      imported: (items: number, topics: number, skipped: number) => `${items} ${items === 1 ? 'card' : 'cards'} added across ${topics} ${topics === 1 ? 'deck' : 'decks'}${skipped ? `, ${skipped} skipped` : ''}.`,
      importFailed: 'Could not import that deck.', exportFailed: 'Could not export the course.',
    },
  },
  fr: {
    eyebrow: 'Votre paquet', title: 'Des cartes, écrites par vous.', lead: `Une question au recto, la réponse au verso. ${BRAND.name} décide quand chacune revient.`,
    course: 'Cours', noCourses: 'Créez d’abord un cours.', toCourses: 'Voir les cours',
    newCard: 'Nouvelle carte', addCards: 'Ajouter des cartes', oneCard: 'Une carte', search: 'Chercher une carte', noMatch: (q: string) => `Aucune carte ne correspond à « ${q} ».`, topic: 'Sujet', newTopic: 'Nouveau sujet', topicName: 'Nom du sujet', topicHint: 'Un chapitre, un cours, un thème. Les cartes sont regroupées et notées par sujet.',
    front: 'Recto', frontHint: 'La question, un terme, une consigne.', back: 'Verso', backHint: 'La réponse. Assez courte pour se vérifier d’un coup d’œil.', extra: 'Complément', extraHint: 'Facultatif. Une note affichée avec la réponse.',
    add: 'Ajouter la carte', added: 'Carte ajoutée.', addedMany: (n: number) => `${n} carte${n > 1 ? 's' : ''} ajoutée${n > 1 ? 's' : ''}.`, failed: 'Impossible d’enregistrer. Réessayez.',
    needTopic: 'Nommez le sujet.', needFront: 'Écrivez le recto.', needBack: 'Écrivez le verso.',
    many: 'Plusieurs à la fois', manyLead: 'Une carte par ligne : le recto, une tabulation ou un point-virgule, puis le verso.', manyPlaceholder: 'Volume courant; l’air déplacé par une respiration normale',
    addMany: 'Ajouter celles-ci', nothingParsed: 'Aucune ligne n’avait à la fois un recto et un verso.',
    addedSome: (n: number, left: number) => `${n} carte${n > 1 ? 's' : ''} ajoutée${n > 1 ? 's' : ''}. ${left === 1 ? 'La ligne restée dans le champ n’a' : `Les ${left} lignes restées dans le champ n’ont`} pas de recto et de verso à séparer : mettez une tabulation ou un point-virgule entre les deux.`,
    source: 'Écrite à la main',
    list: 'Dans ce cours', count: (n: number) => `${n} carte${n > 1 ? 's' : ''}`, empty: 'Pas encore de cartes. La première se saisit à gauche.',
    kinds: { card: 'carte', cloze: 'texte à trous', mcq: 'question', case: 'cas', recall: 'rappel' },
    edit: 'Modifier', del: 'Supprimer', confirmDelete: 'Supprimer cette carte ? Ses révisions restent dans votre historique.', confirm: 'Supprimer', cancel: 'Annuler',
    save: 'Enregistrer', text: 'Texte', textHint: 'Les trous vont entre doubles accolades : {{comme ceci}}.', rowActions: (front: string) => `Actions pour « ${front} »`,
    anki: {
      import: 'Importer un paquet Anki', export: 'Exporter vers Anki',
      imported: (items: number, topics: number, skipped: number) => `${items} carte${items > 1 ? 's' : ''} ajoutée${items > 1 ? 's' : ''} dans ${topics} paquet${topics > 1 ? 's' : ''}${skipped ? `, ${skipped} ignorée${skipped > 1 ? 's' : ''}` : ''}.`,
      importFailed: 'Impossible d’importer ce paquet.', exportFailed: 'Impossible d’exporter le cours.',
    },
  },
})
