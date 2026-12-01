import { useEffect, useState } from 'react'

export function useCountUp(target: number, ms = 800): number {
  const still = typeof window === 'undefined' || typeof window.requestAnimationFrame !== 'function' || window.matchMedia?.('(prefers-reduced-motion: reduce)').matches === true
  const [value, setValue] = useState(still ? target : 0)

  useEffect(() => {
    if (still) { setValue(target); return }
    let frame = 0
    const start = performance.now()
    const tick = (now: number) => {
      const p = Math.min(1, (now - start) / ms)
      setValue(Math.round(target * (1 - (1 - p) ** 3)))
      if (p < 1) frame = window.requestAnimationFrame(tick)
    }
    frame = window.requestAnimationFrame(tick)
    return () => window.cancelAnimationFrame(frame)
  }, [target, ms, still])

  return value
}
