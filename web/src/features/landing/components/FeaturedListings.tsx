import { PackageOpenIcon } from 'lucide-react'
import { Link } from 'react-router'

import { ListingCard, ListingCardSkeleton } from '@/features/listings'
import { useGetListings } from '@/shared/api/generated/listings/listings'
import { Button } from '@/shared/ui/button'
import { EmptyState } from '@/shared/ui/empty-state'
import { ContentSwap, Reveal, RevealGroup } from '@/shared/ui/reveal'

const COUNT = 6

/** The newest public listings, straight from GET /listings?sort=Newest (the API never lists drafts). */
export function FeaturedListings() {
  const listings = useGetListings({ sort: 'Newest', pageSize: COUNT })
  const items = listings.data?.items

  return (
    <RevealGroup
      as="section"
      inView
      aria-labelledby="featured-title"
      className="mx-auto flex max-w-6xl flex-col gap-8 px-4 py-16 sm:px-6 sm:py-20"
    >
      <Reveal className="flex flex-wrap items-end justify-between gap-4">
        <div className="flex flex-col gap-2">
          <h2 id="featured-title" className="font-display text-3xl sm:text-4xl">
            Just listed
          </h2>
          <p className="text-muted-foreground">The newest things students are selling right now.</p>
        </div>
        <Button asChild variant="outline">
          <Link to="/listings">See all listings</Link>
        </Button>
      </Reveal>

      <ContentSwap
        inView
        loading={listings.isPending}
        skeleton={
          <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" aria-label="Loading listings">
            {Array.from({ length: COUNT }, (_, i) => (
              <li key={i}>
                <ListingCardSkeleton />
              </li>
            ))}
          </ul>
        }
      >
        {items && items.length > 0 ? (
          <RevealGroup as="ul" className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((listing) => (
              <Reveal as="li" key={listing.id}>
                <ListingCard listing={listing} />
              </Reveal>
            ))}
          </RevealGroup>
        ) : (
          <Reveal>
            <EmptyState
              icon={PackageOpenIcon}
              title={listings.isError ? 'Listings didn’t load' : 'Nothing for sale yet'}
              description={
                listings.isError
                  ? 'Check that the API is running, then reload the page.'
                  : 'Be the first: list something you no longer need.'
              }
              actions={
                !listings.isError && (
                  <Button asChild variant="outline">
                    <Link to="/listings/new">Sell something</Link>
                  </Button>
                )
              }
            />
          </Reveal>
        )}
      </ContentSwap>
    </RevealGroup>
  )
}
