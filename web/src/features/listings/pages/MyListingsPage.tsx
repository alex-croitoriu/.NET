import { PlusIcon, RotateCwIcon } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'

import { listingsIn, type MyListingsTab, myListingsTabs, openingTab } from '../components/my-listings-tabs'
import { MyListingRow, MyListingRowSkeleton } from '../components/MyListingRow'
import { useSession } from '@/features/members'
import { useGetMyListings } from '@/shared/api/generated/members/members'
import type { MyListingItem } from '@/shared/api/generated/model'
import { Button } from '@/shared/ui/button'
import { EmptyState } from '@/shared/ui/empty-state'
import { ContentSwap, PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/shared/ui/tabs'

/**
 * Everything the signed-in member has put up for sale, in every status, from GET /v1/members/{id}/listings.
 * Without ?tab= it opens where there's something to do: reserved first (a buyer is waiting), then on sale.
 */
export function MyListingsPage() {
  const { member } = useSession()
  const [params, setParams] = useSearchParams()
  const listings = useGetMyListings(member?.id ?? '', undefined, { query: { enabled: !!member } })
  const items = listings.data?.items
  // Read once when the page opens (render must stay pure), like My reservations.
  const [now] = useState(Date.now)
  // Rows blur in with the page; rows shown after switching tabs (frequent) appear without an entrance.
  const [revealed, setRevealed] = useState(false)
  const current = openingTab(params.get('tab'), items)

  return (
    <PageTransition as="section" className="mx-auto flex w-full max-w-3xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div className="flex flex-col gap-1">
          <h1 className="font-display text-3xl sm:text-4xl">My listings</h1>
          <p className="text-pretty text-muted-foreground">Everything you’ve put up for sale. Only you can see drafts.</p>
        </div>
        <Button asChild variant="outline" className="shrink-0 self-start sm:self-auto">
          <Link to="/listings/new">
            <PlusIcon />
            Sell something
          </Link>
        </Button>
      </Reveal>

      <Tabs value={current.id} onValueChange={(id) => setParams({ tab: id })} className="gap-6">
        {/* Phones: a 2 × 2 grid inside the same bar, all four statuses visible, nothing to scroll. */}
        <Reveal>
          <TabsList wrap aria-label="Filter by status" className="grid-cols-2">
            {myListingsTabs.map((t) => (
              <TabsTrigger key={t.id} value={t.id} className="px-3 pointer-coarse:px-4">
                {t.label}
                {items && <span className="tabular text-muted-foreground">{listingsIn(items, t.status).length}</span>}
              </TabsTrigger>
            ))}
          </TabsList>
        </Reveal>

        <TabsContent value={current.id}>
          <ContentSwap loading={!items && !listings.isError} skeleton={<RowsSkeleton />}>
            {listings.isError && !items ? (
              <Reveal>
                <EmptyState
                  title="Your listings didn’t load"
                  description="Check that the API is running, then try again."
                  actions={
                    <Button variant="outline" loading={listings.isFetching} onClick={() => listings.refetch()}>
                      <RotateCwIcon />
                      Try again
                    </Button>
                  }
                />
              </Reveal>
            ) : (
              <TabRows
                tab={current}
                items={listingsIn(items, current.status)}
                now={now}
                revealed={revealed}
                onRevealed={() => setRevealed(true)}
              />
            )}
          </ContentSwap>
        </TabsContent>
      </Tabs>
    </PageTransition>
  )
}

/** The tab's listings, or what the tab is for when it's empty. */
function TabRows({
  tab,
  items,
  now,
  revealed,
  onRevealed,
}: {
  tab: MyListingsTab
  items: MyListingItem[]
  now: number
  revealed: boolean
  onRevealed: () => void
}) {
  if (items.length === 0) {
    return (
      <Reveal initial={revealed ? false : undefined}>
        <EmptyState
          icon={tab.empty.icon}
          title={tab.empty.title}
          description={tab.empty.body}
          actions={
            (tab.status === 'Draft' || tab.status === 'Active') && (
              <Button asChild variant="outline">
                <Link to="/listings/new">Sell something</Link>
              </Button>
            )
          }
        />
      </Reveal>
    )
  }

  return (
    <RevealGroup as="ul" className="flex flex-col gap-3" onAnimationComplete={onRevealed}>
      {items.map((item) => (
        <Reveal as="li" key={item.id} initial={revealed ? false : undefined}>
          <MyListingRow item={item} now={now} />
        </Reveal>
      ))}
    </RevealGroup>
  )
}

function RowsSkeleton() {
  return (
    <ul className="flex flex-col gap-3" aria-label="Loading your listings">
      {[0, 1, 2].map((i) => (
        <li key={i}>
          <MyListingRowSkeleton />
        </li>
      ))}
    </ul>
  )
}
