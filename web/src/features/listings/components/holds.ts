import type { ListingStatus, ReservationResponse } from '@/shared/api/generated/model'

/**
 * The server releases a lapsed hold lazily (on the next reserve), so an "Active" reservation past its
 * expiry has already ended. Every view that shows holds applies this rule through these helpers.
 */
export function isHoldRunning(reservation: ReservationResponse, now: number): boolean {
  return reservation.status === 'Active' && Date.parse(reservation.expiresAt) > now
}

/** The hold that's still running, if any. */
export function runningHold(reservations: ReservationResponse[], now: number): ReservationResponse | undefined {
  return reservations.find((r) => isHoldRunning(r, now))
}

/** The status visitors see: a "Reserved" listing whose hold ran out can already be reserved again. */
export function effectiveStatus(status: ListingStatus, hold: ReservationResponse | undefined): ListingStatus {
  return status === 'Reserved' && !hold ? 'Active' : status
}
