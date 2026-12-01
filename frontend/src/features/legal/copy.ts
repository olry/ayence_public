import { defineCopy } from '@/shared/i18n'
import { BRAND } from '@/shared/brand'

export const COPY = defineCopy({
  en: {
    documents: 'Documents', terms: 'Terms of Service', privacy: 'Privacy Policy',
    version: 'Version', updated: 'Updated', read: (min: number) => `${min} min read`,
    inShort: 'In short', contents: 'Contents',
    other: { terms: 'Read the Privacy Policy', privacy: 'Read the Terms of Service' },
    backApp: `Back to ${BRAND.name}`, backLogin: 'Back to sign in',
    locale: 'en-CA',
  },
  fr: {
    documents: 'Documents', terms: 'Conditions d’utilisation', privacy: 'Politique de confidentialité',
    version: 'Version', updated: 'Mise à jour le', read: (min: number) => `${min} min de lecture`,
    inShort: 'En bref', contents: 'Sommaire',
    other: { terms: 'Lire la Politique de confidentialité', privacy: 'Lire les Conditions d’utilisation' },
    backApp: `Retour à ${BRAND.name}`, backLogin: 'Retour à la connexion',
    locale: 'fr-CA',
  },
})
