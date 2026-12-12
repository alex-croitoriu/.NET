import type { UseQueryResult } from '@tanstack/react-query'
import { ChevronLeftIcon, ChevronRightIcon, PackageOpenIcon, PlusIcon, RotateCwIcon, SearchXIcon } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'

import { ListingCard, ListingCardSkeleton } from '../components/ListingCard'
import { categoryLabel } from '../components/labels'
import { ListingSearch } from '../components/ListingSearch'
import { ALL_CATEGORIES, type FilterChange, LISTINGS_PAGE_SIZE, useListingFilters } from '../hooks/use-listing-filters'
import { useGetListings } from '@/shared/api/generated/listings/listings'
import { type GetListingsResponse, ListingCategory } from '@/shared/api/generated/model'
import { Button } from '@/shared/ui/button'
import { EmptyState } from '@/shared/ui/empty-state'
import { ContentSwap, PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/shared/ui/tabs'

const categories = Object.values(ListingCategory)

/** " in laptops" after a search or empty-state sentence, or nothing for everything. */
const inCategory = (category: ListingCategory | undefined) =>
  category ? ` in ${categoryLabel[category].toLowerCase()}` : ''

/** Which of the results' states to show, in priority order. */
function resultsView(data: GetListingsResponse | undefined, isError: boolean, query: string): 'error' | 'none' | 'grid' | 'no-match' | 'empty' {
  if (!data) return isError ? 'error' : 'none'
  if (data.items.length > 0) return 'grid'
  return query ? 'no-match' : 'empty'
}

/** Browse what's for sale: search (?q=), a category tab (?category=) and pages (?page=), all in the URL. */
export function ListingsPage() {
  const { query, category, page, update } = useListingFilters()

  // No status filter: the API decides what's public (Active, Reserved and Sold; never a draft, not even
  // the seller's own). Cards show each listing's status, and only available ones can be reserved.
  const listings = useGetListings(
    { search: query || undefined, category, page, pageSize: LISTINGS_PAGE_SIZE },
    { query: { placeholderData: (previous) => previous } },
  )
  const data = listings.data
  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / LISTINGS_PAGE_SIZE)) : 1
  // Cards blur in with the page's first reveal. Cards that arrive later (switching category or page,
  // tens of times a session) appear without an entrance, so filtering stays instant. Kept here, not in
  // the grid, so it survives the grid being swapped for an empty state and back.
  const [revealed, setRevealed] = useState(false)

  return (
    <PageTransition as="section" className="flex flex-col gap-8">
      <ListingsHeader />

      <Reveal className="flex flex-col gap-2">
        <ListingSearch
          value={query}
          onSearch={(q) => update({ q })}
          searching={listings.isFetching && listings.isPlaceholderData}
        />
        {/* Only for this search's own results (not the previous ones kept on screen while it loads), and
            only when there are some: with none, the card below says so. */}
        {query && data && !listings.isPlaceholderData && data.totalCount > 0 && (
          <SearchSummary count={data.totalCount} query={query} category={category} />
        )}
      </Reveal>

      <Tabs value={category ?? ALL_CATEGORIES} onValueChange={(value) => update({ category: value })} className="gap-6">
        <Reveal>
          <CategoryTabs />
        </Reveal>

        <TabsContent value={category ?? ALL_CATEGORIES}>
          <ContentSwap loading={listings.isPending} className="flex flex-col gap-6" skeleton={<GridSkeleton />}>
            <ListingsResults
              listings={listings}
              query={query}
              category={category}
              onChange={update}
              revealed={revealed}
              onRevealed={() => setRevealed(true)}
            />

            {data && totalPages > 1 && (
              <Pagination page={page} totalPages={totalPages} onPage={(next) => update({ page: next })} />
            )}
          </ContentSwap>
        </TabsContent>
      </Tabs>
    </PageTransition>
  )
}

/** The cards, or the card that says why there are none. */
function ListingsResults({
  listings,
  query,
  category,
  onChange,
  revealed,
  onRevealed,
}: {
  listings: UseQueryResult<GetListingsResponse, unknown>
  query: string
  category: ListingCategory | undefined
  onChange: (change: FilterChange) => void
  /** The first entrance ran: cards shown after it appear without one. */
  revealed: boolean
  onRevealed: () => void
}) {
  const data = listings.data
  switch (resultsView(data, listings.isError, query)) {
    case 'error':
      return <LoadError retrying={listings.isFetching} onRetry={() => listings.refetch()} />
    case 'no-match':
      return <NoMatches query={query} category={category} onChange={onChange} />
    case 'empty':
      return <NothingForSale category={category} onChange={onChange} />
    case 'grid':
      return (
        <RevealGroup
          as="ul"
          className="grid gap-4 transition-opacity duration-150 sm:grid-cols-2 lg:grid-cols-3 data-[stale=true]:opacity-60"
          data-stale={listings.isPlaceholderData}
          onAnimationComplete={onRevealed}
        >
          {data?.items.map((listing) => (
            <Reveal as="li" key={listing.id} initial={revealed ? false : undefined}>
              <ListingCard listing={listing} />
            </Reveal>
          ))}
        </RevealGroup>
      )
    case 'none':
      return null
  }
}

function ListingsHeader() {
  return (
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
  )
}

function SearchSummary({ count, query, category }: { count: number; query: string; category: ListingCategory | undefined }) {
  return (
    <p className="text-sm text-muted-foreground" aria-live="polite">
      {count} {count === 1 ? 'listing matches' : 'listings match'} “{query}”{inCategory(category)}.
    </p>
  )
}

/** Phones: two columns of categories inside the same bar, all visible, nothing to scroll. */
function CategoryTabs() {
  return (
    <TabsList wrap aria-label="Filter by category" className="grid-cols-2">
      <TabsTrigger value={ALL_CATEGORIES} className="px-3 pointer-coarse:px-4">
        Everything
      </TabsTrigger>
      {categories.map((c) => (
        <TabsTrigger key={c} value={c} className="px-3 pointer-coarse:px-4">
          {categoryLabel[c]}
        </TabsTrigger>
      ))}
    </TabsList>
  )
}

function GridSkeleton() {
  return (
    <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" aria-label="Loading listings">
      {Array.from({ length: 6 }, (_, i) => (
        <li key={i}>
          <ListingCardSkeleton />
        </li>
      ))}
    </ul>
  )
}

function LoadError({ retrying, onRetry }: { retrying: boolean; onRetry: () => void }) {
  return (
    <Reveal>
      <EmptyState
        title="Listings didn’t load"
        description="Check that the API is running, then try again."
        actions={
          <Button variant="outline" loading={retrying} onClick={onRetry}>
            <RotateCwIcon />
            Try again
          </Button>
        }
      />
    </Reveal>
  )
}

function NoMatches({
  query,
  category,
  onChange,
}: {
  query: string
  category: ListingCategory | undefined
  onChange: (change: FilterChange) => void
}) {
  return (
    <Reveal>
      <EmptyState
        icon={SearchXIcon}
        title={`Nothing matches “${query}”${inCategory(category)}`}
        description="Check the spelling, or try fewer or shorter words. Every word has to appear in the title or description."
        actions={
          <>
            {category && (
              <Button variant="outline" onClick={() => onChange({ category: ALL_CATEGORIES })}>
                Search all categories
              </Button>
            )}
            <Button variant={category ? 'ghost' : 'outline'} onClick={() => onChange({ q: '' })}>
              Clear search
            </Button>
          </>
        }
      />
    </Reveal>
  )
}

function NothingForSale({
  category,
  onChange,
}: {
  category: ListingCategory | undefined
  onChange: (change: FilterChange) => void
}) {
  return (
    <Reveal>
      <EmptyState
        icon={PackageOpenIcon}
        title={category ? `No ${categoryLabel[category].toLowerCase()} right now` : 'Nothing for sale yet'}
        description="New listings appear here as soon as sellers publish them."
        actions={
          category && (
            <Button variant="outline" onClick={() => onChange({ category: ALL_CATEGORIES })}>
              Show everything
            </Button>
          )
        }
      />
    </Reveal>
  )
}

function Pagination({ page, totalPages, onPage }: { page: number; totalPages: number; onPage: (page: number) => void }) {
  return (
    <Reveal as="nav" blur={false} className="flex items-center justify-between gap-4" aria-label="Pages">
      <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => onPage(page - 1)}>
        <ChevronLeftIcon />
        Previous
      </Button>
      <p className="tabular text-sm text-muted-foreground">
        Page {page} of {totalPages}
      </p>
      <Button variant="outline" size="sm" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>
        Next
        <ChevronRightIcon />
      </Button>
    </Reveal>
  )
}
