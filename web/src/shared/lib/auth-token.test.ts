import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

// auth-token reads localStorage and schedules its expiry when the module loads, so every test seeds
// storage first and then imports a fresh copy.
const STORAGE_KEY = 'campusmarket.auth'
const NOW = new Date('2026-12-12T12:00:00Z')
const inMinutes = (minutes: number) => new Date(NOW.getTime() + minutes * 60_000).toISOString()

async function loadAuthToken() {
  vi.resetModules()
  const { authToken } = await import('./auth-token')
  return authToken
}

function store(value: unknown) {
  localStorage.setItem(STORAGE_KEY, typeof value === 'string' ? value : JSON.stringify(value))
}

beforeEach(() => {
  vi.useFakeTimers()
  vi.setSystemTime(NOW)
})
afterEach(() => vi.useRealTimers())

describe('loading the stored token', () => {
  it('restores a token that is still valid', async () => {
    const token = { accessToken: 'abc', expiresAt: inMinutes(30) }
    store(token)
    expect((await loadAuthToken()).get()).toEqual(token)
  })

  it('ignores an expired token', async () => {
    store({ accessToken: 'abc', expiresAt: inMinutes(-1) })
    expect((await loadAuthToken()).get()).toBeNull()
  })

  it.each([
    ['broken JSON', '{not json'],
    ['a missing token', { expiresAt: inMinutes(30) }],
    ['a token that is not a string', { accessToken: 42, expiresAt: inMinutes(30) }],
  ])('ignores %s', async (_, value) => {
    store(value)
    expect((await loadAuthToken()).get()).toBeNull()
  })

  it('starts signed out with nothing stored', async () => {
    expect((await loadAuthToken()).get()).toBeNull()
  })
})

describe('set', () => {
  it('keeps the token, stores it and notifies subscribers', async () => {
    const authToken = await loadAuthToken()
    const listener = vi.fn()
    authToken.subscribe(listener)
    const token = { accessToken: 'abc', expiresAt: inMinutes(60) }

    authToken.set(token)

    expect(authToken.get()).toEqual(token)
    expect(JSON.parse(localStorage.getItem(STORAGE_KEY)!)).toEqual(token)
    expect(listener).toHaveBeenCalledTimes(1)
  })

  it('still works in memory when storage is unavailable', async () => {
    const authToken = await loadAuthToken()
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('QuotaExceededError')
    })
    const token = { accessToken: 'abc', expiresAt: inMinutes(60) }

    expect(() => authToken.set(token)).not.toThrow()
    expect(authToken.get()).toEqual(token)
  })
})

describe('clear', () => {
  it('logging out removes the token without reporting it as unauthorized', async () => {
    const authToken = await loadAuthToken()
    authToken.set({ accessToken: 'abc', expiresAt: inMinutes(60) })
    const listener = vi.fn()
    const unauthorized = vi.fn()
    authToken.subscribe(listener)
    authToken.onUnauthorized(unauthorized)

    authToken.clear('logout')

    expect(authToken.get()).toBeNull()
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull()
    expect(listener).toHaveBeenCalledTimes(1)
    expect(unauthorized).not.toHaveBeenCalled()
  })

  it('reports a rejected token to onUnauthorized listeners', async () => {
    const authToken = await loadAuthToken()
    authToken.set({ accessToken: 'abc', expiresAt: inMinutes(60) })
    const unauthorized = vi.fn()
    authToken.onUnauthorized(unauthorized)

    authToken.clear('unauthorized')

    expect(unauthorized).toHaveBeenCalledWith('unauthorized')
  })

  it('reports nothing when there was no token to clear', async () => {
    const authToken = await loadAuthToken()
    const unauthorized = vi.fn()
    authToken.onUnauthorized(unauthorized)

    authToken.clear('unauthorized')

    expect(unauthorized).not.toHaveBeenCalled()
  })
})

describe('expiry', () => {
  it('get() stops returning the token at expiresAt, even before the timer runs', async () => {
    const authToken = await loadAuthToken()
    authToken.set({ accessToken: 'abc', expiresAt: inMinutes(60) })

    vi.setSystemTime(new Date(inMinutes(60)))

    expect(authToken.get()).toBeNull()
  })

  it('clears the session at expiresAt and reports it as expired', async () => {
    const authToken = await loadAuthToken()
    const unauthorized = vi.fn()
    authToken.onUnauthorized(unauthorized)
    authToken.set({ accessToken: 'abc', expiresAt: inMinutes(60) })

    vi.advanceTimersByTime(60 * 60_000 - 1)
    expect(unauthorized).not.toHaveBeenCalled()

    vi.advanceTimersByTime(1)
    expect(unauthorized).toHaveBeenCalledWith('expired')
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull()
  })

  it('schedules the expiry of a token restored from storage', async () => {
    store({ accessToken: 'abc', expiresAt: inMinutes(5) })
    const authToken = await loadAuthToken()
    const unauthorized = vi.fn()
    authToken.onUnauthorized(unauthorized)

    vi.advanceTimersByTime(5 * 60_000)

    expect(unauthorized).toHaveBeenCalledWith('expired')
  })

  it('a new token replaces the previous expiry', async () => {
    const authToken = await loadAuthToken()
    const unauthorized = vi.fn()
    authToken.onUnauthorized(unauthorized)
    authToken.set({ accessToken: 'old', expiresAt: inMinutes(5) })
    authToken.set({ accessToken: 'new', expiresAt: inMinutes(60) })

    vi.advanceTimersByTime(5 * 60_000)

    expect(unauthorized).not.toHaveBeenCalled()
    expect(authToken.get()?.accessToken).toBe('new')
  })
})

describe('other tabs', () => {
  it('picks up a sign-in from another tab', async () => {
    const authToken = await loadAuthToken()
    const listener = vi.fn()
    authToken.subscribe(listener)
    const token = { accessToken: 'from-other-tab', expiresAt: inMinutes(60) }

    store(token)
    window.dispatchEvent(new StorageEvent('storage', { key: STORAGE_KEY }))

    expect(authToken.get()).toEqual(token)
    expect(listener).toHaveBeenCalled()
  })

  it('ignores changes to other storage keys', async () => {
    const authToken = await loadAuthToken()
    const listener = vi.fn()
    authToken.subscribe(listener)

    window.dispatchEvent(new StorageEvent('storage', { key: 'theme' }))

    expect(listener).not.toHaveBeenCalled()
  })
})

describe('subscriptions', () => {
  it('stop after unsubscribing', async () => {
    const authToken = await loadAuthToken()
    const listener = vi.fn()
    const unsubscribe = authToken.subscribe(listener)

    unsubscribe()
    authToken.set({ accessToken: 'abc', expiresAt: inMinutes(60) })

    expect(listener).not.toHaveBeenCalled()
  })
})
