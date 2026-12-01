import { act, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'

import { STORAGE_KEYS } from '@/shared/config'
import { LangProvider } from '@/shared/i18n'
import { readStorage, writeStorage } from '@/shared/lib/storage'
import { ThemeToggle } from '@/shared/ui'

import { COLOR_TOKENS, defineTheme } from './define'
import { THEMES } from './themes'
import { ThemeProvider, useTheme } from './ThemeProvider'

afterEach(() => {
  writeStorage(STORAGE_KEYS.theme, '')
  document.documentElement.removeAttribute('style')
})

describe('themes', () => {
  it('every theme sets every colour, font and radius the stylesheets read', () => {
    for (const theme of THEMES) {
      for (const token of COLOR_TOKENS) expect(theme.vars[token], `${theme.id} --${token}`).toBeTruthy()
      for (const k of ['font-body', 'font-heading', 'heading-weight', 'heading-tracking', 'radius-mark', 'radius-control', 'radius-input', 'radius-card', 'radius-panel'])
        expect(theme.vars[k], `${theme.id} --${k}`).toBeTruthy()
    }
  })

  it('ids are unique and every pair points at a theme that points back', () => {
    const ids = THEMES.map((t) => t.id)
    expect(new Set(ids).size).toBe(ids.length)
    for (const t of THEMES.filter((x) => x.pair)) expect(THEMES.find((x) => x.id === t.pair)?.pair).toBe(t.id)
  })

  it('every text colour stays readable on every surface (4.5:1, the bar for small text)', () => {
    const hex = (v: string) => (/^#[0-9a-f]{6}$/i.test(v) ? [1, 3, 5].map((i) => parseInt(v.slice(i, i + 2), 16)) : null)
    const lum = (c: number[]) => {
      const [r, g, b] = c.map((v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4 })
      return 0.2126 * r! + 0.7152 * g! + 0.0722 * b!
    }
    const ratio = (a: number[], b: number[]) => { const [x, y] = [lum(a), lum(b)].sort((p, q) => q - p); return (x! + 0.05) / (y! + 0.05) }
    for (const theme of THEMES) {
      const surfaces = ['bg', 'bg-raised', 'surface', 'surface-2', 'surface-3'].map((k) => hex(theme.vars[k]!)).filter((c): c is number[] => !!c)
      for (const token of ['text-heading', 'text-muted', 'text-faint', 'accent-ink']) {
        const fg = hex(theme.vars[token]!)
        if (!fg) continue
        for (const bg of surfaces) expect(ratio(fg, bg), `${theme.id} --${token} on rgb(${bg})`).toBeGreaterThanOrEqual(4.5)
      }
      const fill = hex(theme.vars['accent']!), on = hex(theme.vars['accent-on']!)
      if (fill && on) expect(ratio(on, fill), `${theme.id} button text on the accent`).toBeGreaterThanOrEqual(4.5)
    }
  })

  it('a new theme needs only a palette and fonts; anything it names in tokens wins', () => {
    const t = defineTheme({
      id: 'x', name: 'X', scheme: 'light',
      palette: { bg: '#fff', sidebar: '#f4f4f4', surface: '#fff', text: '#111', body: '#333', muted: '#666', border: '#ddd', accent: '#06c', accentOn: '#fff', good: '#080', bad: '#c00' },
      fonts: { body: 'Arial', heading: 'Georgia' },
      tokens: { 'nav-active': '#eef' },
    })
    expect(t.vars['bg']).toBe('#fff')
    expect(t.vars['accent-tint']).toBe('color-mix(in srgb, #06c 16%, transparent)')
    expect(t.vars['nav-active']).toBe('#eef')
    expect(t.vars['radius-card']).toBe('8px')
  })
})

function Probe() {
  const { theme, setTheme } = useTheme()
  return <button type="button" onClick={() => setTheme('midnight')}>{theme.id}</button>
}

describe('ThemeProvider', () => {
  it('reads the old "light" choice as Paper and writes its colours onto <html>', () => {
    writeStorage(STORAGE_KEYS.theme, 'light')
    render(<LangProvider><ThemeProvider><Probe /><ThemeToggle /></ThemeProvider></LangProvider>)
    expect(screen.getByRole('button', { name: 'paper' })).toBeInTheDocument()
    expect(document.documentElement.dataset.scheme).toBe('light')
    expect(document.documentElement.style.getPropertyValue('--bg')).toBe('#f7efe6')
    expect(screen.getByRole('button', { name: 'Switch to dark theme' })).toBeInTheDocument()
  })

  it('switches theme, remembers it, and hides the toggle for a theme without a pair', () => {
    render(<LangProvider><ThemeProvider><Probe /><ThemeToggle /></ThemeProvider></LangProvider>)
    act(() => screen.getByRole('button', { name: 'espresso' }).click())
    expect(screen.getByRole('button', { name: 'midnight' })).toBeInTheDocument()
    expect(readStorage(STORAGE_KEYS.theme)).toBe('midnight')
    expect(document.documentElement.style.getPropertyValue('--font-heading')).toContain('Inter')
    expect(document.getElementById('theme-fonts')?.getAttribute('href')).toContain('family=Inter')
    expect(screen.queryByRole('button', { name: /Switch to/ })).not.toBeInTheDocument()
  })

  it('falls back to the default for a theme this deployment does not have', () => {
    writeStorage(STORAGE_KEYS.theme, 'gone')
    render(<ThemeProvider><Probe /></ThemeProvider>)
    expect(screen.getByRole('button', { name: 'espresso' })).toBeInTheDocument()
  })
})
