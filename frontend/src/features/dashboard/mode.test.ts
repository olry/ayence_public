import { describe, expect, it } from 'vitest'

import { dashboardMode } from './mode'

describe('dashboardMode', () => {
  it('is the first screen while there are no items, whatever else happened', () => {
    expect(dashboardMode(0, 0, 0)).toBe('first')
    expect(dashboardMode(0, 9, 9)).toBe('first')
  })
  it('is early with items but few reviews or few days', () => {
    expect(dashboardMode(12, 0, 0)).toBe('early')
    expect(dashboardMode(12, 5, 5)).toBe('early')
    expect(dashboardMode(12, 40, 6)).toBe('early')
    expect(dashboardMode(12, 5, 30)).toBe('early')
  })
  it('unlocks the full dashboard at six reviews over seven days', () => {
    expect(dashboardMode(12, 6, 7)).toBe('full')
  })
})
