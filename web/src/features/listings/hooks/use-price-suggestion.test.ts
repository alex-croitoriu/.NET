import { describe, expect, it } from 'vitest'

import {
  type RoundedSuggestion,
  roundSuggestion,
  suggestionMessage,
  suggestionRange,
  suggestionStatus,
  type SuggestionStatus,
} from './use-price-suggestion'
import { apiError } from '@/test/fake-api'
import { aSuggestion } from '@/test/fixtures'

// Intl separates the currency code with a no-break space; compare with plain spaces.
const plain = (text: string) => text.replace(/ /g, ' ')

describe('roundSuggestion', () => {
  it('rounds the price and widens the range outwards to whole RON', () => {
    expect(roundSuggestion(aSuggestion({ suggestedPrice: 1849.6, minPrice: 1500.2, maxPrice: 2199.1 }))).toEqual({
      price: 1850,
      low: 1500,
      high: 2200,
      currency: 'RON',
      coldStart: false,
    })
  })

  it('never suggests less than 1 RON', () => {
    expect(roundSuggestion(aSuggestion({ suggestedPrice: 0.3 })).price).toBe(1)
  })

  it('flags a cold start', () => {
    expect(roundSuggestion(aSuggestion({ basis: 'ColdStart' })).coldStart).toBe(true)
  })
})

describe('suggestionRange', () => {
  const rounded = (low: number, high: number): RoundedSuggestion => ({ price: 100, low, high, currency: 'RON', coldStart: false })

  it('shows both ends when the low end is at least 1 RON', () => {
    expect(plain(suggestionRange(rounded(1, 150)))).toBe('Likely between RON 1 and RON 150')
  })

  it('shows only the top when the low end is the API’s 0.01 floor', () => {
    expect(plain(suggestionRange(rounded(0, 300)))).toBe('Likely up to RON 300')
  })
})

describe('suggestionStatus', () => {
  const base = { missing: undefined, fresh: true, pending: false, data: undefined, error: null }

  it('is missing while the form lacks details, whatever happened before', () => {
    expect(suggestionStatus({ ...base, missing: 'Add the original price.', data: aSuggestion(), fresh: false })).toEqual({
      kind: 'missing',
      message: 'Add the original price.',
    })
  })

  it('is idle before the first request and while one runs', () => {
    expect(suggestionStatus({ ...base, fresh: false })).toEqual({ kind: 'idle' })
    expect(suggestionStatus({ ...base, pending: true, data: aSuggestion() })).toEqual({ kind: 'idle' })
  })

  it('is ready with the rounded suggestion when it answers the details shown', () => {
    expect(suggestionStatus({ ...base, data: aSuggestion({ suggestedPrice: 119.6 }) })).toMatchObject({
      kind: 'ready',
      suggestion: { price: 120 },
    })
  })

  it('is outdated when the answer was for other details', () => {
    expect(suggestionStatus({ ...base, fresh: false, data: aSuggestion() })).toEqual({ kind: 'outdated' })
  })

  it('is unavailable on a 503 for the details shown', () => {
    expect(suggestionStatus({ ...base, error: apiError(503, 'Model not loaded') })).toEqual({ kind: 'unavailable' })
  })

  it('carries the API’s message for other errors', () => {
    expect(suggestionStatus({ ...base, error: apiError(400, 'The list price must be positive.') })).toEqual({
      kind: 'error',
      message: 'The list price must be positive.',
    })
  })

  it('doesn’t show an error for details the form no longer shows', () => {
    expect(suggestionStatus({ ...base, fresh: false, error: apiError(503) })).toEqual({ kind: 'idle' })
  })
})

describe('suggestionMessage', () => {
  const ready: SuggestionStatus = {
    kind: 'ready',
    suggestion: { price: 1, low: 0, high: 1, currency: 'RON', coldStart: false },
  }

  it.each<[SuggestionStatus, string]>([
    [{ kind: 'missing', message: 'Add when you bought it.' }, 'Add when you bought it.'],
    [{ kind: 'error', message: 'Something broke.' }, 'Something broke.'],
    [{ kind: 'unavailable' }, 'Price suggestions aren’t available right now. Set your own price.'],
    [{ kind: 'outdated' }, 'You changed the details since the last suggestion.'],
    [ready, 'Based on what similar items have sold for. You set the final price.'],
    [{ kind: 'idle' }, 'Get a suggested price from what similar items have sold for.'],
  ])('%o → "%s"', (status, message) => {
    expect(suggestionMessage(status, false)).toBe(message)
  })

  it('words the idle state as a second look for a listing on sale', () => {
    expect(suggestionMessage({ kind: 'idle' }, true)).toBe('Compare it with what similar items have sold for.')
  })
})
