import { fireEvent, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { buildActivityYear } from '@/shared/lib/activity'
import { renderWithProviders } from '@/test/render'

import { ActivityGraph } from './ActivityGraph'

const today = new Date(2026, 8, 7)

describe('ActivityGraph', () => {
  it('says what was done on a hovered day, and that nothing was on an empty one', () => {
    const year = buildActivityYear([{ day: '2026-09-06', reviews: 11, correct: 9, marked: 10, seconds: 0 }], today)
    renderWithProviders(<ActivityGraph year={year} label="a year" />)
    fireEvent.mouseOver(document.querySelector('i[data-day="2026-09-06"]')!)
    expect(screen.getByRole('tooltip')).toHaveTextContent('11 reviews on Sunday 6 Sept')
    expect(screen.getByRole('tooltip')).toHaveTextContent('9 of 10 correct')
    fireEvent.mouseOver(document.querySelector('i[data-day="2026-09-05"]')!)
    expect(screen.getByRole('tooltip')).toHaveTextContent('Saturday 5 Sept')
    expect(screen.getByRole('tooltip')).toHaveTextContent('No reviews')
    fireEvent.mouseOver(document.querySelector('i[data-day="2026-09-08"]')!)
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument()
  })
})
