import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { fakeApi, SESSION } from '@/test/fakeApi'

import { App } from './App'
import { Providers } from './providers'

const SLOW = { timeout: 15000 }
const NOW = new Date(2026, 8, 7, 12)

const COURSE = { id: 'c1', name: 'Respiratory Nursing', subject: 'nursing', curriculum: '', units: '', examStyle: '', language: 'en', visibility: 'Private', role: 'Owner', topicCount: 6, itemCount: 42, createdAt: '2026-09-01T00:00:00Z', code: 'NURS 241', examOn: '2026-10-18' }
const TOPIC = { id: 't1', courseId: 'c1', slug: 'abg', name: 'ABG', blurb: '', order: 0, itemCount: 3 }
const MASTERY = [{ topicId: 't1', mastery: 0.4, itemCount: 3, dueCount: 2, seenCount: 2, lastReviewedAt: '2026-09-06T10:00:00Z' }]
const SUMMARY = { dueCount: 9, newCount: 1, reviewedToday: 4, streakDays: 3, totalItems: 42, solidItems: 1, totalReviews: 30, longestStreakDays: 5 }
const HISTORY = ['2026-09-01', '2026-09-02', '2026-09-03', '2026-09-04', '2026-09-05', '2026-09-06'].map((day) => ({ day, reviews: 3, correct: 3, marked: 3, seconds: 90 })).concat([{ day: '2026-09-07', reviews: 4, correct: 3, marked: 4, seconds: 150 }])
const ITEM = { id: 'i1', courseId: 'c1', topicId: 't1', topic: 'abg', key: 'k1', type: 'card', tags: [], source: 'Written by hand', verify: false, originItemId: null, originCourseId: null, version: 1, payload: { front: 'What does a low pH with a high PaCO2 point to?', back: 'Respiratory acidosis' } }
const MCQ = (n: number) => ({ ...ITEM, id: `q${n}`, key: `q${n}`, type: 'mcq', payload: { stem: `Question ${n}`, options: [{ text: 'A', correct: true, rationale: 'r' }, { text: 'B', correct: false, rationale: 'r' }] } })
const CONNECTION = { id: 'k1', name: 'Claude Desktop', createdAt: '2026-09-07T09:00:00Z', expiresAt: '2027-03-06T09:00:00Z', lastUsedAt: null, client: null, active: true }

const COMMON = {
  '/api/identity/v1/refresh': SESSION,
  '/api/library/v1/courses': [COURSE],
  '/api/library/v1/topics': [TOPIC],
  '/api/library/v1/courses/c1/topics': [TOPIC],
  '/api/learning/v1/mastery': MASTERY,
  '/api/learning/v1/overview': [{ courseId: 'c1', itemCount: 3, seenCount: 2, dueCount: 9, mastery: 0.4 }],
  '/api/learning/v1/summary': SUMMARY,
  '/api/learning/v1/history': HISTORY,
  '/api/learning/v1/settings': { requestedRetention: 0.9, dailyTargetMinutes: 30, newPerDay: 25 },
  '/api/learning/v1/exams': [],
  '/api/identity/v1/me/connections': [CONNECTION],
  '/api/library/v1/courses/c1/items': [ITEM],
  '/api/library/v1/items/i1': (init: RequestInit | undefined) => (init?.method === 'DELETE' ? { status: 204 } : { body: ITEM }),
  '/api/material/v1/courses/c1/files': [{ id: 'f1', courseId: 'c1', uploadedBy: 'u1', fileName: 'week3.pdf', contentType: 'application/pdf', bytes: 1000, sha256: 'x', status: 'extracted', pageCount: 28, error: null, uploadedAt: '2026-09-05T00:00:00Z', extractedAt: '2026-09-05T00:01:00Z' }],
}

function open(path: string, routes: Record<string, unknown> = {}) {
  window.history.replaceState(null, '', path)
  const api = fakeApi({ ...COMMON, ...routes })
  render(<Providers><App /></Providers>)
  return api
}

beforeEach(() => { vi.useFakeTimers({ toFake: ['Date'], now: NOW }) })
afterEach(() => { vi.useRealTimers(); vi.unstubAllEnvs(); window.history.replaceState(null, '', '/') })

describe('Study', () => {
  it('shows each course against its exam, with a way in', async () => {
    open('/study')
    expect(await screen.findByRole('heading', { level: 1, name: 'Your courses, with the pressure made visible.' }, SLOW)).toBeInTheDocument()
    expect(await screen.findByText('NURS 241', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('18 Oct')).toBeInTheDocument()
    expect(screen.getByText('41d', { selector: '.course-exam b' })).toBeInTheDocument()
    expect(await screen.findByText('40%', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('Building')).toBeInTheDocument()
    expect(await screen.findByText('9 due now', {}, SLOW)).toBeInTheDocument()
    expect(screen.getAllByRole('link', { name: 'Study' }).find((a) => a.closest('.course-actions'))).toHaveAttribute('href', '/study/session?course=c1')
    expect(screen.getByText('to next exam')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Share' })).toBeInTheDocument()
  })
})

describe('Materials', () => {
  it('lists the files with their state and the live assistant connection', async () => {
    vi.stubEnv('VITE_FEATURE_ASSISTANT', '1')
    open('/materials')
    expect(await screen.findByText('week3.pdf', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText(/28 pages/, { selector: '.file-meta' })).toBeInTheDocument()
    expect(screen.getByText('Ready', { selector: '.status-chip' })).toHaveAttribute('title', 'Ready for question writing')
    expect(await screen.findByText('Claude Desktop is connected', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Manage connections' })).toHaveAttribute('href', '/settings?tab=connections')
    expect(screen.getByRole('button', { name: 'Copy the generation prompt' })).toBeInTheDocument()
  })
})

describe('Topics', () => {
  it('opens on the weakest topic with its detail', async () => {
    open('/topics')
    expect(await screen.findByRole('heading', { level: 1, name: 'Topics that need your attention.' }, SLOW)).toBeInTheDocument()
    expect(await screen.findByRole('heading', { level: 2, name: 'ABG' }, SLOW)).toBeInTheDocument()
    expect(screen.getByText('Last reviewed')).toBeInTheDocument()
    expect(await screen.findByText('yesterday', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('2 prompts')).toBeInTheDocument()
    expect(screen.getByText(/exam in 41 days/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Review this topic' })).toHaveAttribute('href', '/study/session?topic=t1')
  })
})

describe('Exam', () => {
  it('leads with the nearest exam, the blueprint and readiness', async () => {
    vi.stubEnv('VITE_FEATURE_ASSISTANT', '1')
    open('/exam', { '/api/library/v1/courses/c1/items': [ITEM, ...Array.from({ length: 12 }, (_, n) => MCQ(n))] })
    expect(await screen.findByRole('heading', { level: 2, name: 'Respiratory Nursing' }, SLOW)).toBeInTheDocument()
    expect(screen.getByText('41')).toBeInTheDocument()
    expect(screen.getByText('days to go')).toBeInTheDocument()
    expect(await screen.findByText('Blueprint', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('ABG')).toBeInTheDocument()
    expect(screen.getByText('40%', { selector: '.blueprint-pct' })).toBeInTheDocument()
    expect(screen.getByText(/No attempt yet/)).toBeInTheDocument()
    await waitFor(() => expect(screen.getByRole('button', { name: 'Begin' })).toBeEnabled())
    expect(screen.getByRole('radio', { name: /Quick check/ })).toBeInTheDocument()
    expect(screen.getByRole('radio', { name: /Every question/ })).toHaveTextContent('12')
    expect(screen.queryByRole('radio', { name: /Standard block/ })).not.toBeInTheDocument()
  })

  it('offers no block when the course has no multiple-choice question', async () => {
    vi.stubEnv('VITE_FEATURE_ASSISTANT', '1')
    open('/exam')
    expect(await screen.findByRole('heading', { level: 2, name: 'Respiratory Nursing' }, SLOW)).toBeInTheDocument()
    expect(await screen.findAllByText('This course has no multiple-choice questions yet.', {}, SLOW)).not.toHaveLength(0)
    expect(screen.getByRole('button', { name: 'Begin' })).toBeDisabled()
    expect(screen.queryByRole('radiogroup')).not.toBeInTheDocument()
  })
})

describe('Progress', () => {
  it('reads streak, recall, time and the target from the services', async () => {
    open('/stats')
    expect(await screen.findByRole('heading', { level: 1, name: 'The habit is becoming knowledge.' }, SLOW)).toBeInTheDocument()
    expect(await screen.findByText('day streak', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('12m', { selector: '.progress-stats strong' })).toBeInTheDocument()
    expect(await screen.findByText('Target · 3.5h', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('Longest streak')).toBeInTheDocument()
    expect(screen.getByText('30')).toBeInTheDocument()
    expect(screen.getByText('Reviews completed')).toBeInTheDocument()
  })
})

describe('Settings', () => {
  it('has the scheduler settings on the Study tab', async () => {
    open('/settings?tab=study')
    expect(await screen.findByRole('heading', { level: 2, name: 'Study defaults' }, SLOW)).toBeInTheDocument()
    expect(await screen.findByDisplayValue('30 minutes', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByDisplayValue('90%')).toBeInTheDocument()
    for (const b of screen.getAllByRole('button', { name: 'Save' })) expect(b).toBeDisabled()
  })

  it('lists the assistant connections and offers a new one', async () => {
    vi.stubEnv('VITE_FEATURE_ASSISTANT', '1')
    open('/settings?tab=connections')
    expect(await screen.findByText('Claude Desktop', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Revoke' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Create a connection' })).toBeInTheDocument()
    expect(screen.getByText(/not used yet/)).toBeInTheDocument()
  })
})

describe('Cards', () => {
  it('lists the course by topic and saves a card written by hand', async () => {
    const api = open('/cards', { '/api/library/v1/courses/c1/items/batch': () => ({ status: 201, body: { created: 1, ids: ['i2'] } }) })
    expect(await screen.findByRole('heading', { level: 1, name: 'Cards, written by you.' }, SLOW)).toBeInTheDocument()
    expect(await screen.findByText('What does a low pH with a high PaCO2 point to?', {}, SLOW)).toBeInTheDocument()
    expect(screen.getByText('1 card')).toBeInTheDocument()
    expect(screen.getByLabelText('Topic')).toHaveValue('ABG')
    fireEvent.click(screen.getByRole('button', { name: 'Add card' }))
    expect(await screen.findByText('Write the front.')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Front'), { target: { value: 'Normal arterial pH range?' } })
    fireEvent.change(screen.getByLabelText('Back'), { target: { value: 'Ask the lecturer; verify before trusting a number.' } })
    fireEvent.click(screen.getByRole('button', { name: 'Add card' }))
    expect(await screen.findByText('Card added.', {}, SLOW)).toBeInTheDocument()
    await waitFor(() => expect(screen.getByLabelText('Front')).toHaveValue(''))
    expect(api.calls).toContain('POST /api/library/v1/courses/c1/items/batch')
    expect(api.calls).not.toContain('PUT /api/library/v1/courses/c1/topics')
  })

  it('edits a card in place and deletes one after a confirmation', async () => {
    const api = open('/cards')
    expect(await screen.findByText('What does a low pH with a high PaCO2 point to?', {}, SLOW)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Edit' }))
    const front = screen.getByLabelText('Front', { selector: 'form.editing input' })
    expect(front).toHaveValue('What does a low pH with a high PaCO2 point to?')
    expect(screen.getByLabelText('Back', { selector: 'form.editing textarea' })).toHaveValue('Respiratory acidosis')
    fireEvent.change(front, { target: { value: 'Low pH, high PaCO2: which disorder?' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save' }))
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Save' })).not.toBeInTheDocument())
    fireEvent.click(screen.getByRole('button', { name: 'Delete' }))
    expect(screen.getByText(/Delete this card\?/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(screen.queryByText(/Delete this card\?/)).not.toBeInTheDocument()
    expect(api.calls).not.toContain('DELETE /api/library/v1/items/i1')
    fireEvent.click(screen.getByRole('button', { name: 'Delete' }))
    fireEvent.click(screen.getByRole('button', { name: 'Delete' }))
    await waitFor(() => expect(api.calls).toContain('DELETE /api/library/v1/items/i1'))
    expect(api.calls).toContain('PATCH /api/library/v1/items/i1')
  })

  it('has no Materials, Exam or Connections without the assistant', async () => {
    open('/settings')
    expect(await screen.findByRole('heading', { level: 1 }, SLOW)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Connections' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Materials' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Exam' })).not.toBeInTheDocument()
  })
})
