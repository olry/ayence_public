export function FormMessage({ ok, children, className = '' }: { ok: boolean; children: React.ReactNode; className?: string }) {
  if (!children) return null
  return (
    <p className={`form-msg ${ok ? 'ok' : 'bad'} ${className}`.trim()} role={ok ? 'status' : 'alert'}>
      {children}
    </p>
  )
}
