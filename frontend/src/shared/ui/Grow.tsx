import { useLayoutEffect, useRef, useState, type ReactNode } from 'react'

import { cx } from '@/shared/lib/cx'

export function Grow({ swapKey, children, className }: { swapKey: string; children: ReactNode; className?: string }) {
  const inner = useRef<HTMLDivElement>(null)
  const [height, setHeight] = useState<number | undefined>(undefined)
  const swaps = useRef(0)

  useLayoutEffect(() => {
    const el = inner.current
    if (!el) return
    const measure = () => setHeight(el.offsetHeight)
    measure()
    const ro = new ResizeObserver(measure)
    ro.observe(el)
    return () => ro.disconnect()
  }, [swapKey])
  useLayoutEffect(() => { swaps.current += 1 }, [swapKey])

  return (
    <div className={cx('grow', className)} style={height === undefined ? undefined : { height }}>
      <div className={cx('grow-in', swaps.current > 1 && 'is-swap')} key={swapKey} ref={inner}>{children}</div>
    </div>
  )
}
