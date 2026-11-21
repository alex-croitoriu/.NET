/**
 * The access token issued by POST /api/v1/auth/login. Kept in localStorage so it survives a reload.
 * The API issues 60-minute JWTs with no refresh token, so the session simply ends at `expiresAt`.
 *
 * Framework-free on purpose: http.ts (outside React) reads it, React reads it through
 * useSyncExternalStore (features/members), and the app layer reacts to `onUnauthorized`.
 */
export type StoredToken = { accessToken: string; expiresAt: string }
export type ClearReason = 'logout' | 'expired' | 'unauthorized'

const STORAGE_KEY = 'campusmarket.auth'

let current: StoredToken | null = load()
let expiryTimer: ReturnType<typeof setTimeout> | undefined
const listeners = new Set<() => void>()
const unauthorizedListeners = new Set<(reason: ClearReason) => void>()

function load(): StoredToken | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (!raw) return null
    const parsed = JSON.parse(raw) as Partial<StoredToken>
    if (typeof parsed.accessToken !== 'string' || typeof parsed.expiresAt !== 'string') return null
    return isExpired(parsed.expiresAt) ? null : { accessToken: parsed.accessToken, expiresAt: parsed.expiresAt }
  } catch {
    return null
  }
}

function isExpired(expiresAt: string): boolean {
  return Date.parse(expiresAt) <= Date.now()
}

function persist(value: StoredToken | null) {
  try {
    if (value) localStorage.setItem(STORAGE_KEY, JSON.stringify(value))
    else localStorage.removeItem(STORAGE_KEY)
  } catch {
    /* storage unavailable: the session lasts until the tab closes */
  }
}

function scheduleExpiry() {
  clearTimeout(expiryTimer)
  if (!current) return
  // setTimeout overflows above ~24.8 days; tokens here live 60 minutes.
  const ms = Math.min(Date.parse(current.expiresAt) - Date.now(), 2 ** 31 - 1)
  expiryTimer = setTimeout(() => authToken.clear('expired'), Math.max(ms, 0))
}

function emit() {
  for (const listener of listeners) listener()
}

export const authToken = {
  /** Pure read (safe as a useSyncExternalStore snapshot). The expiry timer does the clearing. */
  get(): StoredToken | null {
    return current && !isExpired(current.expiresAt) ? current : null
  },

  set(value: StoredToken) {
    current = value
    persist(value)
    scheduleExpiry()
    emit()
  },

  /** `logout` is user-initiated; the other reasons notify `onUnauthorized` listeners (redirect to /login). */
  clear(reason: ClearReason) {
    const hadToken = current !== null
    current = null
    persist(null)
    clearTimeout(expiryTimer)
    emit()
    if (hadToken && reason !== 'logout') for (const listener of unauthorizedListeners) listener(reason)
  },

  subscribe(listener: () => void): () => void {
    listeners.add(listener)
    return () => listeners.delete(listener)
  },

  onUnauthorized(listener: (reason: ClearReason) => void): () => void {
    unauthorizedListeners.add(listener)
    return () => unauthorizedListeners.delete(listener)
  },
}

// Another tab logged in or out.
window.addEventListener('storage', (event) => {
  if (event.key !== STORAGE_KEY) return
  current = load()
  scheduleExpiry()
  emit()
})

scheduleExpiry()
