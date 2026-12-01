export interface User {
  id: string
  email: string
  displayName: string
  plan: string
  createdAt: string
  emailConfirmed: boolean
  hasPassword: boolean
  domain: string | null
  field: string | null
  school: string | null
  onboarded: boolean
  passwordChangedAt: string | null
  acceptedTermsVersion: string | null
}

export interface AiConnection {
  id: string
  name: string
  createdAt: string
  expiresAt: string
  lastUsedAt: string | null
  client: string | null
  active: boolean
}

export interface ConnectionCreated {
  connection: AiConnection
  token: string
}

export interface Session {
  accessToken: string
  expiresAt: string
  user: User
}

export interface ProfilePatch {
  displayName?: string
  domain?: string
  field?: string
  school?: string
  onboarded?: boolean
}

export interface SessionInfo {
  id: number
  createdAt: string
  lastUsedAt: string | null
  ip: string | null
  userAgent: string | null
  current: boolean
}

export interface AuthEvent {
  kind: string
  detail: string | null
  ip: string | null
  userAgent: string | null
  at: string
}

export interface AuthConfig {
  google: boolean
  captcha: { provider: 'none' | 'turnstile'; siteKey: string }
  registrationOpen?: boolean
}

export interface RegisterInput {
  email: string
  password: string
  displayName: string
  termsVersion: string
  lang: string
  captchaToken?: string
}
