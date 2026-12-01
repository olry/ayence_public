import { fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { fakeApi, SESSION, USER } from '@/test/fakeApi'

import { App } from './App'
import { Providers } from './providers'

const CONFIG = { google: false, captcha: { provider: 'none', siteKey: '' } }
const SLOW = { timeout: 15000 }
const NOW = new Date(2026, 8, 7, 12)

beforeEach(() => { vi.useFakeTimers({ toFake: ['Date'], now: NOW }) })
afterEach(() => { vi.useRealTimers(); vi.unstubAllEnvs(); window.history.replaceState(null, '', '/') })

describe('App', () => {
  it('sends an anonymous visitor to sign in', async () => {
    fakeApi({ '/api/identity/v1/refresh': () => ({ status: 401, body: { message: 'no session' } }), '/api/identity/v1/config': CONFIG })
    render(<Providers><App /></Providers>)
    expect(await screen.findByRole('heading', { level: 2, name: 'Sign in' }, SLOW)).toBeInTheDocument()
    expect(screen.getByLabelText('Email')).toHaveAttribute('type', 'email')
    expect(screen.getByLabelText('Password')).toHaveAttribute('type', 'password')
  })

  it('keeps the session when a refresh is rate limited, and tries again', async () => {
    let refreshes = 0
    const api = fakeApi({
      '/api/identity/v1/refresh': () => (++refreshes === 1 ? { status: 429, body: { message: 'slow down' } } : { body: SESSION }),
      '/api/identity/v1/config': CONFIG,
      '/api/library/v1/topics': [], '/api/library/v1/courses': [{ id: 'c1', name: 'Anatomy', subject: 'nursing', itemCount: 0 }],
      '/api/learning/v1/summary': { dueCount: 0, newCount: 0, reviewedToday: 0, streakDays: 0, totalItems: 0, solidItems: 0 },
      '/api/learning/v1/history': [],
    })
    render(<Providers><App /></Providers>)
    expect(await screen.findByText('Cannot reach Ayence right now. Trying again.', {}, SLOW)).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Sign in' })).not.toBeInTheDocument()
    expect(await screen.findByRole('heading', { level: 1, name: 'Start with your first cards.' }, SLOW)).toBeInTheDocument()
    expect(api.calls.filter((c) => c === 'POST /api/identity/v1/refresh')).toHaveLength(2)
  })

  it('takes a new account from an invite link through onboarding and into the course', async () => {
    window.history.replaceState(null, '', '/join/abc123')
    const fresh = { ...USER, onboarded: false }
    const api = fakeApi({
      '/api/identity/v1/refresh': { ...SESSION, user: fresh },
      '/api/identity/v1/me': { ...USER, onboarded: true },
      '/api/learning/v1/streak': {},
      '/api/library/v1/join/abc123': { id: 'c1', name: 'Shared course' },
      '/api/library/v1/topics': [], '/api/library/v1/courses': [{ id: 'c1', name: 'Shared course', subject: 'nursing', itemCount: 3, role: 'Member', topicCount: 1 }],
      '/api/learning/v1/overview': [], '/api/learning/v1/summary': { dueCount: 0, newCount: 0, reviewedToday: 0, streakDays: 0, totalItems: 0, solidItems: 0 },
      '/api/learning/v1/history': [], '/api/learning/v1/mastery': [],
    })
    render(<Providers><App /></Providers>)
    expect(await screen.findByText('Step 1 of 2', {}, SLOW)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Skip for now' }))
    await vi.waitFor(() => expect(window.location.pathname).toBe('/study'), SLOW)
    expect(api.calls.filter((c) => c === 'POST /api/library/v1/join/abc123')).toHaveLength(1)
  })

  it('asks an account on an older Terms version to accept the new one before the app', async () => {
    const api = fakeApi({
      '/api/identity/v1/refresh': { ...SESSION, user: { ...USER, acceptedTermsVersion: '2026-01-01' } },
      '/api/identity/v1/me/terms': { ...USER },
      '/api/library/v1/topics': [], '/api/library/v1/courses': [],
      '/api/learning/v1/summary': { dueCount: 0, newCount: 0, reviewedToday: 0, streakDays: 0, totalItems: 0, solidItems: 0, totalReviews: 0, longestStreakDays: 0 },
      '/api/learning/v1/history': [],
    })
    render(<Providers><App /></Providers>)
    expect(await screen.findByRole('heading', { level: 1, name: 'The Terms and Privacy Policy have changed.' }, SLOW)).toBeInTheDocument()
    expect(screen.queryByText('Start with your first cards.')).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'I agree and continue' }))
    expect(await screen.findByRole('heading', { level: 1, name: 'Start with your first cards.' }, SLOW)).toBeInTheDocument()
    expect(api.calls).toContain('POST /api/identity/v1/me/terms')
  })

  it('gives a new account the first-cards screen and nothing empty', async () => {
    const api = fakeApi({
      '/api/identity/v1/refresh': SESSION,
      '/api/library/v1/topics': [],
      '/api/library/v1/courses': [{ id: 'c1', name: 'Anatomy', subject: 'nursing', itemCount: 0 }],
      '/api/learning/v1/summary': { dueCount: 0, newCount: 0, reviewedToday: 0, streakDays: 0, totalItems: 0, solidItems: 0 },
      '/api/learning/v1/history': [],
    })
    render(<Providers><App /></Providers>)
    expect(await screen.findByRole('heading', { level: 1, name: 'Start with your first cards.' }, SLOW)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Write your cards' })).toHaveAttribute('href', '/cards')
    expect(screen.getByRole('button', { name: 'Import an Anki deck' })).toBeInTheDocument()
    expect(screen.getByText('Account created')).toBeInTheDocument()
    expect(within(document.querySelector('main')!).queryByText(/\b0\b/)).not.toBeInTheDocument()
    expect(screen.queryByText('Up next')).not.toBeInTheDocument()
    expect(api.calls.some((c) => c.includes('/queue') || c.includes('/mastery') || c.includes('/files'))).toBe(false)
    expect(screen.queryByRole('link', { name: 'Materials' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Exam' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Cards' })).toHaveAttribute('href', '/cards')
  })

  it('gives a new account the first-upload screen when the assistant is on', async () => {
    vi.stubEnv('VITE_FEATURE_ASSISTANT', '1')
    const api = fakeApi({
      '/api/identity/v1/refresh': SESSION,
      '/api/library/v1/topics': [],
      '/api/library/v1/courses': [{ id: 'c1', name: 'Anatomy', subject: 'nursing', itemCount: 0 }],
      '/api/material/v1/courses/c1/files': [],
      '/api/learning/v1/summary': { dueCount: 0, newCount: 0, reviewedToday: 0, streakDays: 0, totalItems: 0, solidItems: 0 },
      '/api/learning/v1/history': [],
    })
    render(<Providers><App /></Providers>)
    expect(await screen.findByRole('heading', { level: 1, name: 'Start with one lecture.' }, SLOW)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Add your material' })).toBeInTheDocument()
    expect(screen.getByText('Example')).toBeInTheDocument()
    expect(screen.getByText(/blood gas/)).toBeInTheDocument()
    expect(within(document.querySelector('main')!).queryByText(/\b0\b/)).not.toBeInTheDocument()
    expect(api.calls.some((c) => c.includes('/queue') || c.includes('/mastery'))).toBe(false)
    expect(screen.getByText('Field: Nursing')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Materials' })).toBeInTheDocument()
  })

  it('shows real content after the first reviews, without the modules that need a history', async () => {
    const api = fakeApi({
      '/api/identity/v1/refresh': SESSION,
      '/api/library/v1/topics': [{ id: 't1', courseId: 'c1', slug: 'abg', name: 'ABG', blurb: '', order: 0, itemCount: 3 }],
      '/api/learning/v1/summary': { dueCount: 2, newCount: 1, reviewedToday: 4, streakDays: 1, totalItems: 3, solidItems: 0 },
      '/api/learning/v1/queue': [{ itemId: 'i1', courseId: 'c1', topicId: 't1', type: 'mcq', stem: 'Interpret this gas', isNew: false, due: '2020-01-01T00:00:00Z', recall: 0.42 }],
      '/api/learning/v1/history': [{ day: '2026-09-07', reviews: 4, correct: 4, marked: 4, seconds: 0 }],
      '/api/learning/v1/forecast': [{ day: '2026-09-07', due: 2 }],
    })
    render(<Providers><App /></Providers>)
    expect(await screen.findByRole('heading', { level: 1, name: '3 items to review' }, SLOW)).toBeInTheDocument()
    expect(await screen.findByText('ABG', { selector: '.q-row .t' }, SLOW)).toBeInTheDocument()
    expect(screen.getByText('1 overdue', { selector: '.q-row .q-sub .overdue' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Review topic' })).toHaveAttribute('href', '/study/session?topic=t1')
    expect(screen.queryByText('Interpret this gas')).not.toBeInTheDocument()
    expect(screen.getByText('Next 7 days')).toBeInTheDocument()
    expect(screen.queryByText('Recall quality')).not.toBeInTheDocument()
    expect(screen.queryByText('Course progress')).not.toBeInTheDocument()
    expect(api.calls.some((c) => c.includes('/overview'))).toBe(false)
  })

  it('unlocks the full dashboard after six reviews over seven days', async () => {
    fakeApi({
      '/api/identity/v1/refresh': SESSION,
      '/api/library/v1/topics': [{ id: 't1', courseId: 'c1', slug: 'abg', name: 'ABG', blurb: '', order: 0, itemCount: 3 }],
      '/api/library/v1/courses': [{ id: 'c1', name: 'Respiratory', subject: 'nursing', itemCount: 3 }],
      '/api/learning/v1/summary': { dueCount: 2, newCount: 1, reviewedToday: 4, streakDays: 3, totalItems: 3, solidItems: 1 },
      '/api/learning/v1/queue': [{ itemId: 'i1', courseId: 'c1', topicId: 't1', type: 'mcq', stem: 'Interpret this gas', isNew: false, due: '2020-01-01T00:00:00Z', recall: 0.42 }],
      '/api/learning/v1/overview': [{ courseId: 'c1', itemCount: 3, seenCount: 2, dueCount: 2, mastery: 0.4 }],
      '/api/learning/v1/history': ['2026-08-30', '2026-08-31', '2026-09-01', '2026-09-02', '2026-09-03', '2026-09-04', '2026-09-05', '2026-09-06'].map((day) => ({ day, reviews: 3, correct: 3, marked: 3, seconds: 90 })).concat([{ day: '2026-09-07', reviews: 4, correct: 3, marked: 4, seconds: 150 }]),
      '/api/learning/v1/forecast': [{ day: '2026-09-07', due: 2 }, { day: '2026-09-08', due: 12 }, { day: '2026-09-09', due: 0 }, { day: '2026-09-10', due: 4 }, { day: '2026-09-11', due: 0 }, { day: '2026-09-12', due: 0 }, { day: '2026-09-13', due: 0 }],
    })
    render(<Providers><App /></Providers>)
    expect(await screen.findByRole('heading', { level: 1, name: '3 items to review' }, SLOW)).toBeInTheDocument()
    expect(await screen.findByText('ABG', { selector: '.q-row .t' }, SLOW)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Show items' }))
    expect(screen.getByRole('button', { name: /Overdue · 1/ })).toHaveAttribute('aria-expanded', 'true')
    expect(screen.getByText('SBA', { selector: '.q-row .kind' })).toBeInTheDocument()
    expect(screen.queryByText('Interpret this gas')).not.toBeInTheDocument()
    expect(screen.getByText('studied today', { exact: false, selector: '.hero-facts span' })).toBeInTheDocument()
    expect(screen.getByText('3 min', { selector: '.hero-facts b' })).toBeInTheDocument()
    expect(document.querySelector('.ag-grid')).toBeNull()
    expect(screen.getByRole('img', { name: /over the next seven days/ })).toBeInTheDocument()
    expect(screen.getByText('Recall quality')).toBeInTheDocument()
    expect(screen.getByText('95%')).toBeInTheDocument()
    expect(await screen.findByText('Course progress', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('Respiratory')).toBeInTheDocument()
    expect(screen.getByText('40%')).toBeInTheDocument()
    expect(screen.getByText('overdue', { selector: '.hero-backlog .overdue' })).toBeInTheDocument()
    expect(screen.getByText(/The session starts with them/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Start session' })).toHaveAttribute('href', '/study/session?overdue=1')
    expect(screen.getByText('Last session')).toBeInTheDocument()
    expect(screen.getByText('4', { selector: '.exam-n' })).toBeInTheDocument()
    expect(screen.getByText('75% correct')).toBeInTheDocument()
    expect(screen.queryByText('Sample data')).not.toBeInTheDocument()
  })
})
