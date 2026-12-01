import { defineTheme } from '../define'

export const espresso = defineTheme({
  id: 'espresso',
  name: 'Espresso',
  scheme: 'dark',
  pair: 'paper',
  palette: {
    bg: '#151413', sidebar: '#261a13', surface: '#1e1713',
    text: '#fed8b1', body: 'rgb(254 216 177 / 84%)', muted: '#bd9370', border: 'rgb(166 123 91 / 20%)',
    accent: '#ecb176', accentOn: '#1c0e05', good: '#9bc46b', bad: '#e06c4f',
  },
  fonts: {
    body: "'Schibsted Grotesk', -apple-system, 'Segoe UI', system-ui, sans-serif",
    heading: "'Source Serif 4', Georgia, 'Times New Roman', serif",
    href: 'https://fonts.googleapis.com/css2?family=Schibsted+Grotesk:wght@400;500;600;700&family=Source+Serif+4:opsz,wght@8..60,500;8..60,600&display=swap',
  },
  tokens: {
    'bg-hover': '#302218', 'bg-pressed': '#3a2a1e', 'text-faint': '#ad8664',
    'rule-strong': 'rgb(255 255 255 / 20%)', 'input-bg': '#302218', 'hairline-2': 'rgb(166 123 91 / 32%)',
    'surface-2': '#271b14', 'surface-3': '#2f2217',
    'accent-bright': '#f5c080', 'accent-tint': 'rgb(236 177 118 / 16%)', 'accent-tint-strong': 'rgb(236 177 118 / 28%)',
    'accent-dim': 'rgb(236 177 118 / 16%)', 'accent-dim-2': 'rgb(236 177 118 / 6%)',
    'fill': 'rgb(236 177 118 / 55%)', 'bar-fill': 'rgb(236 177 118 / 35%)', 'nav-active': 'rgb(236 177 118 / 8%)',
    'chip-overdue-bg': 'rgb(236 177 118 / 16%)', 'scrim': 'rgb(0 0 0 / 35%)',
    'ag-0': 'rgb(166 123 91 / 9%)', 'ag-1': '#3b2917', 'ag-2': '#664122', 'ag-3': '#955f30', 'ag-4': '#c4863f', 'ag-5': '#ecb176',
    'ag-edge': 'rgb(166 123 91 / 12%)',
  },
})
