import { useQueryClient } from '@tanstack/react-query'
import { Link, useLocation } from 'react-router'
import { toast } from 'sonner'

import { useAuthToken } from '@/features/members'
import {
  getGetListingByIdQueryKey,
  getGetListingsQueryKey,
  useReserveListing,
} from '@/shared/api/generated/listings/listings'
import type { ListingSummary } from '@/shared/api/generated/model'
import { formatDateTime } from '@/shared/lib/format'
import { Button, type ButtonProps } from '@/shared/ui/button'

/**
 * Pessimistic on purpose: the server decides (own listing, already reserved, reservation limit), so the
 * button shows a spinner until it answers. Failures surface through the global error toast.
 */
export function ReserveButton({
  listing,
  size = 'sm',
  className,
}: {
  listing: Pick<ListingSummary, 'id' | 'title' | 'status'>
  size?: ButtonProps['size']
  className?: string
}) {
  const token = useAuthToken()
  const location = useLocation()
  const queryClient = useQueryClient()

  const reserve = useReserveListing({
    mutation: {
      onSuccess: (reservation) => {
        toast.success(`Reserved “${listing.title}”`, {
          description: `Held for you until ${formatDateTime(reservation.expiresAt)}.`,
        })
        return Promise.all([
          queryClient.invalidateQueries({ queryKey: getGetListingsQueryKey() }),
          queryClient.invalidateQueries({ queryKey: getGetListingByIdQueryKey(listing.id) }),
          queryClient.invalidateQueries({ predicate: (q) => String(q.queryKey[0]).endsWith('/reservations') }),
        ])
      },
    },
  })

  // Only published listings can be reserved; the card's status badge explains the rest.
  if (listing.status !== 'Active') return null

  if (!token) {
    const redirect = encodeURIComponent(location.pathname + location.search)
    return (
      <Button asChild size={size} variant="outline" className={className}>
        <Link to={`/login?redirect=${redirect}`}>Sign in to reserve</Link>
      </Button>
    )
  }

  return (
    <Button size={size} className={className} loading={reserve.isPending} onClick={() => reserve.mutate({ id: listing.id })}>
      {reserve.isPending ? 'Reserving…' : 'Reserve'}
    </Button>
  )
}
