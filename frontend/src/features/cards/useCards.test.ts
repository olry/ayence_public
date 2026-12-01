import { describe, expect, it } from 'vitest'

import type { Topic } from '@/shared/types'

import { findTopic, parseMany } from './useCards'

const topic = (slug: string, name: string) => ({ id: slug, slug, name }) as Topic

describe('findTopic', () => {
  const topics = [topic('abg', 'ABG interpretation'), topic('o2', 'Oxygen delivery'), topic('chest-tubes', 'Chest tubes')]

  it('finds a topic an assistant named with its own slug, by its name', () => {
    expect(findTopic(topics, 'ABG interpretation')?.slug).toBe('abg')
  })

  it('ignores case and extra spacing in the typed name', () => {
    expect(findTopic(topics, '  oxygen   DELIVERY ')?.slug).toBe('o2')
  })

  it('falls back to the slug a typed name would get', () => {
    expect(findTopic(topics, 'chest-tubes')?.slug).toBe('chest-tubes')
  })

  it('returns nothing for a new name', () => {
    expect(findTopic(topics, 'Ventilator settings')).toBeUndefined()
  })
})

describe('parseMany', () => {
  it('splits on a tab first, else on a semicolon, and skips blank lines', () => {
    expect(parseMany('PEEP\tpositive end-expiratory pressure\n\nFiO2; fraction of inspired oxygen').cards).toEqual([
      { front: 'PEEP', back: 'positive end-expiratory pressure' },
      { front: 'FiO2', back: 'fraction of inspired oxygen' },
    ])
  })

  it('hands back the lines it could not split, unchanged', () => {
    const { cards, rejected } = parseMany('Tidal volume; one breath\nno separator here\n; no front')
    expect(cards).toHaveLength(1)
    expect(rejected).toEqual(['no separator here', '; no front'])
  })
})
