import type { ReactNode } from 'react'

import { BRAND } from '@/shared/brand'
import type { Lang } from '@/shared/i18n'

export interface Slide {
  kind: string
  course: string
  source: string
  body: ReactNode
}

function Mcq({ stem, options }: { stem: string; options: { text: string; why: string; correct?: boolean; flag?: string }[] }) {
  return (
    <>
      <p className="au-stem">{stem}</p>
      <ol className="au-options">
        {options.map((o, i) => (
          <li key={i} className={o.correct ? 'is-correct' : undefined}>
            <span className="au-opt">{o.text}{o.correct && <span className="au-flag"> {o.flag}</span>}</span>
            <span className="au-why">{o.why}</span>
          </li>
        ))}
      </ol>
    </>
  )
}

function Back({ kicker, text }: { kicker: string; text: string }) {
  return <div className="au-back"><span className="au-kicker">{kicker}</span><p>{text}</p></div>
}

function Grades({ stem, grades, note }: { stem: string; grades: [string, string][]; note: string }) {
  return (
    <>
      <p className="au-stem">{stem}</p>
      <ul className="au-grades">
        {grades.map(([g, when], i) => (
          <li key={g} className={i === 2 ? 'is-picked' : undefined}><span className="au-grade">{g}</span><span className="au-when">{when}</span></li>
        ))}
      </ul>
      <p className="au-note">{note}</p>
    </>
  )
}

export const SLIDES: Record<Lang, Slide[]> = {
  en: [
    {
      kind: 'Multiple choice', course: 'Research methods', source: 'lecture_04.pdf, p.12',
      body: <Mcq stem="A study finds a correlation of 0.8 between hours of sleep and exam scores. Which conclusion is supported?" options={[
        { text: 'More sleep causes higher scores.', why: 'Correlation alone does not establish cause. A third factor could drive both.' },
        { text: 'The two variables tend to rise together.', why: 'A strong positive correlation describes exactly this and nothing more.', correct: true, flag: 'Correct' },
        { text: 'There is no meaningful relationship.', why: '0.8 is a strong correlation. The relationship is real even if its cause is unknown.' },
        { text: 'Higher scores cause more sleep.', why: 'Correlation is symmetric. It cannot tell you which direction the effect runs.' },
      ]} />,
    },
    {
      kind: 'Cloze', course: 'Chemistry', source: 'chapter_07_equilibrium.pdf, p.3',
      body: (
        <>
          <p className="au-stem">When the pressure on a gaseous system at equilibrium is increased, the equilibrium shifts toward the side with <span className="au-blank">fewer</span> moles of gas.</p>
          <p className="au-note">Type the missing word. {BRAND.name} accepts the phrasing your notes use, then shows the sentence as written on the page.</p>
        </>
      ),
    },
    {
      kind: 'Flashcard', course: 'History', source: 'seminar_02_handout.pdf, p.1',
      body: <><p className="au-stem">What principle did the Peace of Westphalia (1648) establish for European states?</p><Back kicker="Back" text="Territorial sovereignty: each ruler decides the affairs of their own state, and outside powers do not intervene." /></>,
    },
    {
      kind: 'Case', course: 'Microeconomics', source: 'week_05_slides.pdf, p.18',
      body: (
        <>
          <p className="au-scenario">A city caps rents at 20% below the market rate. Two years later, far fewer flats are listed and waiting lists have grown.</p>
          <p className="au-stem">Which concept explains the outcome?</p>
          <Back kicker="Model answer" text="A binding price ceiling creates a shortage: quantity demanded rises while quantity supplied falls." />
        </>
      ),
    },
    {
      kind: 'Free recall', course: 'Intro to programming', source: 'lecture_06_data_structures.pdf, p.7',
      body: <><p className="au-stem">Without looking, explain the difference between a stack and a queue and name one use of each.</p><Back kicker="Then compare with your notes" text="Stack: last in, first out. The call stack. Queue: first in, first out. Print jobs, task scheduling." /></>,
    },
    {
      kind: 'After you answer', course: 'Every course', source: 'your review history',
      body: <Grades stem="Rate how it went. The next date comes from how well you have known this item so far." grades={[['Again', '10 min'], ['Hard', '2 days'], ['Good', '6 days'], ['Easy', '15 days']]} note="Timed exams draw from the same bank and are marked at the end, with every option explained." />,
    },
  ],
  fr: [
    {
      kind: 'Choix multiple', course: 'Méthodes de recherche', source: 'cours_04.pdf, p. 12',
      body: <Mcq stem="Une étude trouve une corrélation de 0,8 entre les heures de sommeil et les notes d’examen. Quelle conclusion est justifiée ?" options={[
        { text: 'Dormir plus fait monter les notes.', why: 'Une corrélation seule n’établit pas la cause. Un troisième facteur peut expliquer les deux.' },
        { text: 'Les deux variables tendent à augmenter ensemble.', why: 'Une forte corrélation positive décrit exactement cela, et rien de plus.', correct: true, flag: 'Correct' },
        { text: 'Il n’y a pas de relation significative.', why: '0,8 est une corrélation forte. La relation est réelle même si sa cause est inconnue.' },
        { text: 'De meilleures notes font dormir davantage.', why: 'La corrélation est symétrique. Elle ne dit pas dans quel sens va l’effet.' },
      ]} />,
    },
    {
      kind: 'Texte à trous', course: 'Chimie', source: 'chapitre_07_equilibre.pdf, p. 3',
      body: (
        <>
          <p className="au-stem">Quand on augmente la pression d’un système gazeux à l’équilibre, l’équilibre se déplace vers le côté où il y a <span className="au-blank">le moins</span> de moles de gaz.</p>
          <p className="au-note">Saisissez le mot manquant. {BRAND.name} accepte la formulation de vos notes, puis affiche la phrase telle qu’elle figure sur la page.</p>
        </>
      ),
    },
    {
      kind: 'Carte mémoire', course: 'Histoire', source: 'seminaire_02_polycopie.pdf, p. 1',
      body: <><p className="au-stem">Quel principe la paix de Westphalie (1648) a-t-elle établi pour les États européens ?</p><Back kicker="Verso" text="La souveraineté territoriale : chaque souverain décide des affaires de son État, et les puissances extérieures n’interviennent pas." /></>,
    },
    {
      kind: 'Cas pratique', course: 'Microéconomie', source: 'semaine_05_diapos.pdf, p. 18',
      body: (
        <>
          <p className="au-scenario">Une ville plafonne les loyers 20 % sous le prix du marché. Deux ans plus tard, bien moins de logements sont proposés et les listes d’attente s’allongent.</p>
          <p className="au-stem">Quel concept explique ce résultat ?</p>
          <Back kicker="Réponse modèle" text="Un plafond de prix contraignant crée une pénurie : la quantité demandée augmente tandis que la quantité offerte diminue." />
        </>
      ),
    },
    {
      kind: 'Rappel libre', course: 'Introduction à la programmation', source: 'cours_06_structures_de_donnees.pdf, p. 7',
      body: <><p className="au-stem">Sans regarder, expliquez la différence entre une pile et une file et donnez un usage de chacune.</p><Back kicker="Puis comparez avec vos notes" text="Pile : dernier entré, premier sorti. La pile d’appels. File : premier entré, premier sorti. Files d’impression, ordonnancement des tâches." /></>,
    },
    {
      kind: 'Après votre réponse', course: 'Tous les cours', source: 'votre historique de révision',
      body: <Grades stem="Évaluez comment ça s’est passé. La prochaine date dépend de votre maîtrise de cet élément jusqu’ici." grades={[['Encore', '10 min'], ['Difficile', '2 jours'], ['Bien', '6 jours'], ['Facile', '15 jours']]} note="Les examens chronométrés puisent dans la même banque et sont corrigés à la fin, chaque option étant expliquée." />,
    },
  ],
}
