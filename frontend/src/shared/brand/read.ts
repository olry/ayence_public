export interface Brand {
  name: string
  logo: string | null
  themes: string[]
  defaultTheme: string
}

type Env = Partial<Record<'VITE_BRAND_NAME' | 'VITE_BRAND_LOGO' | 'VITE_BRAND_THEMES' | 'VITE_BRAND_THEME', string>>

export function readBrand(env: Env, known: string[]): Brand {
  const listed = (env.VITE_BRAND_THEMES ?? '').split(',').map((s) => s.trim()).filter((id) => known.includes(id))
  const themes = listed.length > 0 ? listed : known
  const wanted = env.VITE_BRAND_THEME?.trim() ?? ''
  const logo = env.VITE_BRAND_LOGO?.trim() ?? ''
  return {
    name: env.VITE_BRAND_NAME?.trim() || 'Ayence',
    logo: logo.startsWith('/') && !logo.startsWith('//') ? logo : null,
    themes,
    defaultTheme: themes.includes(wanted) ? wanted : themes[0]!,
  }
}
