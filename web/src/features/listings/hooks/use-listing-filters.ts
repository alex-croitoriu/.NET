import { useSearchParams } from 'react-router'

import { ListingCategory } from '@/shared/api/generated/model'

/** The "Everything" tab: no category in the URL. */
export const ALL_CATEGORIES = 'all'
export const LISTINGS_PAGE_SIZE = 12

const categories = Object.values(ListingCategory)

export type ListingFilters = {
  /** The search text (?q=), trimmed; empty for no search. */
  query: string
  /** ?category=, or undefined for everything (unknown values are ignored). */
  category: ListingCategory | undefined
  /** ?page=, at least 1 (missing or invalid values read as 1). */
  page: number
}

/** A change from the page: a new search, a category tab (`ALL_CATEGORIES` for everything) or a page. */
export type FilterChange = { q?: string; category?: string; page?: number }

export function readFilters(params: URLSearchParams): ListingFilters {
  return {
    query: params.get('q')?.trim() ?? '',
    category: categories.find((c) => c === params.get('category')),
    page: Math.max(1, Number(params.get('page')) || 1),
  }
}

/**
 * The URL after a change. A new search or category starts again from page 1; page 1 and "everything"
 * leave their parameter out, so the plain /listings URL stays the default view.
 */
export function nextParams(current: URLSearchParams, change: FilterChange): URLSearchParams {
  const result = new URLSearchParams(current)
  const set = (name: string, value: string | undefined) => (value ? result.set(name, value) : result.delete(name))
  if (change.q !== undefined) {
    set('q', change.q)
    result.delete('page')
  }
  if (change.category !== undefined) {
    set('category', change.category === ALL_CATEGORIES ? undefined : change.category)
    result.delete('page')
  }
  if (change.page !== undefined) set('page', change.page > 1 ? String(change.page) : undefined)
  return result
}

/**
 * The listings page's filters, kept in the URL (shareable, Back works). `update` applies a change:
 * typing a search replaces the history entry instead of adding one per pause, and a new page of results
 * scrolls to the top (changing category keeps your place).
 */
export function useListingFilters() {
  const [params, setParams] = useSearchParams()

  function update(change: FilterChange) {
    setParams((current) => nextParams(current, change), { replace: change.q !== undefined && params.has('q') })
    if (change.page !== undefined) window.scrollTo({ top: 0 })
  }

  return { ...readFilters(params), update }
}
