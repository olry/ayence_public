import { describe, expect, it } from 'vitest'

import { blocksFor, minutesFor } from './blocks'

describe('blocksFor', () => {
  it('offers nothing without multiple-choice questions', () => {
    expect(blocksFor(0)).toEqual([])
  })

  it('offers one block of every question when the bank is smaller than the smallest block', () => {
    expect(blocksFor(4)).toEqual([{ n: 4, minutes: 5, kind: 'all' }])
  })

  it('keeps the blocks the bank can fill and adds one for the whole bank', () => {
    expect(blocksFor(25).map((b) => [b.n, b.kind])).toEqual([[10, 0], [20, 1], [25, 'all']])
  })

  it('adds no extra block when the bank matches a block exactly or exceeds the largest', () => {
    expect(blocksFor(20).map((b) => b.n)).toEqual([10, 20])
    expect(blocksFor(300).map((b) => b.n)).toEqual([10, 20, 40, 75])
  })
})

describe('minutesFor', () => {
  it('keeps the pace of the fixed blocks', () => {
    expect(minutesFor(10)).toBe(12)
    expect(minutesFor(75)).toBe(90)
    expect(minutesFor(1)).toBe(1)
  })
})
