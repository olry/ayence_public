export type ReviewState = 'overdue' | 'due' | 'new' | 'learning' | 'almost' | 'known'

const FILL: Record<ReviewState, number> = { overdue: 0, due: 0.5, new: 0, learning: 0.25, almost: 0.75, known: 1 }

const C = 7
const R = 5.5

function at(f: number) {
  const a = f * 2 * Math.PI - Math.PI / 2
  return `${(C + R * Math.cos(a)).toFixed(3)},${(C + R * Math.sin(a)).toFixed(3)}`
}

export function StateIcon({ state, size = 14 }: { state: ReviewState; size?: number }) {
  const f = FILL[state]
  return (
    <svg width={size} height={size} viewBox="0 0 14 14" aria-hidden="true" focusable="false">
      <circle cx={C} cy={C} r={R} fill="none" stroke="currentColor" strokeWidth="1.5" />
      {state === 'overdue' && <circle cx={C} cy={C} r="2.5" fill="currentColor" />}
      {f >= 1 && <circle cx={C} cy={C} r={R} fill="currentColor" />}
      {f > 0 && f < 1 && <path d={`M${C},${C} L${at(0)} A${R},${R} 0 ${f > 0.5 ? 1 : 0} 1 ${at(f)} Z`} fill="currentColor" />}
    </svg>
  )
}
