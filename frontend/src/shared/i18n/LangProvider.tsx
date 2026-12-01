import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'

import { STORAGE_KEYS } from '@/shared/config'
import { readStorage, writeStorage } from '@/shared/lib/storage'

export type Lang = 'en' | 'fr'
export const LANGS: readonly Lang[] = ['en', 'fr']

interface LangValue {
  lang: Lang
  setLang: (lang: Lang) => void
  toggle: () => void
}

const LangContext = createContext<LangValue | null>(null)

function initial(): Lang {
  const saved = readStorage(STORAGE_KEYS.lang)
  if (saved === 'en' || saved === 'fr') return saved
  return typeof navigator !== 'undefined' && navigator.language.toLowerCase().startsWith('fr') ? 'fr' : 'en'
}

export function LangProvider({ children, defaultLang }: { children: ReactNode; defaultLang?: Lang }) {
  const [lang, setLang] = useState<Lang>(defaultLang ?? initial)

  useEffect(() => {
    document.documentElement.lang = lang
    writeStorage(STORAGE_KEYS.lang, lang)
  }, [lang])

  const toggle = useCallback(() => setLang((l) => (l === 'en' ? 'fr' : 'en')), [])
  const value = useMemo(() => ({ lang, setLang, toggle }), [lang, toggle])
  return <LangContext.Provider value={value}>{children}</LangContext.Provider>
}

export function useLang(): LangValue {
  const ctx = useContext(LangContext)
  if (!ctx) throw new Error('useLang must be used inside LangProvider')
  return ctx
}
