export const keys = {
  library: {
    all: ['library'] as const,
    courses: () => ['library', 'courses'] as const,
    topics: () => ['library', 'topics'] as const,
    item: (itemId: string) => ['library', 'item', itemId] as const,
    items: (courseId: string) => ['library', 'items', courseId] as const,
    invites: (courseId: string) => ['library', 'invites', courseId] as const,
    members: (courseId: string) => ['library', 'members', courseId] as const,
  },
  learning: {
    all: ['learning'] as const,
    summary: (course?: string) => ['learning', 'summary', course ?? null] as const,
    queue: (course?: string, limit?: number, overdue?: boolean, topic?: string) => ['learning', 'queue', course ?? null, limit ?? null, overdue ?? false, topic ?? null] as const,
    settings: () => ['learning', 'settings'] as const,
    streak: () => ['learning', 'streak'] as const,
    overview: () => ['learning', 'overview'] as const,
    forecast: (days: number, course?: string) => ['learning', 'forecast', days, course ?? null] as const,
    mastery: (course?: string) => ['learning', 'mastery', course ?? null] as const,
    history: (days: number, course?: string) => ['learning', 'history', days, course ?? null] as const,
    exams: (course?: string) => ['learning', 'exams', course ?? null] as const,
    intervals: (itemId: string) => ['learning', 'intervals', itemId] as const,
  },
  material: {
    files: (courseId: string) => ['material', 'files', courseId] as const,
  },
  identity: {
    all: ['identity'] as const,
    config: () => ['identity', 'config'] as const,
    sessions: () => ['identity', 'sessions'] as const,
    events: (limit: number) => ['identity', 'events', limit] as const,
    connections: () => ['identity', 'connections'] as const,
  },
}
