import type { Lang } from '@/shared/i18n'
import { BRAND, BRAND_QUE } from '@/shared/brand'

type Block = string | { list: string[] }
interface Section { id: string; title: string; blocks: Block[] }
export interface Doc { title: string; lead: string; short: string[]; sections: Section[] }
export type DocKey = 'terms' | 'privacy'

export const TERMS: Record<Lang, Doc> = {
  en: {
    title: 'Terms of Service',
    lead: 'What you agree to when you create an account.',
    short: [
      'You keep every right to what you upload, and it stays private to your courses.',
      `${BRAND.name} runs no AI of its own; the assistant you connect works under its own terms.`,
      'It is a study aid: verify figures, doses and procedures against your own material.',
      'You can delete your account at any time from Settings.',
    ],
    sections: [
      { id: 'service', title: 'The service', blocks: [
        `${BRAND.name} turns course material you upload into study questions, schedules your reviews, and runs practice exams. You need an account to use it. You are responsible for what happens under your account and for keeping your password to yourself.`,
      ] },
      { id: 'material', title: 'Your material', blocks: [
        `You keep every right to the files and notes you upload. You give ${BRAND.name} permission to store them, extract their text, and show them back to you and to members of the courses you add them to. Uploads are never made public and never shared outside a course you control. Only upload material you are allowed to use for your own study.`,
      ] },
      { id: 'assistant', title: 'Your AI assistant', blocks: [
        `${BRAND.name} does not run an AI model. When you connect an assistant you already use, it reads your material through ${BRAND.name} and writes questions into your course. That assistant's own terms apply to what it does. ${BRAND.name} validates what it writes and rejects anything that breaks the content rules, but you should still check questions against your own notes.`,
      ] },
      { id: 'sharing', title: 'Sharing a course', blocks: [
        'If you publish a course, only the generated questions are shared, under the licence you choose at that moment. Your uploaded files are not included.',
      ] },
      { id: 'use', title: 'Acceptable use', blocks: [
        'Do not upload material you have no right to use, attempt to access another person\'s account or data, or use the service to send spam or abuse. We may suspend accounts that do.',
      ] },
      { id: 'ending', title: 'Ending the account', blocks: [
        'You can delete your account at any time from Settings. Deletion removes your account, your review history, and the courses only you belonged to. A course shared with other members passes to its longest-standing member instead of disappearing on them.',
      ] },
      { id: 'warranty', title: 'No warranty', blocks: [
        `${BRAND.name} is provided as is. It is a study aid, not a source of truth: verify anything that matters, especially figures, doses, and procedures, against your own course material.`,
      ] },
      { id: 'changes', title: 'Changes', blocks: [
        'If these terms change in a way that affects you, we will show the new version the next time you sign in and ask you to accept it.',
      ] },
    ],
  },
  fr: {
    title: 'Conditions d’utilisation',
    lead: 'Ce que vous acceptez en créant un compte.',
    short: [
      'Vous conservez tous les droits sur ce que vous déposez, et cela reste privé à vos cours.',
      `${BRAND.name} n’exécute aucune IA ; l’assistant que vous connectez relève de ses propres conditions.`,
      'C’est une aide à l’étude : vérifiez chiffres, doses et procédures dans vos propres supports.',
      'Vous pouvez supprimer votre compte à tout moment depuis les Paramètres.',
    ],
    sections: [
      { id: 'service', title: 'Le service', blocks: [
        `${BRAND.name} transforme les documents de cours que vous déposez en questions d’étude, planifie vos révisions et organise des examens d’entraînement. Un compte est nécessaire. Vous êtes responsable de ce qui se passe sous votre compte et de la confidentialité de votre mot de passe.`,
      ] },
      { id: 'material', title: 'Vos documents', blocks: [
        `Vous conservez tous les droits sur les fichiers et notes que vous déposez. Vous autorisez ${BRAND.name} à les stocker, à en extraire le texte et à vous les afficher, à vous et aux membres des cours auxquels vous les ajoutez. Les documents déposés ne sont jamais rendus publics ni partagés en dehors d’un cours que vous contrôlez. Ne déposez que des documents que vous êtes autorisé à utiliser pour vos propres études.`,
      ] },
      { id: 'assistant', title: 'Votre assistant IA', blocks: [
        `${BRAND.name} n’exécute aucun modèle d’IA. Quand vous connectez un assistant que vous utilisez déjà, celui-ci lit vos documents via ${BRAND.name} et rédige des questions dans votre cours. Les conditions propres à cet assistant s’appliquent à ce qu’il fait. ${BRAND.name} valide ce qu’il écrit et rejette tout ce qui enfreint les règles de contenu, mais vous devez tout de même vérifier les questions par rapport à vos propres notes.`,
      ] },
      { id: 'sharing', title: 'Partager un cours', blocks: [
        'Si vous publiez un cours, seules les questions générées sont partagées, sous la licence que vous choisissez à ce moment-là. Vos fichiers déposés ne sont pas inclus.',
      ] },
      { id: 'use', title: 'Usage acceptable', blocks: [
        'Ne déposez pas de documents que vous n’avez pas le droit d’utiliser, ne tentez pas d’accéder au compte ou aux données d’une autre personne et n’utilisez pas le service pour envoyer du spam ou des abus. Nous pouvons suspendre les comptes qui le font.',
      ] },
      { id: 'ending', title: 'Fermer le compte', blocks: [
        'Vous pouvez supprimer votre compte à tout moment depuis les Paramètres. La suppression retire votre compte, votre historique de révision et les cours dont vous étiez le seul membre. Un cours partagé avec d’autres membres est transmis à son membre le plus ancien au lieu de disparaître.',
      ] },
      { id: 'warranty', title: 'Absence de garantie', blocks: [
        `${BRAND.name} est fourni tel quel. C’est une aide à l’étude, pas une source de vérité : vérifiez tout ce qui compte, en particulier les chiffres, les doses et les procédures, dans vos propres supports de cours.`,
      ] },
      { id: 'changes', title: 'Modifications', blocks: [
        'Si ces conditions changent d’une manière qui vous concerne, nous vous présenterons la nouvelle version lors de votre prochaine connexion et vous demanderons de l’accepter.',
      ] },
    ],
  },
}

export const PRIVACY: Record<Lang, Doc> = {
  en: {
    title: 'Privacy Policy',
    lead: `What ${BRAND.name} stores about you, why, and who can see it.`,
    short: [
      'We store your account, your uploads, the questions and answers in your courses, and a security log.',
      'Nothing is sold and nothing is used to train a model.',
      'Only you and the members of your courses can see your material.',
      'One cookie keeps you signed in. No tracking, no third-party cookies.',
    ],
    sections: [
      { id: 'store', title: 'What we store', blocks: [
        { list: [
          'Your email address, display name, and a hash of your password.',
          'The files you upload and the text extracted from them.',
          'The questions written into your courses, and your answers and ratings on them.',
          'A security log of sign-ins and account changes, with the IP address and browser they came from.',
        ] },
      ] },
      { id: 'purpose', title: 'What we use it for', blocks: [
        'To run the service for you: building your question bank, scheduling reviews, marking exams, and keeping your account safe. We do not sell your data and we do not use your material to train anything.',
      ] },
      { id: 'access', title: 'Who can see your material', blocks: [
        'You, and members of the courses you added it to. Nobody else. Uploaded files are never public, even when a course is published.',
      ] },
      { id: 'assistant', title: 'Your AI assistant', blocks: [
        `When you connect an assistant, it reads your course material through ${BRAND.name} in order to write questions. What the assistant's provider does with that text is governed by their privacy policy, not this one.`,
      ] },
      { id: 'cookies', title: 'Cookies', blocks: [
        'One cookie keeps you signed in. It is not used for tracking and there are no third-party cookies.',
      ] },
      { id: 'deletion', title: 'Deleting your data', blocks: [
        'Deleting your account from Settings removes your profile, your sessions, your review history, and every course only you belonged to, along with the files in it. The security log keeps your account id and nothing else, so we can still investigate abuse.',
      ] },
      { id: 'contact', title: 'Contact', blocks: [
        'Questions about your data can be sent to the address in the app footer.',
      ] },
    ],
  },
  fr: {
    title: 'Politique de confidentialité',
    lead: `Ce ${BRAND_QUE} conserve à votre sujet, pourquoi, et qui peut le voir.`,
    short: [
      'Nous conservons votre compte, vos documents, les questions et réponses de vos cours et un journal de sécurité.',
      'Rien n’est vendu et rien ne sert à entraîner un modèle.',
      'Seuls vous et les membres de vos cours peuvent voir vos documents.',
      'Un seul cookie vous garde connecté. Aucun pistage, aucun cookie tiers.',
    ],
    sections: [
      { id: 'store', title: 'Ce que nous conservons', blocks: [
        { list: [
          'Votre adresse e-mail, votre nom d’affichage et une empreinte de votre mot de passe.',
          'Les fichiers que vous déposez et le texte qui en est extrait.',
          'Les questions rédigées dans vos cours, ainsi que vos réponses et vos évaluations.',
          'Un journal de sécurité des connexions et des modifications de compte, avec l’adresse IP et le navigateur utilisés.',
        ] },
      ] },
      { id: 'purpose', title: 'À quoi cela sert', blocks: [
        'À faire fonctionner le service pour vous : constituer votre banque de questions, planifier vos révisions, corriger les examens et protéger votre compte. Nous ne vendons pas vos données et nous n’utilisons pas vos documents pour entraîner quoi que ce soit.',
      ] },
      { id: 'access', title: 'Qui peut voir vos documents', blocks: [
        'Vous, et les membres des cours auxquels vous les avez ajoutés. Personne d’autre. Les fichiers déposés ne sont jamais publics, même quand un cours est publié.',
      ] },
      { id: 'assistant', title: 'Votre assistant IA', blocks: [
        `Quand vous connectez un assistant, il lit vos documents de cours via ${BRAND.name} pour rédiger des questions. Ce que le fournisseur de l’assistant fait de ce texte relève de sa propre politique de confidentialité, pas de celle-ci.`,
      ] },
      { id: 'cookies', title: 'Cookies', blocks: [
        'Un seul cookie vous garde connecté. Il ne sert pas au pistage et il n’y a aucun cookie tiers.',
      ] },
      { id: 'deletion', title: 'Supprimer vos données', blocks: [
        'Supprimer votre compte depuis les Paramètres efface votre profil, vos sessions, votre historique de révision et chaque cours dont vous étiez le seul membre, avec ses fichiers. Le journal de sécurité conserve uniquement l’identifiant de votre compte, afin que nous puissions toujours enquêter sur d’éventuels abus.',
      ] },
      { id: 'contact', title: 'Contact', blocks: [
        'Les questions sur vos données peuvent être envoyées à l’adresse indiquée dans le pied de page de l’application.',
      ] },
    ],
  },
}
