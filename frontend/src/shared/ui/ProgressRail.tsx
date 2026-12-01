import type { ReactNode } from 'react'

interface Props {
  value: number
  left: ReactNode
  right?: ReactNode
}

export function ProgressRail({ value, left, right }: Props) {
  return (
    <div className="progress">
      <span>{left}</span>
      <span className="rail" role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={Math.round(value * 100)}>
        <i style={{ width: `${Math.min(100, Math.max(0, value * 100))}%` }} />
      </span>
      {right !== undefined && <span>{right}</span>}
    </div>
  )
}
