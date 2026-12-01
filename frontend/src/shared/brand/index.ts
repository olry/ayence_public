import { THEMES } from '@/shared/theme/themes'

import { readBrand, type Brand } from './read'

export type { Brand } from './read'

export const BRAND: Brand = readBrand(import.meta.env, THEMES.map((t) => t.id))

function elide(word: 'de' | 'que', name: string) {
  return /^[aeiouyhàâäéèêëîïôöûüœ]/i.test(name) ? `${word.slice(0, -1)}’${name}` : `${word} ${name}`
}

export const BRAND_DE = elide('de', BRAND.name)
export const BRAND_QUE = elide('que', BRAND.name)
