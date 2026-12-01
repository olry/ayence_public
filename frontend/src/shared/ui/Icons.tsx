import { BRAND } from '@/shared/brand'

interface IconProps {
  size?: number
}

const base = (size: number) => ({
  width: size,
  height: size,
  viewBox: '0 0 24 24',
  fill: 'none' as const,
  stroke: 'currentColor',
  strokeWidth: 1.6,
  strokeLinecap: 'round' as const,
  strokeLinejoin: 'round' as const,
  'aria-hidden': true,
  focusable: false,
})

export function IconToday({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M3 5h18M3 12h18M3 19h18" opacity=".45" />
      <path d="M7 12V5M7 19v-7" />
      <circle cx="7" cy="12" r="2.2" fill="currentColor" stroke="none" />
    </svg>
  )
}

export function IconStudy({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <rect x="3" y="7" width="18" height="12" rx="1" />
      <path d="M6 4h12M7.5 12h9M7.5 15.5h5" />
    </svg>
  )
}

export function IconMaterials({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M6 3h8l5 5v13H6z" />
      <path d="M14 3v5h5M9 13h7M9 17h5" />
    </svg>
  )
}

export function IconUpload({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M12 15V4M7.5 8.5 12 4l4.5 4.5" />
      <path d="M4 15v3.5A1.5 1.5 0 0 0 5.5 20h13a1.5 1.5 0 0 0 1.5-1.5V15" />
    </svg>
  )
}

export function IconCards({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <rect x="3" y="7" width="14" height="11" rx="1.5" />
      <path d="M7 4h13v11" />
    </svg>
  )
}

export function IconTopics({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M4 6h16M4 12h16M4 18h10" />
      <circle cx="20" cy="18" r="1.4" fill="currentColor" stroke="none" />
    </svg>
  )
}

export function IconExam({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M5 3h9l5 5v13H5z" />
      <path d="M14 3v5h5" />
      <path d="M8.5 14.5l2 2 4.5-4.5" />
    </svg>
  )
}

export function IconStats({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M3 20h18" opacity=".45" />
      <path d="M4 16l4.5-5 3.5 3 4-6.5 4 4.5" />
      <circle cx="20" cy="12" r="1.8" fill="currentColor" stroke="none" />
    </svg>
  )
}

export function IconSettings({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M5 6h14M5 12h14M5 18h14" opacity=".45" />
      <circle cx="9" cy="6" r="2.2" />
      <circle cx="15" cy="12" r="2.2" />
      <circle cx="8" cy="18" r="2.2" />
    </svg>
  )
}

export function IconMenu({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M4 7h16M4 12h16M4 17h16" />
    </svg>
  )
}

export function IconArrowRight({ size = 12 }: IconProps) {
  return (
    <svg width={size} height={size} viewBox="0 0 12 12" fill="none" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" focusable="false">
      <path d="M2 6h8M7 3l3 3-3 3" />
    </svg>
  )
}

export function IconChevronDown({ size = 12, className }: IconProps & { className?: string }) {
  return (
    <svg className={className} width={size} height={size} viewBox="0 0 12 12" fill="none" stroke="currentColor" strokeWidth="1.3" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" focusable="false">
      <path d="M2 4.5l4 3 4-3" />
    </svg>
  )
}

export function IconSignOut({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M10 4H5a1 1 0 0 0-1 1v14a1 1 0 0 0 1 1h5" />
      <path d="M9 12h11M17 8.5l3.5 3.5-3.5 3.5" />
    </svg>
  )
}

export function IconClose({ size = 18 }: IconProps) {
  return (
    <svg {...base(size)}>
      <path d="M6 6l12 12M18 6L6 18" />
    </svg>
  )
}

export function BrandMark({ size = 24 }: IconProps) {
  return (
    <svg viewBox="0 0 28 28" width={size} height={size} aria-hidden="true" focusable="false">
      <rect x="1.5" y="1.5" width="25" height="25" fill="none" stroke="currentColor" strokeWidth="2" />
      <rect x="9" y="9" width="17.5" height="17.5" fill="currentColor" />
    </svg>
  )
}

export function BrandLogo({ size = 24 }: IconProps) {
  if (BRAND.logo) return <img className="brand-logo" src={BRAND.logo} width={size} height={size} alt="" />
  return <BrandMark size={size} />
}

export function GoogleMark({ size = 18 }: IconProps) {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false" width={size} height={size}>
      <path fill="#4285F4" d="M22.56 12.25c0-.78-.07-1.53-.2-2.25H12v4.26h5.92a5.06 5.06 0 0 1-2.2 3.32v2.77h3.57c2.08-1.92 3.28-4.74 3.28-8.1z" />
      <path fill="#34A853" d="M12 23c2.97 0 5.46-.98 7.28-2.66l-3.57-2.77c-.98.66-2.23 1.06-3.71 1.06-2.86 0-5.29-1.93-6.16-4.53H2.18v2.84C3.99 20.53 7.7 23 12 23z" />
      <path fill="#FBBC05" d="M5.84 14.09c-.22-.66-.35-1.36-.35-2.09s.13-1.43.35-2.09V7.07H2.18C1.43 8.55 1 10.22 1 12s.43 3.45 1.18 4.93l2.85-2.22.81-.62z" />
      <path fill="#EA4335" d="M12 5.38c1.62 0 3.06.56 4.21 1.64l3.15-3.15C17.45 2.09 14.97 1 12 1 7.7 1 3.99 3.47 2.18 7.07l3.66 2.84c.87-2.6 3.3-4.53 6.16-4.53z" />
    </svg>
  )
}
