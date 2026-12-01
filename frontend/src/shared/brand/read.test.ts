import { describe, expect, it } from 'vitest'

import { readBrand } from './read'

const KNOWN = ['espresso', 'paper', 'midnight']

describe('readBrand', () => {
  it('is Ayence with every theme when nothing is set', () => {
    expect(readBrand({}, KNOWN)).toEqual({ name: 'Ayence', logo: null, themes: KNOWN, defaultTheme: 'espresso' })
  })

  it('takes the name, logo, theme list and default from the environment', () => {
    const b = readBrand({ VITE_BRAND_NAME: ' Studio ', VITE_BRAND_LOGO: '/brand/logo.svg', VITE_BRAND_THEMES: 'midnight, paper', VITE_BRAND_THEME: 'paper' }, KNOWN)
    expect(b).toEqual({ name: 'Studio', logo: '/brand/logo.svg', themes: ['midnight', 'paper'], defaultTheme: 'paper' })
  })

  it('drops unknown themes, falls back to the first listed, and refuses a logo from another site', () => {
    const b = readBrand({ VITE_BRAND_THEMES: 'nope,midnight', VITE_BRAND_THEME: 'espresso', VITE_BRAND_LOGO: '//evil.example/x.svg' }, KNOWN)
    expect(b.themes).toEqual(['midnight'])
    expect(b.defaultTheme).toBe('midnight')
    expect(b.logo).toBeNull()
  })
})
