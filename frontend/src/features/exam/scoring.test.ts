import { describe, expect, it } from 'vitest'

import type { StudyItem } from '@/shared/types'

import { isRight } from './scoring'

const item = {
  payload: { options: [{ correct: false }, { correct: true }, { correct: true }] },
} as unknown as StudyItem

describe('isRight', () => {
  it('needs every correct option and nothing else', () => {
    expect(isRight(item, new Set([1, 2]))).toBe(true)
    expect(isRight(item, new Set([1]))).toBe(false)
    expect(isRight(item, new Set([0, 1, 2]))).toBe(false)
  })
})
