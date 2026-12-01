/* eslint-disable no-restricted-globals -- the one place storage is touched */

export function readStorage(key: string): string | null {
  try {
    return localStorage.getItem(key)
  } catch {
    return null
  }
}

export function writeStorage(key: string, value: string) {
  try {
    localStorage.setItem(key, value)
  } catch {
  }
}

const RETURN_KEY = 'ayence.returnTo'

function isReturnPath(path: string) {
  return path.startsWith('/') && !path.startsWith('//') && path !== '/' && !/^\/(login|welcome|auth\/)/.test(path)
}

export function rememberReturn(path: string) {
  if (!isReturnPath(path)) return
  try { sessionStorage.setItem(RETURN_KEY, path) } catch { }
}

export function pendingReturn(): string | null {
  try {
    const path = sessionStorage.getItem(RETURN_KEY)
    return path && isReturnPath(path) ? path : null
  } catch {
    return null
  }
}

export function clearReturn() {
  try { sessionStorage.removeItem(RETURN_KEY) } catch { }
}
