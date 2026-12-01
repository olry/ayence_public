import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { renderWithProviders } from '@/test/render'

import { Button } from './Button'

describe('Button', () => {
  it('renders a router link when given a destination', () => {
    renderWithProviders(<Button to="/study" variant="primary">Go</Button>)
    const link = screen.getByRole('link', { name: 'Go' })
    expect(link).toHaveAttribute('href', '/study')
    expect(link).toHaveClass('btn', 'primary')
  })
  it('disables itself while busy', () => {
    renderWithProviders(<Button busy>Saving</Button>)
    expect(screen.getByRole('button')).toBeDisabled()
    expect(screen.getByRole('button')).toHaveAttribute('aria-busy', 'true')
  })
})
