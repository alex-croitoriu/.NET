import { ChevronLeftIcon, ChevronRightIcon, PackageOpenIcon, PlusIcon, RotateCwIcon } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'

import { ListingCard, ListingCardSkeleton } from '../components/ListingCard'
import { categoryLabel } from '../components/labels'
import { useGetListings } from '@/shared/api/generated/listings/listings'
import { ListingCategory } from '@/shared/api/generated/model'
import { Button } from '@/shared/ui/button'
import { Card } from '@/shared/ui/card'
import { ContentSwap, PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/shared/ui/tabs'

const PAGE_SIZE = 12
const ALL = 'all'
const categories = Object.values(ListingCategory)

function parseCategory(value: string | null): ListingCategory | undefined {
  return categories.find((c) => c === value)
}

export function ListingsPage() {
  const [params, setParams] = useSearchParams()
  const category = parseCategory(params.get('category'))
  const page = Math.max(1, Number(params.get('page')) || 1)

  // Only listings that can be reserved right now: drafts, reserved and sold ones stay off this page.
  const listings = useGetListings(
    { status: 'Active', category, page, pageSize: PAGE_SIZE },
    { query: { placeholderData: (previous) => previous } },
  )

  const data = listings.data
  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / PAGE_SIZE)) : 1
  // Cards blur in with the page's first reveal. Cards that arrive later (switching category or page,
  // tens of times a session) appear without an entrance, so filtering stays instant.
  // (The flag only matters for cards mounted afterwards, so it can flip once the first entrance ran.)
  const [revealed, setRevealed] = useState(false)

  function update(next: { category?: string; page?: number }) {
    setParams(
      (current) => {
        const result = new URLSearchParams(current)
        if (next.category !== undefined) {
          if (next.category === ALL) result.delete('category')
          else result.set('category', next.category)
          result.delete('page')
        }
        if (next.page !== undefined) {
          if (next.page <= 1) result.delete('page')
          else result.set('page', String(next.page))
        }
        return result
      })
    // A new page of results starts at the top; changing category keeps your place.
    if (next.page !== undefined) window.scrollTo({ top: 0 })
  }

  return (
    <PageTransition as="section" className="flex flex-col gap-8">
      <Reveal as="header" className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div className="flex flex-col gap-2">
          <h1 className="font-display text-4xl text-balance sm:text-5xl">What’s for sale on campus</h1>
          <p className="max-w-prose text-pretty text-muted-foreground">
            Textbooks, problem sets, laptops and lab gear from other students. Reserve something and the seller holds
            it for you.
          </p>
        </div>
        <Button asChild className="shrink-0 self-start sm:self-auto">
          <Link to="/listings/new">
            <PlusIcon />
            Sell something
          </Link>
        </Button>
      </Reveal>

      <Tabs value={category ?? ALL} onValueChange={(value) => update({ category: value })} className="gap-6">
        {/* Scrolls sideways on narrow screens instead of wrapping. */}
        <Reveal className="-mx-4 overflow-x-auto px-4 scrollbar-none sm:mx-0 sm:px-0">
          <TabsList aria-label="Filter by category">
            <TabsTrigger value={ALL} className="px-3 pointer-coarse:px-4">
              Everything
            </TabsTrigger>
            {categories.map((c) => (
              <TabsTrigger key={c} value={c} className="px-3 pointer-coarse:px-4">
                {categoryLabel[c]}
              </TabsTrigger>
            ))}
          </TabsList>
        </Reveal>

        <TabsContent value={category ?? ALL}>
          <ContentSwap
            loading={listings.isPending}
            className="flex flex-col gap-6"
            skeleton={
              <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" aria-label="Loading listings">
                {Array.from({ length: 6 }, (_, i) => (
                  <li key={i}>
                    <ListingCardSkeleton />
                  </li>
                ))}
              </ul>
            }
          >
            {listings.isError && !data ? (
              <Reveal>
                <Card className="items-center gap-3 px-6 py-12 text-center">
                  <p className="font-medium">Listings didn’t load</p>
                  <p className="max-w-xs text-sm text-pretty text-muted-foreground">
                    Check that the API is running, then try again.
                  </p>
                  <Button variant="outline" className="mt-2" loading={listings.isFetching} onClick={() => listings.refetch()}>
                    <RotateCwIcon />
                    Try again
                  </Button>
                </Card>
              </Reveal>
            ) : data && data.items.length === 0 ? (
              <Reveal>
                <Card className="items-center gap-3 px-6 py-12 text-center">
                  <PackageOpenIcon className="size-6 text-muted-foreground" aria-hidden />
                  <p className="font-medium">
                    {category ? `No ${categoryLabel[category].toLowerCase()} right now` : 'Nothing for sale yet'}
                  </p>
                  <p className="max-w-xs text-sm text-pretty text-muted-foreground">
                    New listings appear here as soon as sellers publish them.
                  </p>
                  {category && (
                    <Button variant="outline" className="mt-2" onClick={() => update({ category: ALL })}>
                      Show everything
                    </Button>
                  )}
                </Card>
              </Reveal>
            ) : data ? (
              <RevealGroup
                as="ul"
                className="grid gap-4 transition-opacity duration-150 sm:grid-cols-2 lg:grid-cols-3 data-[stale=true]:opacity-60"
                data-stale={listings.isPlaceholderData}
                onAnimationComplete={() => setRevealed(true)}
              >
                {data.items.map((listing) => (
                  <Reveal as="li" key={listing.id} initial={revealed ? false : undefined}>
                    <ListingCard listing={listing} />
                  </Reveal>
                ))}
              </RevealGroup>
            ) : null}

            {data && totalPages > 1 && (
              <Reveal as="nav" blur={false} className="flex items-center justify-between gap-4" aria-label="Pages">
                <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => update({ page: page - 1 })}>
                  <ChevronLeftIcon />
                  Previous
                </Button>
                <p className="tabular text-sm text-muted-foreground">
                  Page {page} of {totalPages}
                </p>
                <Button variant="outline" size="sm" disabled={page >= totalPages} onClick={() => update({ page: page + 1 })}>
                  Next
                  <ChevronRightIcon />
                </Button>
              </Reveal>
            )}
          </ContentSwap>
        </TabsContent>
      </Tabs>
    </PageTransition>
  )
}
