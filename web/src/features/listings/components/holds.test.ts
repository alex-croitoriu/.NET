import { describe, expect, it } from 'vitest'

import { effectiveStatus, isHoldRunning, runningHold } from './holds'
import { aReservation } from '@/test/fixtures'

const NOW = Date.parse('2026-12-12T12:00:00Z')
const at = (hoursFromNow: number) => new Date(NOW + hoursFromNow * 3_600_000).toISOString()

describe('isHoldRunning', () => {
  it('an active reservation before its expiry is running', () => {
    expect(isHoldRunning(aReservation({ status: 'Active', expiresAt: at(1) }), NOW)).toBe(true)
  })

  it('it has ended at its expiry, even while the server still says Active', () => {
    expect(isHoldRunning(aReservation({ status: 'Active', expiresAt: at(0) }), NOW)).toBe(false)
    expect(isHoldRunning(aReservation({ status: 'Active', expiresAt: at(-1) }), NOW)).toBe(false)
  })

  it('confirmed, cancelled and expired reservations aren’t holds', () => {
    for (const status of ['Confirmed', 'Cancelled', 'Expired'] as const) {
      expect(isHoldRunning(aReservation({ status, expiresAt: at(5) }), NOW)).toBe(false)
    }
  })
})

describe('runningHold', () => {
  it('finds the running hold among older reservations', () => {
    const hold = aReservation({ status: 'Active', expiresAt: at(3) })
    expect(runningHold([aReservation({ status: 'Active', expiresAt: at(-50) }), hold], NOW)).toBe(hold)
  })

  it('is undefined when every hold has ended', () => {
    expect(runningHold([aReservation({ status: 'Active', expiresAt: at(-1) })], NOW)).toBeUndefined()
    expect(runningHold([], NOW)).toBeUndefined()
  })
})

describe('effectiveStatus', () => {
  const hold = aReservation({ status: 'Active', expiresAt: at(3) })

  it('a reserved listing without a running hold is on sale again', () => {
    expect(effectiveStatus('Reserved', undefined)).toBe('Active')
    expect(effectiveStatus('Reserved', hold)).toBe('Reserved')
  })

  it('other statuses stay as they are', () => {
    for (const status of ['Draft', 'Active', 'Sold'] as const) expect(effectiveStatus(status, undefined)).toBe(status)
  })
})
