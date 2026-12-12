import { useState } from 'react'

import { type ListingFormValues, suggestionRequest } from '../components/listing-values'
import { useSuggestPrice } from '@/shared/api/generated/listings/listings'
import type { SuggestPriceResponse } from '@/shared/api/generated/model'
import { problemMessage, problemStatus } from '@/shared/api/problem'
import { formatMoney } from '@/shared/lib/format'

/** A suggestion as the panel shows it: whole RON, the range widened outwards (never narrowed). */
export type RoundedSuggestion = {
  price: number
  low: number
  high: number
  currency: string
  /** Few comparable sales: the panel adds its own caution (the API's `warning` names internal enums). */
  coldStart: boolean
}

/** What the panel says, in priority order: see suggestionStatus. */
export type SuggestionStatus =
  | { kind: 'missing'; message: string }
  | { kind: 'unavailable' }
  | { kind: 'error'; message: string }
  | { kind: 'outdated' }
  | { kind: 'ready'; suggestion: RoundedSuggestion }
  | { kind: 'idle' }

/**
 * Whole RON, the way students price things. The model's error (about ±100 RON) often pushes the low end
 * down to its 0.01 floor; the range keeps it (suggestionRange then shows only the top).
 */
export function roundSuggestion(response: SuggestPriceResponse): RoundedSuggestion {
  return {
    price: Math.max(1, Math.round(response.suggestedPrice)),
    low: Math.floor(response.minPrice),
    high: Math.ceil(response.maxPrice),
    currency: response.currency,
    coldStart: response.basis === 'ColdStart',
  }
}

export function suggestionRange({ low, high, currency }: RoundedSuggestion): string {
  return low >= 1
    ? `Likely between ${formatMoney(low, currency)} and ${formatMoney(high, currency)}`
    : `Likely up to ${formatMoney(high, currency)}`
}

/**
 * The panel's state. `fresh`: the last request was made for the details the form shows now; an error
 * or answer for other details is never shown as current. While a request runs, the panel is idle.
 */
export function suggestionStatus({
  missing,
  fresh,
  pending,
  data,
  error,
}: {
  missing: string | undefined
  fresh: boolean
  pending: boolean
  data: SuggestPriceResponse | undefined
  error: unknown
}): SuggestionStatus {
  if (missing) return { kind: 'missing', message: missing }
  // 503: the price model isn't loaded. Say so plainly and let the seller carry on.
  if (fresh && problemStatus(error) === 503) return { kind: 'unavailable' }
  if (fresh && error) return { kind: 'error', message: problemMessage(error) }
  if (!data || pending) return { kind: 'idle' }
  return fresh ? { kind: 'ready', suggestion: roundSuggestion(data) } : { kind: 'outdated' }
}

/** The sentence under the panel's title. `onSale` words it as a second look at a price already asked. */
export function suggestionMessage(status: SuggestionStatus, onSale: boolean): string {
  switch (status.kind) {
    case 'missing':
    case 'error':
      return status.message
    case 'unavailable':
      return 'Price suggestions aren’t available right now. Set your own price.'
    case 'outdated':
      return 'You changed the details since the last suggestion.'
    case 'ready':
      return 'Based on what similar items have sold for. You set the final price.'
    case 'idle':
      return onSale
        ? 'Compare it with what similar items have sold for.'
        : 'Get a suggested price from what similar items have sold for.'
  }
}

/**
 * POST /v1/listings/price-suggestion for what the form shows. Remembers which details the last request
 * was for, so a suggestion for details the form no longer shows reads as out of date.
 * Errors stay in the panel (errorToast: false): a failed suggestion never blocks the form.
 */
export function usePriceSuggestion(values: ListingFormValues) {
  const ask = suggestionRequest(values)
  const suggest = useSuggestPrice({ mutation: { meta: { errorToast: false } } })
  const current = ask.request ? JSON.stringify(ask.request) : null
  const [askedFor, setAskedFor] = useState<string | null>(null)
  const fresh = askedFor === current

  const status = suggestionStatus({
    missing: ask.missing,
    fresh,
    pending: suggest.isPending,
    data: suggest.data,
    error: suggest.error,
  })

  function run() {
    if (!ask.request) return
    setAskedFor(current)
    suggest.mutate({ data: ask.request })
  }

  return {
    status,
    /** Identifies the request the shown suggestion answers (a new one animates in afresh). */
    askedFor,
    pending: suggest.isPending,
    /** There's an answer, but for other details (even while a field is missing): the button offers to ask again. */
    outdated: !!suggest.data && !suggest.isPending && !fresh,
    canAsk: !!ask.request,
    run,
  }
}
