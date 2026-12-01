import { defineTheme, mix } from '../define'

const bg = '#08090a'
const text = '#f7f8f8'

export const midnight = defineTheme({
  id: 'midnight',
  name: 'Midnight',
  scheme: 'dark',
  palette: {
    bg, sidebar: '#0f1011', surface: '#111213',
    text, body: '#d0d6e0', muted: '#8a8f98', border: 'rgb(255 255 255 / 8%)',
    accent: '#5e6ad2', accentOn: '#ffffff', good: '#4cb782', bad: '#eb5757',
  },
  fonts: {
    body: "'Inter', -apple-system, 'Segoe UI', system-ui, sans-serif",
    heading: "'Inter', -apple-system, 'Segoe UI', system-ui, sans-serif",
    href: 'https://fonts.googleapis.com/css2?family=Inter:opsz,wght@14..32,400..700&display=swap',
    headingWeight: 590,
    headingTracking: '-0.022em',
  },
  radii: { mark: '2px', control: '6px', input: '6px', card: '10px', panel: '10px' },
  tokens: {
    'accent-ink': '#828fff',
    'accent-deep': '#7170ff',
    'accent-bright': '#828fff',
    'text-faint': '#81868e',
    'bg-hover': 'rgb(255 255 255 / 5%)',
    'bg-pressed': 'rgb(255 255 255 / 8%)',
    'input-bg': 'rgb(255 255 255 / 3%)',
    'rule-strong': 'rgb(255 255 255 / 12%)',
    'hairline-2': 'rgb(255 255 255 / 12%)',
    'surface-2': '#161718',
    'surface-3': '#1c1d1f',
    'nav-active': 'rgb(255 255 255 / 6%)',
    'ag-0': 'rgb(255 255 255 / 5%)',
    'ag-1': '#1f2250', 'ag-2': '#2f3584', 'ag-3': '#454db4', 'ag-4': '#5e6ad2', 'ag-5': '#828fff',
    'kind-card': '#f2994a', 'kind-sba': '#4cb782', 'kind-cloz': '#a78bfa', 'kind-case': '#eb5757', 'kind-recl': '#f2c94c',
    'state-overdue': '#eb5757', 'state-due': '#f2994a', 'state-new': '#8a8f98', 'state-learning': '#f2c94c', 'state-almost': '#828fff', 'state-known': '#4cb782',
    'display-fill': `linear-gradient(180deg, ${text} 30%, ${mix(text, 55, bg)})`,
  },
})
