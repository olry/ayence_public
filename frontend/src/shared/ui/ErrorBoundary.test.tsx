import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { ErrorBoundary } from './ErrorBoundary'

function Broken({ when }: { when: boolean }) {
  if (when) throw new Error('boom')
  return <p>fine</p>
}

describe('ErrorBoundary', () => {
  beforeEach(() => { vi.spyOn(console, 'error').mockImplementation(() => {}) })
  afterEach(() => { vi.restoreAllMocks() })

  it('shows a message and a way out instead of a blank page, and retries', () => {
    let broken = true
    const { rerender } = render(<ErrorBoundary lang="en"><Broken when={broken} /></ErrorBoundary>)
    expect(screen.getByRole('alert')).toHaveTextContent('This screen hit a problem.')
    expect(screen.getByRole('link', { name: 'Back to Today' })).toHaveAttribute('href', '/')
    broken = false
    rerender(<ErrorBoundary lang="en"><Broken when={broken} /></ErrorBoundary>)
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(screen.getByText('fine')).toBeInTheDocument()
  })

  it('clears on a route change and speaks French', () => {
    const { rerender } = render(<ErrorBoundary lang="fr" resetKey="/a"><Broken when /></ErrorBoundary>)
    expect(screen.getByRole('alert')).toHaveTextContent('Cet écran a rencontré un problème.')
    rerender(<ErrorBoundary lang="fr" resetKey="/b"><Broken when={false} /></ErrorBoundary>)
    expect(screen.getByText('fine')).toBeInTheDocument()
  })
})
