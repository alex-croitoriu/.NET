import { type QueryKey, useQueryClient } from '@tanstack/react-query'
import { useCallback } from 'react'

// Every query that shows listings: the public list (/v1/listings), one listing (/v1/listings/{id})
// and the seller's own listings, drafts included (/v1/members/{id}/listings).
const showsListings = (key: QueryKey) => typeof key[0] === 'string' && key[0].includes('/listings')

/** After a listing is created, changed or published, refetch everything that shows listings. */
export function useRefreshListings() {
  const queryClient = useQueryClient()
  return useCallback(
    () => queryClient.invalidateQueries({ predicate: (q) => showsListings(q.queryKey) }),
    [queryClient],
  )
}
