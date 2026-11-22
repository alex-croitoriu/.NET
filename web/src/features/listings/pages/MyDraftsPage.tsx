import { FilePenLineIcon, PencilIcon, PlusIcon, RotateCwIcon } from 'lucide-react'
import { Link, useNavigate } from 'react-router'
import { toast } from 'sonner'

import { categorySingular, conditionLabel } from '../components/labels'
import { useRefreshListings } from '../hooks/use-refresh-listings'
import { useSession } from '@/features/members'
import { usePublishListing } from '@/shared/api/generated/listings/listings'
import { useGetMyListings } from '@/shared/api/generated/members/members'
import type { MyListingItem } from '@/shared/api/generated/model'
import { formatDate, moneyParts } from '@/shared/lib/format'
import { Button } from '@/shared/ui/button'
import { Card } from '@/shared/ui/card'
import { ContentSwap, PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'
import { Skeleton } from '@/shared/ui/skeleton'

/** The signed-in member's drafts. Publishing one puts it on sale, so it leaves this page. */
export function MyDraftsPage() {
  const { member } = useSession()
  const drafts = useGetMyListings(member?.id ?? '', { status: 'Draft' }, { query: { enabled: !!member } })
  const items = drafts.data?.items

  return (
    <PageTransition as="section" className="mx-auto flex w-full max-w-2xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div className="flex flex-col gap-1">
          <h1 className="font-display text-3xl sm:text-4xl">My drafts</h1>
          <p className="text-pretty text-muted-foreground">Only you can see drafts. Publish one to put it on sale.</p>
        </div>
        <Button asChild variant="outline" className="shrink-0 self-start sm:self-auto">
          <Link to="/listings/new">
            <PlusIcon />
            Sell something
          </Link>
        </Button>
      </Reveal>

      <ContentSwap
        loading={!items && !drafts.isError}
        skeleton={
          <ul className="flex flex-col gap-3" aria-label="Loading drafts">
            {[0, 1, 2].map((i) => (
              <li key={i}>
                <DraftSkeleton />
              </li>
            ))}
          </ul>
        }
      >
        {drafts.isError && !items ? (
          <Reveal>
            <Card className="items-center gap-3 px-6 py-12 text-center">
              <p className="font-medium">Your drafts didn’t load</p>
              <p className="max-w-xs text-sm text-pretty text-muted-foreground">Check that the API is running, then try again.</p>
              <Button variant="outline" className="mt-2" loading={drafts.isFetching} onClick={() => drafts.refetch()}>
                <RotateCwIcon />
                Try again
              </Button>
            </Card>
          </Reveal>
        ) : items && items.length === 0 ? (
          <Reveal>
            <Card className="items-center gap-3 px-6 py-12 text-center">
              <FilePenLineIcon className="size-6 text-muted-foreground" aria-hidden />
              <p className="font-medium">No drafts</p>
              <p className="max-w-xs text-sm text-pretty text-muted-foreground">
                When you sell something, choose Save as draft to finish it later. It waits here until you publish it.
              </p>
              <Button asChild variant="outline" className="mt-2">
                <Link to="/listings/new">Sell something</Link>
              </Button>
            </Card>
          </Reveal>
        ) : (
          <RevealGroup as="ul" className="flex flex-col gap-3">
            {items?.map((draft) => (
              <Reveal as="li" key={draft.id}>
                <DraftRow draft={draft} />
              </Reveal>
            ))}
          </RevealGroup>
        )}
      </ContentSwap>
    </PageTransition>
  )
}

function DraftRow({ draft }: { draft: MyListingItem }) {
  const navigate = useNavigate()
  const refreshListings = useRefreshListings()
  const price = moneyParts(draft.price, draft.currency)

  // Pessimistic: the server decides (it only publishes drafts). Errors use the global toast.
  const publish = usePublishListing({
    mutation: {
      onSuccess: () => {
        toast.success(`Published “${draft.title}”`, {
          description: 'It’s on sale now.',
          action: { label: 'View', onClick: () => navigate(`/listings/${draft.id}`) },
        })
        return refreshListings()
      },
    },
  })

  return (
    <Card className="flex-col gap-4 px-5 py-4 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex min-w-0 flex-col gap-1">
        <p className="truncate font-medium">{draft.title}</p>
        <p className="text-sm text-muted-foreground">
          {categorySingular[draft.category]}, {conditionLabel[draft.condition].toLowerCase()}. Saved{' '}
          <time dateTime={draft.createdAt}>{formatDate(draft.createdAt)}</time>
        </p>
      </div>
      <div className="flex shrink-0 items-center justify-between gap-4 sm:justify-end">
        <p className="whitespace-nowrap">
          <span className="tabular font-display text-2xl leading-none">{price.amount}</span>
          <span className="ml-1 text-sm text-muted-foreground">{price.currency}</span>
        </p>
        <div className="flex gap-2">
          <Button asChild size="sm" variant="outline">
            <Link to={`/listings/${draft.id}/edit`}>
              <PencilIcon />
              Edit
            </Link>
          </Button>
          <Button size="sm" loading={publish.isPending} onClick={() => publish.mutate({ id: draft.id })}>
            {publish.isPending ? 'Publishing…' : 'Publish'}
          </Button>
        </div>
      </div>
    </Card>
  )
}

function DraftSkeleton() {
  return (
    <Card className="flex-row items-center justify-between gap-4 px-5 py-4">
      <div className="flex flex-col gap-2">
        <Skeleton className="h-4 w-40" />
        <Skeleton className="h-3.5 w-56" />
      </div>
      <div className="flex items-center gap-4">
        <Skeleton className="h-6 w-16" />
        <Skeleton className="h-8 w-36" />
      </div>
    </Card>
  )
}
