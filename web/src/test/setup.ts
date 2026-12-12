/**
 * Runs before every test file (vite.config.ts, test.setupFiles): jest-dom matchers, cleanup between
 * tests, the browser APIs jsdom lacks, and instant animations so content is on screen at once.
 */
import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { MotionGlobalConfig } from 'motion/react'
import { afterEach, vi } from 'vitest'

import { resetFakeApi } from './fake-api'
import { authToken } from '@/shared/lib/auth-token'

// Motion jumps straight to each animation's end state: no waiting for springs in tests.
MotionGlobalConfig.skipAnimations = true

// jsdom has no layout, media queries or observers. Stubs: no media query matches, nothing scrolls,
// and observed elements are never reported (in-view reveals use initial content, see <Reveal inView>).
Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: (query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addEventListener: () => {},
    removeEventListener: () => {},
    addListener: () => {},
    removeListener: () => {},
    dispatchEvent: () => false,
  }),
})

class NoopObserver {
  observe() {}
  unobserve() {}
  disconnect() {}
  takeRecords() {
    return []
  }
}
vi.stubGlobal('IntersectionObserver', NoopObserver)
vi.stubGlobal('ResizeObserver', NoopObserver)
window.scrollTo = () => {}
Element.prototype.scrollTo = () => {}

afterEach(() => {
  cleanup()
  resetFakeApi()
  // Signed out again (signInAs); clear() also stops the token's expiry timer.
  authToken.clear('logout')
  localStorage.clear()
})
