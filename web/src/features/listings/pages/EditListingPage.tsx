import { ChevronLeftIcon, LockIcon, PackageOpenIcon } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { toast } from 'sonner'

import { type ListingFormValues, listingToValues, valuesToRequest } from '../components/listing-values'
import { ListingForm } from '../components/ListingForm'
import { PhotoPicker } from '../components/PhotoPicker'
import { usePhotoDrafts } from '../hooks/use-photo-drafts'
import { useRefreshListings } from '../hooks/use-refresh-listings'
import { useSession } from '@/features/members'
import { useGetListingById, usePublishListing, useUpdateListing } from '@/shared/api/generated/listings/listings'
import type { GetListingByIdResponse } from '@/shared/api/generated/model'
import { problemMessage, problemStatus } from '@/shared/api/problem'
import { Button } from '@/shared/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card'
import { ContentSwap, PageTransition, Reveal } from '@/shared/ui/reveal'
import { Skeleton } from '@/shared/ui/skeleton'

type Intent = 'save' | 'publish'

/** Edit a listing you're selling. Drafts can also be published from here. */
export function EditListingPage() {
  const { id = '' } = useParams()
  const { member, isLoadingMember } = useSession()
  const listing = useGetListingById(id, { query: { meta: { errorToast: false } } })

  return (
    <PageTransition className="mx-auto flex w-full max-w-xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-3">
        <Button asChild variant="ghost" size="sm" className="-ml-3 self-start">
          <Link to={listing.data?.status === 'Draft' ? '/my-listings?tab=drafts' : `/listings/${id}`}>
            <ChevronLeftIcon />
            {listing.data?.status === 'Draft' ? 'My listings' : 'Back to listing'}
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
        {listing.data && member ? (
          listing.data.sellerId !== member.id ? (
            <Notice icon={<LockIcon />} title="You can only edit your own listings">
              This listing belongs to another student.
            </Notice>
          ) : listing.data.status === 'Reserved' || listing.data.status === 'Sold' ? (
            <Notice icon={<LockIcon />} title={listing.data.status === 'Sold' ? 'Sold listings can’t be edited' : 'Reserved listings can’t be edited'}>
              {listing.data.status === 'Sold'
                ? 'The sale is done, so the listing stays as the buyer saw it.'
                : 'A buyer is holding it at the price they saw, so the details stay as they are.'}
            </Notice>
          ) : (
            <Reveal>
              {/* Keyed by listing, not version: a failed photo upload refetches the listing, and the form must
                  keep what you typed and which photos are done. Success leaves the page anyway. */}
              <EditForm key={listing.data.id} listing={listing.data} />
            </Reveal>
          )
        ) : problemStatus(listing.error) === 404 ? (
          <Notice icon={<PackageOpenIcon />} title="This listing doesn’t exist">
            You may have deleted it, or the link is incomplete.
          </Notice>
        ) : listing.isError ? (
          <Notice title="This listing didn’t load">{problemMessage(listing.error)}</Notice>
        ) : null}
      </ContentSwap>
    </PageTransition>
  )
}

function EditForm({ listing }: { listing: GetListingByIdResponse }) {
  const navigate = useNavigate()
  const refreshListings = useRefreshListings()
  const [error, setError] = useState<string | null>(null)
  const [pending, setPending] = useState<Intent | null>(null)
  const isDraft = listing.status === 'Draft'
  const photos = usePhotoDrafts(listing.photos)

  const update = useUpdateListing({ mutation: { meta: { errorToast: false } } })
  const publish = usePublishListing({ mutation: { meta: { errorToast: false } } })

  async function onSubmit(values: ListingFormValues, submitted: string) {
    const intent: Intent = isDraft && submitted === 'publish' ? 'publish' : 'save'
    setError(null)
    setPending(intent)

    let saved: Awaited<ReturnType<typeof update.mutateAsync>> | undefined
    let photosSaved = false
    try {
      saved = await update.mutateAsync({ id: listing.id, data: valuesToRequest(values, listing.currency) })
      await photos.save(listing.id)
      photosSaved = true
      if (intent === 'publish') await publish.mutateAsync({ id: listing.id })
      await refreshListings()
      if (intent === 'publish') {
        toast.success(`Published “${saved.title}”`)
        navigate(`/listings/${listing.id}`)
      } else {
        toast.success(`Saved changes to “${saved.title}”`)
        navigate(isDraft ? '/my-listings?tab=drafts' : `/listings/${listing.id}`)
      }
    } catch (err) {
      setPending(null)
      if (saved) await refreshListings()
      setError(
        !saved
          ? problemMessage(err)
          : !photosSaved
            ? `Saved your changes, but a photo couldn’t be saved: ${problemMessage(err)} Try again; photos that already saved won’t be sent twice.`
            : `Saved your changes, but the listing couldn’t be published: ${problemMessage(err)}`,
      )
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
                <Link to={isDraft ? '/my-listings?tab=drafts' : `/listings/${listing.id}`}>Cancel</Link>
              </Button>
            </>
          }
        />
      </CardContent>
    </Card>
  )
}

function Notice({ icon, title, children }: { icon?: ReactNode; title: string; children: ReactNode }) {
  return (
    <Reveal>
      <Card className="items-center gap-3 px-6 py-12 text-center">
        {icon && <span className="text-muted-foreground [&_svg]:size-6" aria-hidden>{icon}</span>}
        <p className="font-medium">{title}</p>
        <p className="max-w-xs text-sm text-pretty text-muted-foreground">{children}</p>
        <Button asChild variant="outline" className="mt-2">
          <Link to="/listings">Browse listings</Link>
        </Button>
      </Card>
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
