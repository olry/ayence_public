import type { Lang } from '@/shared/i18n'

interface Domain { code: string; label: Record<Lang, string>; course: Record<Lang, string> }
interface DomainGroup { label: Record<Lang, string>; domains: Domain[] }

export const DOMAIN_GROUPS: DomainGroup[] = [
  { label: { en: 'Health', fr: 'Santé' }, domains: [
    { code: 'nursing', label: { en: 'Nursing', fr: 'Soins infirmiers' }, course: { en: 'Anatomy and physiology', fr: 'Anatomie et physiologie' } },
    { code: 'medicine', label: { en: 'Medicine', fr: 'Médecine' }, course: { en: 'Pathophysiology', fr: 'Physiopathologie' } },
    { code: 'pharmacy', label: { en: 'Pharmacy', fr: 'Pharmacie' }, course: { en: 'Pharmacology', fr: 'Pharmacologie' } },
    { code: 'dentistry', label: { en: 'Dentistry', fr: 'Médecine dentaire' }, course: { en: 'Oral anatomy', fr: 'Anatomie buccale' } },
    { code: 'allied-health', label: { en: 'Allied health', fr: 'Sciences de la santé' }, course: { en: 'Cardiopulmonary physiology', fr: 'Physiologie cardiorespiratoire' } },
    { code: 'veterinary', label: { en: 'Veterinary medicine', fr: 'Médecine vétérinaire' }, course: { en: 'Animal anatomy', fr: 'Anatomie animale' } },
  ] },
  { label: { en: 'Science', fr: 'Sciences' }, domains: [
    { code: 'biology', label: { en: 'Biology', fr: 'Biologie' }, course: { en: 'Cell biology', fr: 'Biologie cellulaire' } },
    { code: 'chemistry', label: { en: 'Chemistry', fr: 'Chimie' }, course: { en: 'Organic chemistry', fr: 'Chimie organique' } },
    { code: 'physics', label: { en: 'Physics', fr: 'Physique' }, course: { en: 'Mechanics', fr: 'Mécanique' } },
    { code: 'mathematics', label: { en: 'Mathematics', fr: 'Mathématiques' }, course: { en: 'Linear algebra', fr: 'Algèbre linéaire' } },
    { code: 'earth-environment', label: { en: 'Earth and environment', fr: 'Terre et environnement' }, course: { en: 'Earth systems', fr: 'Systèmes terrestres' } },
  ] },
  { label: { en: 'Engineering and technology', fr: 'Génie et technologie' }, domains: [
    { code: 'engineering', label: { en: 'Engineering', fr: 'Génie' }, course: { en: 'Statics', fr: 'Statique' } },
    { code: 'computer-science', label: { en: 'Computer science', fr: 'Informatique' }, course: { en: 'Data structures', fr: 'Structures de données' } },
    { code: 'architecture', label: { en: 'Architecture', fr: 'Architecture' }, course: { en: 'Building construction', fr: 'Construction des bâtiments' } },
  ] },
  { label: { en: 'Business and law', fr: 'Affaires et droit' }, domains: [
    { code: 'business', label: { en: 'Business', fr: 'Gestion' }, course: { en: 'Introduction to marketing', fr: 'Introduction au marketing' } },
    { code: 'economics', label: { en: 'Economics', fr: 'Économie' }, course: { en: 'Microeconomics', fr: 'Microéconomie' } },
    { code: 'law', label: { en: 'Law', fr: 'Droit' }, course: { en: 'Contract law', fr: 'Droit des contrats' } },
    { code: 'accounting', label: { en: 'Accounting', fr: 'Comptabilité' }, course: { en: 'Financial accounting', fr: 'Comptabilité financière' } },
  ] },
  { label: { en: 'Humanities and social sciences', fr: 'Sciences humaines et sociales' }, domains: [
    { code: 'psychology', label: { en: 'Psychology', fr: 'Psychologie' }, course: { en: 'Cognitive psychology', fr: 'Psychologie cognitive' } },
    { code: 'education', label: { en: 'Education', fr: 'Éducation' }, course: { en: 'Learning theories', fr: 'Théories de l’apprentissage' } },
    { code: 'languages', label: { en: 'Languages', fr: 'Langues' }, course: { en: 'Grammar', fr: 'Grammaire' } },
    { code: 'history-philosophy', label: { en: 'History and philosophy', fr: 'Histoire et philosophie' }, course: { en: 'Modern history', fr: 'Histoire moderne' } },
    { code: 'social-work', label: { en: 'Social work', fr: 'Travail social' }, course: { en: 'Social policy', fr: 'Politiques sociales' } },
    { code: 'arts-design', label: { en: 'Arts and design', fr: 'Arts et design' }, course: { en: 'Design history', fr: 'Histoire du design' } },
  ] },
  { label: { en: 'Other', fr: 'Autre' }, domains: [
    { code: 'other', label: { en: 'Something else', fr: 'Autre chose' }, course: { en: '', fr: '' } },
  ] },
]

const DOMAINS: Domain[] = DOMAIN_GROUPS.flatMap((g) => g.domains)

function findDomain(code: string | null | undefined): Domain | undefined {
  return DOMAINS.find((d) => d.code === code)
}

export function domainLabel(code: string | null | undefined, lang: Lang): string {
  return findDomain(code)?.label[lang] ?? ''
}

export function domainCourse(code: string | null | undefined, lang: Lang): string {
  return findDomain(code)?.course[lang] ?? ''
}
