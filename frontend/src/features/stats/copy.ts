import { defineCopy } from '@/shared/i18n'
import { plural } from '@/shared/lib/format'

const pluralFr = (n: number, one: string, many: string) => `${n} ${n <= 1 ? one : many}`

export const COPY = defineCopy({
  en: {
    eyebrow: 'Progress', title: 'The habit is becoming knowledge.', lead: 'Consistency, recall and mastery, from every review you have made.',
    streak: (_n: number) => 'day streak', recall: 'recall quality', thisWeek: 'this week', vsLastWeek: 'vs last week',
    weekly: 'Weekly study time', target: (h: string) => `Target · ${h}`, week: (n: number) => `W${n}`, now: 'Now', hours: (m: number) => (m >= 60 ? `${(m / 60).toFixed(m % 60 ? 1 : 0)}h` : `${m}m`),
    strongest: 'Strongest areas', milestones: 'Milestones', longest: 'Longest streak', prompts: 'Reviews completed', onTrack: 'Courses on track', stable: 'Items stable',
    activity: 'Activity', pastYear: 'past year',
    graphLabel: (reviews: number, days: number, longest: number) => `${plural(reviews, 'review')}, ${plural(days, 'active day')}, longest streak ${plural(longest, 'day')}`,
    nothingYet: 'Your first reviews will show up here.',
  },
  fr: {
    eyebrow: 'Progression', title: 'L’habitude devient du savoir.', lead: 'Régularité, rappel et maîtrise, à partir de chaque révision faite.',
    streak: (n: number) => (n <= 1 ? 'jour d’affilée' : 'jours d’affilée'), recall: 'qualité du rappel', thisWeek: 'cette semaine', vsLastWeek: 'vs la semaine dernière',
    weekly: 'Temps d’étude hebdomadaire', target: (h: string) => `Objectif · ${h}`, week: (n: number) => `S${n}`, now: 'Maintenant', hours: (m: number) => (m >= 60 ? `${(m / 60).toFixed(m % 60 ? 1 : 0)} h` : `${m} min`),
    strongest: 'Points forts', milestones: 'Jalons', longest: 'Plus longue série', prompts: 'Révisions faites', onTrack: 'Cours dans le rythme', stable: 'Éléments stables',
    activity: 'Activité', pastYear: 'année écoulée',
    graphLabel: (reviews: number, days: number, longest: number) =>
      `${pluralFr(reviews, 'révision', 'révisions')}, ${pluralFr(days, 'jour actif', 'jours actifs')}, plus longue série ${pluralFr(longest, 'jour', 'jours')}`,
    nothingYet: 'Vos premières révisions apparaîtront ici.',
  },
})
