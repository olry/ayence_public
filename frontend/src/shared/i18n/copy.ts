import type { Lang } from './LangProvider'
import { useLang } from './LangProvider'

export type Copy<T> = Record<Lang, T>

export function defineCopy<T>(copy: { en: T; fr: T }): Copy<T> {
  return copy
}

export function useCopy<T>(copy: Copy<T>): T {
  const { lang } = useLang()
  return copy[lang]
}
