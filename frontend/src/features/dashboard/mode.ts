export type DashboardMode = 'first' | 'early' | 'full'

const FULL_MIN_REVIEWS = 6
const FULL_MIN_ACTIVE_DAYS = 7

export function dashboardMode(totalItems: number, totalReviews: number, activeDays: number): DashboardMode {
  if (totalItems === 0) return 'first'
  if (totalReviews >= FULL_MIN_REVIEWS && activeDays >= FULL_MIN_ACTIVE_DAYS) return 'full'
  return 'early'
}
