import { describe, expect, it } from 'vitest'

import { formatAge, formatDate, formatMoney, formatMonthYear, formatRelative, moneyParts } from './format'

// Intl separates the currency code with a no-break space; compare with plain spaces.
const plain = (text: string) => text.replace(/ /g, ' ')

describe('formatMoney', () => {
  it('drops the decimals of whole amounts', () => {
    expect(plain(formatMoney(1500, 'RON'))).toBe('RON 1,500')
  })

  it('keeps two decimals otherwise', () => {
    expect(plain(formatMoney(12.5, 'RON'))).toBe('RON 12.50')
  })

  it('uses the currency it is given', () => {
    expect(plain(formatMoney(20, 'EUR'))).toBe('EUR 20')
  })

  it('falls back to "amount code" for a currency Intl rejects', () => {
    expect(formatMoney(1500, 'NOPE')).toBe('1,500 NOPE')
  })
})

describe('moneyParts', () => {
  it('splits the amount from the currency code', () => {
    expect(moneyParts(1500, 'RON')).toEqual({ amount: '1,500', currency: 'RON' })
    expect(moneyParts(0.5, 'RON')).toEqual({ amount: '0.50', currency: 'RON' })
  })
})

describe('formatRelative', () => {
  const now = Date.parse('2026-12-12T12:00:00Z')
  const at = (seconds: number) => new Date(now + seconds * 1000).toISOString()

  it.each([
    [30, 'in 30 seconds'],
    [-30, '30 seconds ago'],
    [5 * 60, 'in 5 minutes'],
    [23 * 3600, 'in 23 hours'],
    [-2 * 86400, '2 days ago'],
    [86400, 'tomorrow'],
  ])('%i s from now reads "%s"', (seconds, expected) => {
    expect(formatRelative(at(seconds), now)).toBe(expected)
  })

  it('switches unit at a minute, an hour and a day', () => {
    expect(formatRelative(at(59), now)).toBe('in 59 seconds')
    expect(formatRelative(at(60), now)).toBe('in 1 minute')
    expect(formatRelative(at(3600), now)).toBe('in 1 hour')
    expect(formatRelative(at(86400 - 1), now)).toBe('in 24 hours')
  })
})

describe('formatDate', () => {
  it('shows a medium date', () => {
    // Midday UTC is the same calendar day in every time zone the app is used in.
    expect(formatDate('2026-01-15T12:00:00Z')).toBe('Jan 15, 2026')
  })
})

describe('formatMonthYear', () => {
  it('reads a calendar date without shifting it a day', () => {
    expect(formatMonthYear('2025-09-01')).toBe('Sep 2025')
  })
})

describe('formatAge', () => {
  const now = Date.parse('2026-12-12T12:00:00Z')

  it.each([
    ['2026-12-01', 'under a month'],
    ['2026-11-13', 'under a month'],
    ['2026-11-12', '1 month'],
    ['2026-08-12', '4 months'],
    ['2025-12-12', '1 year'],
    ['2024-09-01', '2 years 3 months'],
    ['2025-11-12', '1 year 1 month'],
  ])('bought on %s → "%s"', (bought, expected) => {
    expect(formatAge(bought, now)).toBe(expected)
  })

  it('treats a future date as under a month', () => {
    expect(formatAge('2027-01-01', now)).toBe('under a month')
  })
})
