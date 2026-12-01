import { defineTheme } from '../define'

export const paper = defineTheme({
  id: 'paper',
  name: 'Paper',
  scheme: 'light',
  pair: 'espresso',
  palette: {
    bg: '#f7efe6', sidebar: '#ede0d3', surface: '#fffcf7',
    text: '#4a3324', body: '#6f4e37', muted: '#74533b', border: 'rgb(111 78 55 / 20%)',
    accent: '#9a5f27', accentOn: '#fffcf7', good: '#4f6b2f', bad: '#9b3b1f',
  },
  fonts: {
    body: "'Schibsted Grotesk', -apple-system, 'Segoe UI', system-ui, sans-serif",
    heading: "'Source Serif 4', Georgia, 'Times New Roman', serif",
    href: 'https://fonts.googleapis.com/css2?family=Schibsted+Grotesk:wght@400;500;600;700&family=Source+Serif+4:opsz,wght@8..60,500;8..60,600&display=swap',
  },
  tokens: {
    'accent-ink': '#805329', 'bg-hover': '#e3d3c2', 'bg-pressed': '#d9c6b1', 'text-faint': '#74553f',
    'rule-strong': 'rgb(0 0 0 / 20%)', 'input-bg': '#f7efe6', 'hairline-2': 'rgb(111 78 55 / 32%)',
    'surface-2': '#f1e7da', 'surface-3': '#e6d8c6',
    'accent-tint': 'rgb(184 116 47 / 14%)', 'accent-tint-strong': 'rgb(184 116 47 / 26%)',
    'accent-dim': 'rgb(184 116 47 / 14%)', 'accent-dim-2': 'rgb(184 116 47 / 6%)',
    'fill': 'rgb(184 116 47 / 55%)', 'bar-fill': 'rgb(184 116 47 / 35%)', 'nav-active': 'rgb(184 116 47 / 8%)',
    'chip-overdue-bg': 'rgb(184 116 47 / 18%)', 'scrim': 'rgb(74 51 36 / 30%)',
    'ag-0': 'rgb(111 78 55 / 10%)', 'ag-1': '#f1d9bb', 'ag-2': '#e3b784', 'ag-3': '#cf9352', 'ag-4': '#b8742f', 'ag-5': '#8a5420',
    'ag-edge': 'rgb(166 123 91 / 12%)',
  },
})
