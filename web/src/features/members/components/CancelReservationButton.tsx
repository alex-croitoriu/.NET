import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { toast } from 'sonner'

import { useCancelReservation } from '@/shared/api/generated/reservations/reservations'
import type { MyReservationItem } from '@/shared/api/generated/model'
import { Button } from '@/shared/ui/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/shared/ui/dialog'

/** Queries that show reservation state: my reservations and every listings query (status badges). */
const showsReservations = (key: readonly unknown[]) =>
  typeof key[0] === 'string' && (key[0].endsWith('/reservations') || key[0].startsWith('/v1/listings'))

/**
 * DELETE /v1/reservations/{id}. Only the buyer can cancel, and only while the hold is active.
 * Confirmed first: once released, anyone can reserve the item. Pessimistic (spinner) because the
 * server can refuse, e.g. if the hold expired in the meantime.
 */
export function CancelReservationButton({ item }: { item: MyReservationItem }) {
  const [open, setOpen] = useState(false)
  const queryClient = useQueryClient()

  const cancel = useCancelReservation({
    mutation: {
      onSuccess: async () => {
        await queryClient.invalidateQueries({ predicate: (q) => showsReservations(q.queryKey) })
        setOpen(false)
        toast.success('Reservation cancelled', {
          description: `“${item.listingTitle}” is available to other students again.`,
        })
      },
      // Errors: the global toast explains; the dialog stays open so you can retry or keep it.
    },
  })

  return (
    <Dialog open={open} onOpenChange={(next) => !cancel.isPending && setOpen(next)}>
      <DialogTrigger asChild>
        <Button variant="outline" size="sm">
          Cancel
        </Button>
      </DialogTrigger>
      <DialogContent showCloseButton={!cancel.isPending}>
        <DialogHeader>
          <DialogTitle className="font-display text-2xl">Cancel this reservation?</DialogTitle>
          <DialogDescription className="text-pretty">
            The seller stops holding “{item.listingTitle}” for you, and anyone can reserve it again.
          </DialogDescription>
        </DialogHeader>
        <DialogFooter>
          <DialogClose asChild>
            <Button variant="outline" disabled={cancel.isPending}>
              Keep reservation
            </Button>
          </DialogClose>
          <Button
            variant="destructive"
            loading={cancel.isPending}
            onClick={() => cancel.mutate({ id: item.reservationId })}
          >
            {cancel.isPending ? 'Cancelling…' : 'Cancel reservation'}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
