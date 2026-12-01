import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'

import { BRAND } from '@/shared/brand'
import { STORAGE_KEYS } from '@/shared/config'
import { readStorage, writeStorage } from '@/shared/lib/storage'

import type { Scheme, Theme } from './define'
import { THEMES } from './themes'

const BY_ID = new Map(THEMES.map((t) => [t.id, t]))

export const AVAILABLE: Theme[] = BRAND.themes.map((id) => BY_ID.get(id)!)

function stored(): Theme {
  const saved = readStorage(STORAGE_KEYS.theme)
  const id = saved === 'dark' ? 'espresso' : saved === 'light' ? 'paper' : saved
  return (id && BRAND.themes.includes(id) ? BY_ID.get(id) : undefined) ?? BY_ID.get(BRAND.defaultTheme)!
}

export function applyTheme(theme: Theme) {
  const root = document.documentElement
  for (const [name, value] of Object.entries(theme.vars)) root.style.setProperty(`--${name}`, value)
  root.dataset.theme = theme.id
  root.dataset.scheme = theme.scheme
  root.style.colorScheme = theme.scheme

  let fonts = document.getElementById('theme-fonts') as HTMLLinkElement | null
  if (theme.fontsHref) {
    if (!fonts) {
      fonts = Object.assign(document.createElement('link'), { id: 'theme-fonts', rel: 'stylesheet' })
      document.head.append(fonts)
    }
    if (fonts.getAttribute('href') !== theme.fontsHref) fonts.href = theme.fontsHref
  } else fonts?.remove()

  document.querySelector('meta[name="theme-color"]')?.setAttribute('content', theme.swatch.bg)
}

export function bootTheme() {
  applyTheme(stored())
}

interface ThemeValue {
  theme: Theme
  scheme: Scheme
  themes: Theme[]
  setTheme: (id: string) => void
  pair: Theme | null
  toggle: () => void
}

const ThemeContext = createContext<ThemeValue | null>(null)

export function ThemeProvider({ children, defaultTheme }: { children: ReactNode; defaultTheme?: string }) {
  const [theme, setCurrent] = useState<Theme>(() => (defaultTheme ? BY_ID.get(defaultTheme) : undefined) ?? stored())

  useEffect(() => {
    applyTheme(theme)
    writeStorage(STORAGE_KEYS.theme, theme.id)
  }, [theme])

  const pair = theme.pair && BRAND.themes.includes(theme.pair) ? BY_ID.get(theme.pair)! : null
  const setTheme = useCallback((id: string) => {
    if (BRAND.themes.includes(id)) setCurrent(BY_ID.get(id)!)
  }, [])
  const toggle = useCallback(() => { if (pair) setCurrent(pair) }, [pair])

  const value = useMemo(() => ({ theme, scheme: theme.scheme, themes: AVAILABLE, setTheme, pair, toggle }), [theme, setTheme, pair, toggle])
  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>
}

export function useTheme(): ThemeValue {
  const ctx = useContext(ThemeContext)
  if (!ctx) throw new Error('useTheme must be used inside ThemeProvider')
  return ctx
}
