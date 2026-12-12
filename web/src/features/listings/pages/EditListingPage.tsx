import { ChevronLeftIcon, LockIcon, type LucideIcon, PackageOpenIcon } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { toast } from 'sonner'

import { editBackLink, type EditGate, editGate, type SaveStage, saveErrorMessage } from '../components/edit-listing'
import { type ListingFormValues, listingToValues, valuesToRequest } from '../components/listing-values'
import { ListingForm } from '../components/ListingForm'
import { PhotoPicker } from '../components/PhotoPicker'
import { usePhotoDrafts } from '../hooks/use-photo-drafts'
import { useRefreshListings } from '../hooks/use-refresh-listings'
import { useSession } from '@/features/members'
import { useGetListingById, usePublishListing, useUpdateListing } from '@/shared/api/generated/listings/listings'
import type { GetListingByIdResponse } from '@/shared/api/generated/model'
import { Button } from '@/shared/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card'
import { EmptyState } from '@/shared/ui/empty-state'
import { ContentSwap, PageTransition, Reveal } from '@/shared/ui/reveal'
import { Skeleton } from '@/shared/ui/skeleton'

type Intent = 'save' | 'publish'

const locked = {
  Reserved: {
    title: 'Reserved listings can’t be edited',
    body: 'A buyer is holding it at the price they saw, so the details stay as they are.',
  },
  Sold: {
    title: 'Sold listings can’t be edited',
    body: 'The sale is done, so the listing stays as the buyer saw it.',
  },
}

/** Edit a listing you're selling. Drafts can also be published from here. */
export function EditListingPage() {
  const { id = '' } = useParams()
  const { member, isLoadingMember } = useSession()
  const listing = useGetListingById(id, { query: { meta: { errorToast: false } } })
  const back = editBackLink(listing.data, id)

  return (
    <PageTransition className="mx-auto flex w-full max-w-xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-3">
        <Button asChild variant="ghost" size="sm" className="-ml-3 self-start">
          <Link to={back.to}>
            <ChevronLeftIcon />
            {back.label}
          </Link>
        </Button>
        <div className="flex flex-col gap-1">
          <h1 className="font-display text-3xl sm:text-4xl">Edit listing</h1>
          <p className="text-pretty text-muted-foreground">
            {listing.data?.status === 'Draft'
              ? 'It’s a draft: save your changes, or publish it so other students can reserve it.'
              : 'Changes show up for everyone as soon as you save.'}
          </p>
        </div>
      </Reveal>

      <ContentSwap loading={listing.isPending || isLoadingMember} skeleton={<EditSkeleton />}>
        <EditContent gate={editGate(listing.data, member?.id, listing.error)} />
      </ContentSwap>
    </PageTransition>
  )
}

/** The form, or why this listing can't be edited here. */
function EditContent({ gate }: { gate: EditGate }) {
  switch (gate.kind) {
    case 'editable':
      return (
        <Reveal>
          {/* Keyed by listing, not version: a failed photo upload refetches the listing, and the form must
              keep what you typed and which photos are done. Success leaves the page anyway. */}
          <EditForm key={gate.listing.id} listing={gate.listing} />
        </Reveal>
      )
    case 'not-yours':
      return (
        <Notice icon={LockIcon} title="You can only edit your own listings">
          This listing belongs to another student.
        </Notice>
      )
    case 'locked':
      return (
        <Notice icon={LockIcon} title={locked[gate.status].title}>
          {locked[gate.status].body}
        </Notice>
      )
    case 'not-found':
      return (
        <Notice icon={PackageOpenIcon} title="This listing doesn’t exist">
          You may have deleted it, or the link is incomplete.
        </Notice>
      )
    case 'failed':
      return <Notice title="This listing didn’t load">{gate.message}</Notice>
    case 'none':
      return null
  }
}

function EditForm({ listing }: { listing: GetListingByIdResponse }) {
  const navigate = useNavigate()
  const refreshListings = useRefreshListings()
  const [error, setError] = useState<string | null>(null)
  const [pending, setPending] = useState<Intent | null>(null)
  const isDraft = listing.status === 'Draft'
  const photos = usePhotoDrafts(listing.photos)
  const back = editBackLink(listing, listing.id)

  const update = useUpdateListing({ mutation: { meta: { errorToast: false } } })
  const publish = usePublishListing({ mutation: { meta: { errorToast: false } } })

  async function onSubmit(values: ListingFormValues, submitted: string) {
    const intent: Intent = isDraft && submitted === 'publish' ? 'publish' : 'save'
    setError(null)
    setPending(intent)

    let stage: SaveStage = 'details'
    try {
      const saved = await update.mutateAsync({ id: listing.id, data: valuesToRequest(values, listing.currency) })
      stage = 'photos'
      await photos.save(listing.id)
      stage = 'publish'
      if (intent === 'publish') await publish.mutateAsync({ id: listing.id })
      await refreshListings()
      if (intent === 'publish') {
        toast.success(`Published “${saved.title}”`)
        navigate(`/listings/${listing.id}`)
      } else {
        toast.success(`Saved changes to “${saved.title}”`)
        navigate(back.to)
      }
    } catch (err) {
      setPending(null)
      // Once the details saved, other views must show them even though a later step failed.
      if (stage !== 'details') await refreshListings()
      setError(saveErrorMessage(stage, err))
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="font-display text-xl">Listing details</CardTitle>
        <CardDescription>Photos first, then be specific: edition, condition, what’s included.</CardDescription>
      </CardHeader>
      <CardContent>
        <ListingForm
          initialValues={listingToValues(listing)}
          // This page only edits drafts and listings on sale (reserved and sold ones get a notice instead).
          suggestPrice={isDraft ? 'new' : 'on-sale'}
          currency={listing.currency}
          error={error}
          onSubmit={onSubmit}
          photos={<PhotoPicker photos={photos} disabled={!!pending} />}
          actions={
            <>
              {isDraft && (
                <Button type="submit" name="intent" value="publish" loading={pending === 'publish'} disabled={!!pending}>
                  {pending === 'publish' ? 'Publishing…' : 'Publish listing'}
                </Button>
              )}
              <Button
                type="submit"
                name="intent"
                value="save"
                variant={isDraft ? 'outline' : 'default'}
                loading={pending === 'save'}
                disabled={!!pending}
              >
                {pending === 'save' ? 'Saving…' : isDraft ? 'Save draft' : 'Save changes'}
              </Button>
              <Button asChild variant="ghost" className="sm:mr-auto">
                <Link to={back.to}>Cancel</Link>
              </Button>
            </>
          }
        />
      </CardContent>
    </Card>
  )
}

function Notice({ icon, title, children }: { icon?: LucideIcon; title: string; children: ReactNode }) {
  return (
    <Reveal>
      <EmptyState
        icon={icon}
        title={title}
        description={children}
        actions={
          <Button asChild variant="outline">
            <Link to="/listings">Browse listings</Link>
          </Button>
        }
      />
    </Reveal>
  )
}

function EditSkeleton() {
  return (
    <Card className="gap-6" aria-label="Loading listing">
      <div className="flex flex-col gap-2 px-6">
        <Skeleton className="h-6 w-36" />
        <Skeleton className="h-4 w-64" />
      </div>
      <div className="flex flex-col gap-5 px-6">
        {[0, 1, 2, 3].map((i) => (
          <div key={i} className="flex flex-col gap-2">
            <Skeleton className="h-4 w-20" />
            <Skeleton className={i === 1 ? 'h-24 w-full' : 'h-9 w-full'} />
          </div>
        ))}
        <Skeleton className="h-9 w-32 self-end" />
      </div>
    </Card>
  )
}
