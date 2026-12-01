import { describe, expect, it } from 'vitest'

import { intervalLabel, plural } from './format'

describe('plural', () => {
  it('picks the singular for one', () => expect(plural(1, 'item')).toBe('1 item'))
  it('picks the plural otherwise', () => expect(plural(0, 'item')).toBe('0 items'))
  it('accepts an irregular plural', () => expect(plural(2, 'mistake', 'mistakes')).toBe('2 mistakes'))
})

describe('intervalLabel', () => {
  it('uses days, months and years', () => {
    expect(intervalLabel(3)).toBe('3 d')
    expect(intervalLabel(45)).toBe('1.5 mo')
    expect(intervalLabel(120)).toBe('4 mo')
    expect(intervalLabel(400)).toBe('1.1 y')
  })
})
