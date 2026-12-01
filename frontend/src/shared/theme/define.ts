export type Scheme = 'dark' | 'light'

export const COLOR_TOKENS = [
  'bg', 'bg-raised', 'bg-hover', 'bg-pressed',
  'text-heading', 'text', 'text-muted', 'text-faint',
  'rule', 'rule-strong', 'input-bg', 'hairline', 'hairline-2',
  'surface', 'surface-2', 'surface-3',
  'accent', 'accent-ink', 'accent-deep', 'accent-on', 'accent-bright', 'accent-tint', 'accent-tint-strong', 'accent-dim', 'accent-dim-2',
  'fill', 'bar-fill', 'nav-active', 'chip-overdue-bg',
  'good', 'bad', 'success', 'danger', 'scrim',
  'ag-0', 'ag-1', 'ag-2', 'ag-3', 'ag-4', 'ag-5', 'ag-edge',
  'kind-card', 'kind-sba', 'kind-cloz', 'kind-case', 'kind-recl',
  'state-overdue', 'state-due', 'state-new', 'state-learning', 'state-almost', 'state-known',
  'display-fill',
] as const

export type ColorToken = (typeof COLOR_TOKENS)[number]

export interface Palette {
  bg: string
  sidebar: string
  surface: string
  text: string
  body: string
  muted: string
  border: string
  accent: string
  accentOn: string
  good: string
  bad: string
}

export interface Fonts {
  body: string
  heading: string
  href?: string
  headingWeight?: number
  headingTracking?: string
}

export interface Radii {
  mark: string
  control: string
  input: string
  card: string
  panel: string
}

export interface ThemeInput {
  id: string
  name: string
  scheme: Scheme
  pair?: string
  palette: Palette
  fonts: Fonts
  radii?: Partial<Radii>
  tokens?: Partial<Record<ColorToken, string>>
}

export interface Theme {
  id: string
  name: string
  scheme: Scheme
  pair?: string
  fontsHref?: string
  swatch: { bg: string; surface: string; accent: string; text: string; muted: string }
  vars: Record<string, string>
}

export const mix = (color: string, pct: number, base = 'transparent') => `color-mix(in srgb, ${color} ${pct}%, ${base})`

const HUES: Record<Scheme, Partial<Record<ColorToken, string>>> = {
  dark: {
    'kind-card': '#d89b5a', 'kind-sba': '#6fbe8c', 'kind-cloz': '#a99bd8', 'kind-case': '#d58c7d', 'kind-recl': '#bba45c',
    'state-overdue': '#c4553d', 'state-due': '#d98e3f', 'state-new': '#a99bd8', 'state-learning': '#d9a441', 'state-almost': '#afa451', 'state-known': '#7ca36b',
  },
  light: {
    'kind-card': '#a8642a', 'kind-sba': '#2f7d4a', 'kind-cloz': '#5f4fa8', 'kind-case': '#a8463a', 'kind-recl': '#7a6a1f',
    'state-overdue': '#a8412c', 'state-due': '#b8742f', 'state-new': '#5f4fa8', 'state-learning': '#9e7420', 'state-almost': '#7d7530', 'state-known': '#4f7a41',
  },
}

export function derive(p: Palette, scheme: Scheme): Record<ColorToken, string> {
  const dark = scheme === 'dark'
  return {
    'bg': p.bg,
    'bg-raised': p.sidebar,
    'bg-hover': mix(p.text, 6, p.sidebar),
    'bg-pressed': mix(p.text, 10, p.sidebar),
    'text-heading': p.text,
    'text': p.body,
    'text-muted': p.muted,
    'text-faint': p.muted,
    'rule': p.border,
    'rule-strong': mix(p.text, 20),
    'input-bg': dark ? mix(p.text, 6, p.sidebar) : p.bg,
    'hairline': p.border,
    'hairline-2': mix(p.text, 16),
    'surface': p.surface,
    'surface-2': mix(p.text, 4, p.surface),
    'surface-3': mix(p.text, 8, p.surface),
    'accent': p.accent,
    'accent-ink': p.accent,
    'accent-deep': p.accent,
    'accent-on': p.accentOn,
    'accent-bright': p.accent,
    'accent-tint': mix(p.accent, 16),
    'accent-tint-strong': mix(p.accent, 28),
    'accent-dim': mix(p.accent, 16),
    'accent-dim-2': mix(p.accent, 6),
    'fill': mix(p.accent, 55),
    'bar-fill': mix(p.accent, 35),
    'nav-active': mix(p.accent, 8),
    'chip-overdue-bg': mix(p.accent, 16),
    'good': p.good,
    'bad': p.bad,
    'success': p.good,
    'danger': p.bad,
    'scrim': dark ? 'rgb(0 0 0 / 45%)' : mix(p.text, 30),
    'ag-0': mix(p.text, 7),
    'ag-1': mix(p.accent, 20, p.bg),
    'ag-2': mix(p.accent, 40, p.bg),
    'ag-3': mix(p.accent, 60, p.bg),
    'ag-4': mix(p.accent, 80, p.bg),
    'ag-5': p.accent,
    'ag-edge': mix(p.text, 6),
    'display-fill': `linear-gradient(${p.text}, ${p.text})`,
    ...HUES[scheme],
  } as Record<ColorToken, string>
}

const RADII: Radii = { mark: '2px', control: '3px', input: '0', card: '8px', panel: '0' }

export function defineTheme(t: ThemeInput): Theme {
  const colors = { ...derive(t.palette, t.scheme), ...t.tokens }
  const radii = { ...RADII, ...t.radii }
  return {
    id: t.id,
    name: t.name,
    scheme: t.scheme,
    pair: t.pair,
    fontsHref: t.fonts.href,
    swatch: { bg: t.palette.bg, surface: t.palette.surface, accent: t.palette.accent, text: t.palette.text, muted: t.palette.muted },
    vars: {
      ...colors,
      'font-body': t.fonts.body,
      'font-heading': t.fonts.heading,
      'heading-weight': String(t.fonts.headingWeight ?? 600),
      'heading-tracking': t.fonts.headingTracking ?? '-0.01em',
      'radius-mark': radii.mark,
      'radius-control': radii.control,
      'radius-input': radii.input,
      'radius-card': radii.card,
      'radius-panel': radii.panel,
    },
  }
}
