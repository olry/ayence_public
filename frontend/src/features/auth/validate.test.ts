import { describe, expect, it } from 'vitest'

import { ApiError } from '@/shared/api'

import { COPY } from './copy'
import { describeError, validate } from './validate'

const t = COPY.en

describe('validate', () => {
  it('requires a name only when registering', () => {
    expect(validate(t, 'register', 'name', ' ')).toBe(t.vName)
    expect(validate(t, 'login', 'name', '')).toBeUndefined()
  })
  it('checks the email shape', () => {
    expect(validate(t, 'login', 'email', '')).toBe(t.vEmail)
    expect(validate(t, 'login', 'email', 'nope')).toBe(t.vEmailValid)
    expect(validate(t, 'login', 'email', 'a@b.co')).toBeUndefined()
  })
  it('enforces the minimum length only when registering', () => {
    expect(validate(t, 'login', 'password', 'short')).toBeUndefined()
    expect(validate(t, 'register', 'password', 'short')).toBe(t.vShort)
  })
})

describe('describeError', () => {
  it('translates a known code', () => {
    expect(describeError(new ApiError('server words', 401, 'invalid_credentials'), t, 'fallback')).toBe(t.codes.invalid_credentials)
  })
  it('uses the fallback when unreachable', () => {
    expect(describeError(new ApiError('Could not reach', 0), t, 'fallback')).toBe('fallback')
  })
  it('otherwise repeats the server message', () => {
    expect(describeError(new ApiError('Locked', 423, 'weird'), t, 'fallback')).toBe('Locked')
  })
})
