import type { AiConnection, AuthConfig, AuthEvent, ConnectionCreated, ProfilePatch, RegisterInput, Session, SessionInfo, User } from '@/shared/types'

import { request } from './client'

const base = '/api/identity/v1'

export const identityApi = {
  config: () => request<AuthConfig>(`${base}/config`, { anonymous: true }),
  login: (email: string, password: string) => request<Session>(`${base}/login`, { method: 'POST', body: { email, password }, anonymous: true }),
  register: (input: RegisterInput) => request<Session>(`${base}/register`, { method: 'POST', body: input, anonymous: true }),
  refresh: () => request<Session>(`${base}/refresh`, { method: 'POST', anonymous: true }),
  logout: () => request<void>(`${base}/logout`, { method: 'POST', anonymous: true }),
  googleStart: (lang: string, termsVersion: string) =>
    request<{ url: string }>(`${base}/google/start`, { method: 'POST', body: { lang, termsVersion }, anonymous: true }),
  googleCallback: (code: string, state: string) =>
    request<Session>(`${base}/google/callback`, { method: 'POST', body: { code, state }, anonymous: true }),
  forgotPassword: (email: string, lang: string) => request<void>(`${base}/password/forgot`, { method: 'POST', body: { email, lang }, anonymous: true }),
  resetPassword: (email: string, token: string, newPassword: string) =>
    request<void>(`${base}/password/reset`, { method: 'POST', body: { email, token, newPassword }, anonymous: true }),
  verifyEmail: (email: string, token: string) => request<void>(`${base}/email/verify`, { method: 'POST', body: { email, token }, anonymous: true }),

  acceptTerms: (version: string) => request<User>(`${base}/me/terms`, { method: 'POST', body: { version } }),
  updateProfile: (patch: ProfilePatch) => request<User>(`${base}/me`, { method: 'PATCH', body: patch }),
  changeEmail: (password: string, newEmail: string, lang: string) => request<User>(`${base}/me/email`, { method: 'POST', body: { password, newEmail, lang } }),
  changePassword: (currentPassword: string, newPassword: string) =>
    request<void>(`${base}/me/password`, { method: 'POST', body: { currentPassword, newPassword } }),
  resendVerification: (lang: string) => request<void>(`${base}/email/resend`, { method: 'POST', body: { lang } }),
  sessions: () => request<SessionInfo[]>(`${base}/me/sessions`),
  revokeSession: (id: number) => request<void>(`${base}/me/sessions/${id}`, { method: 'DELETE' }),
  revokeOthers: () => request<{ revoked: number }>(`${base}/me/sessions/revoke-others`, { method: 'POST', body: {} }),
  events: (limit = 20) => request<AuthEvent[]>(`${base}/me/events`, { query: { limit } }),
  deleteAccount: (password: string) => request<void>(`${base}/me/delete`, { method: 'POST', body: { password } }),
  connections: () => request<AiConnection[]>(`${base}/me/connections`),
  createConnection: (name: string) => request<ConnectionCreated>(`${base}/me/connections`, { method: 'POST', body: { name } }),
  revokeConnection: (id: string) => request<void>(`${base}/me/connections/${id}`, { method: 'DELETE' }),
}
