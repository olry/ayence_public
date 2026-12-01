export const TERMS_VERSION = '2026-09-06'

export const MIN_PASSWORD = 10

export const STORAGE_KEYS = {
  theme: 'studyhelper.theme',
  lang: 'studyhelper.lang',
} as const

export function feature(name: 'assistant'): boolean {
  return import.meta.env[`VITE_FEATURE_${name.toUpperCase()}`] === '1'
}

export const OPTION_KEYS = ['A', 'B', 'C', 'D', 'E', 'F'] as const
