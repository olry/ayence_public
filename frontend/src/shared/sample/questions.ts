import type { Lang } from '@/shared/i18n'

interface ExampleQuestion {
  course: string
  source: string
  stem: string
  options: { text: string; correct?: boolean; why: string }[]
}

type Group = 'health' | 'science' | 'business' | 'default'

const GROUP: Record<string, Group> = {
  nursing: 'health', medicine: 'health', pharmacy: 'health', dentistry: 'health', 'allied-health': 'health', veterinary: 'health',
  biology: 'science', chemistry: 'science', physics: 'science', mathematics: 'science', 'earth-environment': 'science', engineering: 'science', 'computer-science': 'science',
  business: 'business', economics: 'business', law: 'business', accounting: 'business',
}

const EXAMPLES: Record<Group, Record<Lang, ExampleQuestion>> = {
  health: {
    en: {
      course: 'Physiology', source: 'lecture_03_acid_base.pdf, p.9',
      stem: 'A patient’s blood gas shows a low pH with a raised PaCO₂ and a raised HCO₃. Which state does this describe?',
      options: [
        { text: 'Metabolic acidosis', why: 'In metabolic acidosis the bicarbonate falls; here it is raised.' },
        { text: 'Partially compensated respiratory acidosis', correct: true, why: 'The raised CO₂ moves opposite to pH, so the cause is respiratory; the raised HCO₃ is renal compensation that has not yet restored the pH.' },
        { text: 'Fully compensated respiratory acidosis', why: 'Full compensation would have brought the pH back into range.' },
        { text: 'Metabolic alkalosis', why: 'The pH is low. Alkalosis would raise it.' },
      ],
    },
    fr: {
      course: 'Physiologie', source: 'cours_03_equilibre_acidobasique.pdf, p. 9',
      stem: 'Un gaz du sang montre un pH bas, une PaCO₂ élevée et un HCO₃ élevé. De quel état s’agit-il ?',
      options: [
        { text: 'Acidose métabolique', why: 'Dans l’acidose métabolique, le bicarbonate baisse ; ici il est élevé.' },
        { text: 'Acidose respiratoire partiellement compensée', correct: true, why: 'Le CO₂ élevé varie à l’inverse du pH : la cause est respiratoire ; le HCO₃ élevé est une compensation rénale qui n’a pas encore ramené le pH dans la norme.' },
        { text: 'Acidose respiratoire entièrement compensée', why: 'Une compensation complète aurait ramené le pH dans la norme.' },
        { text: 'Alcalose métabolique', why: 'Le pH est bas. Une alcalose l’élèverait.' },
      ],
    },
  },
  science: {
    en: {
      course: 'Chemistry', source: 'chapter_07_equilibrium.pdf, p.3',
      stem: 'The pressure on a gaseous system at equilibrium is increased. Toward which side does the equilibrium shift?',
      options: [
        { text: 'The side with more moles of gas', why: 'More moles would raise the pressure further, the opposite of what the system does.' },
        { text: 'The side with fewer moles of gas', correct: true, why: 'Le Chatelier: the system counteracts the change by reducing the number of gas molecules.' },
        { text: 'It does not shift', why: 'Pressure changes the position of any equilibrium with unequal moles of gas on each side.' },
        { text: 'Toward the endothermic direction', why: 'Temperature, not pressure, decides that.' },
      ],
    },
    fr: {
      course: 'Chimie', source: 'chapitre_07_equilibre.pdf, p. 3',
      stem: 'On augmente la pression d’un système gazeux à l’équilibre. Vers quel côté l’équilibre se déplace-t-il ?',
      options: [
        { text: 'Le côté avec le plus de moles de gaz', why: 'Plus de moles ferait monter la pression davantage, l’inverse de ce que fait le système.' },
        { text: 'Le côté avec le moins de moles de gaz', correct: true, why: 'Le Chatelier : le système s’oppose au changement en réduisant le nombre de molécules de gaz.' },
        { text: 'Il ne se déplace pas', why: 'La pression déplace tout équilibre dont les deux côtés n’ont pas le même nombre de moles de gaz.' },
        { text: 'Dans le sens endothermique', why: 'C’est la température qui décide de cela, pas la pression.' },
      ],
    },
  },
  business: {
    en: {
      course: 'Microeconomics', source: 'week_05_slides.pdf, p.18',
      stem: 'A city caps rents at 20% below the market rate. Two years later far fewer flats are listed. Which concept explains this?',
      options: [
        { text: 'A price floor', why: 'A floor sits above the market price. This cap sits below it.' },
        { text: 'A binding price ceiling', correct: true, why: 'A ceiling below the market price raises quantity demanded and lowers quantity supplied: a shortage.' },
        { text: 'Market equilibrium', why: 'At equilibrium there is no shortage.' },
        { text: 'A positive externality', why: 'Externalities concern third parties, not the price control itself.' },
      ],
    },
    fr: {
      course: 'Microéconomie', source: 'semaine_05_diapos.pdf, p. 18',
      stem: 'Une ville plafonne les loyers 20 % sous le prix du marché. Deux ans plus tard, bien moins de logements sont proposés. Quel concept l’explique ?',
      options: [
        { text: 'Un prix plancher', why: 'Un plancher se situe au-dessus du prix du marché. Ce plafond est en dessous.' },
        { text: 'Un plafond de prix contraignant', correct: true, why: 'Un plafond sous le prix du marché augmente la quantité demandée et réduit la quantité offerte : une pénurie.' },
        { text: 'L’équilibre du marché', why: 'À l’équilibre, il n’y a pas de pénurie.' },
        { text: 'Une externalité positive', why: 'Les externalités concernent des tiers, pas le contrôle des prix lui-même.' },
      ],
    },
  },
  default: {
    en: {
      course: 'Research methods', source: 'lecture_04.pdf, p.12',
      stem: 'A study finds a correlation of 0.8 between hours of sleep and exam scores. Which conclusion is supported?',
      options: [
        { text: 'More sleep causes higher scores', why: 'Correlation alone does not establish cause.' },
        { text: 'The two variables tend to rise together', correct: true, why: 'A strong positive correlation describes exactly this and nothing more.' },
        { text: 'There is no meaningful relationship', why: '0.8 is a strong correlation.' },
        { text: 'Higher scores cause more sleep', why: 'Correlation is symmetric; it cannot tell you the direction.' },
      ],
    },
    fr: {
      course: 'Méthodes de recherche', source: 'cours_04.pdf, p. 12',
      stem: 'Une étude trouve une corrélation de 0,8 entre les heures de sommeil et les notes d’examen. Quelle conclusion est justifiée ?',
      options: [
        { text: 'Dormir plus fait monter les notes', why: 'Une corrélation seule n’établit pas la cause.' },
        { text: 'Les deux variables tendent à augmenter ensemble', correct: true, why: 'Une forte corrélation positive décrit exactement cela, et rien de plus.' },
        { text: 'Il n’y a pas de relation significative', why: '0,8 est une corrélation forte.' },
        { text: 'De meilleures notes font dormir davantage', why: 'La corrélation est symétrique ; elle ne dit pas le sens.' },
      ],
    },
  },
}

export function exampleQuestion(domain: string | null | undefined, lang: Lang): ExampleQuestion {
  return EXAMPLES[GROUP[domain ?? ''] ?? 'default'][lang]
}
