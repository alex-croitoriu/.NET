import { useState } from 'react'
import { toast } from 'sonner'

import { useRefreshListings } from '../hooks/use-refresh-listings'
import { useConfirmSale } from '@/shared/api/generated/listings/listings'
import { formatMoney } from '@/shared/lib/format'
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

/**
 * POST /v1/listings/{id}/confirm-sale. Only the seller, only while a buyer's hold is active.
 * Asks first because it can't be undone. Pessimistic (spinner): the server refuses if the hold
 * lapsed in the meantime, and the global toast explains why.
 */
export function ConfirmSaleButton({
  listing,
  size = 'sm',
  className,
}: {
  listing: { id: string; title: string; price: number; currency: string }
  size?: 'sm' | 'lg'
  className?: string
}) {
  const [open, setOpen] = useState(false)
  const refreshListings = useRefreshListings()

  const confirm = useConfirmSale({
    mutation: {
      onSuccess: async () => {
        await refreshListings()
        setOpen(false)
        toast.success(`Sold “${listing.title}”`, { description: 'It’s in your sold listings now.' })
      },
    },
  })

  return (
    <Dialog open={open} onOpenChange={(next) => !confirm.isPending && setOpen(next)}>
      <DialogTrigger asChild>
        <Button size={size} className={className}>
          Confirm sale
        </Button>
      </DialogTrigger>
      <DialogContent showCloseButton={!confirm.isPending}>
        <DialogHeader>
          <DialogTitle className="font-display text-2xl">Confirm the sale?</DialogTitle>
          <DialogDescription className="text-pretty">
            Do this once you’ve handed over “{listing.title}” and been paid. It’s marked as sold for{' '}
            <span className="tabular">{formatMoney(listing.price, listing.currency)}</span>, and this can’t be undone.
          </DialogDescription>
        </DialogHeader>
        <DialogFooter>
          <DialogClose asChild>
            <Button variant="outline" disabled={confirm.isPending}>
              Not yet
            </Button>
          </DialogClose>
          <Button loading={confirm.isPending} onClick={() => confirm.mutate({ id: listing.id })}>
            {confirm.isPending ? 'Confirming…' : 'Confirm sale'}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
