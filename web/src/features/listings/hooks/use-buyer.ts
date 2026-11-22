import { useGetMemberById } from '@/shared/api/generated/members/members'

/**
 * The member holding one of your listings, for the seller's views only (never on public pages: the
 * listing page is open to everyone). GET /v1/members/{id} answers any signed-in member.
 * Names rarely change, so it's cached for a while. A deleted member (404) leaves `data` empty and the
 * caller falls back to "a student"; no toast.
 */
export function useBuyer(buyerId: string | undefined) {
  return useGetMemberById(buyerId ?? '', {
    query: { enabled: !!buyerId, staleTime: 5 * 60_000, meta: { errorToast: false } },
  })
}
