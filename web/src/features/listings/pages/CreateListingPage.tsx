import { useQueryClient } from '@tanstack/react-query'
import { AnimatePresence, motion } from 'motion/react'
import { type FormEvent, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { toast } from 'sonner'

import { categorySingular, conditionLabel } from '../components/labels'
import {
  getGetListingsQueryKey,
  useCreateListing,
  usePublishListing,
} from '@/shared/api/generated/listings/listings'
import { ItemCondition, ListingCategory } from '@/shared/api/generated/model'
import { problemMessage } from '@/shared/api/problem'
import { fadeUp } from '@/shared/lib/motion'
import { Button } from '@/shared/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card'
import { Input } from '@/shared/ui/input'
import { Label } from '@/shared/ui/label'
import { PageTransition, Reveal } from '@/shared/ui/reveal'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select'
import { Textarea } from '@/shared/ui/textarea'

// Domain/Listings/Listing.cs
const MAX_TITLE = 120
const MAX_DESCRIPTION = 2000
const CURRENCY = 'RON' // Money.DefaultCurrency

export function CreateListingPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [category, setCategory] = useState<ListingCategory>(ListingCategory.Textbook)
  const [condition, setCondition] = useState<ItemCondition>(ItemCondition.Good)
  const [error, setError] = useState<string | null>(null)

  const create = useCreateListing({ mutation: { meta: { errorToast: false } } })
  const publish = usePublishListing({ mutation: { meta: { errorToast: false } } })
  const isPending = create.isPending || publish.isPending

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setError(null)

    let created: Awaited<ReturnType<typeof create.mutateAsync>> | undefined
    try {
      // The API creates listings as drafts; publishing makes them visible as available.
      created = await create.mutateAsync({
        data: {
          title: String(form.get('title')).trim(),
          description: String(form.get('description')).trim() || null,
          category,
          condition,
          price: Number(form.get('price')),
          currency: CURRENCY,
        },
      })
      await publish.mutateAsync({ id: created.id })
      await queryClient.invalidateQueries({ queryKey: getGetListingsQueryKey() })
      toast.success(`Published “${created.title}”`)
      navigate(`/listings?category=${category}`)
    } catch (err) {
      setError(
        created
          ? `Saved “${created.title}” as a draft, but it couldn’t be published: ${problemMessage(err)}`
          : problemMessage(err),
      )
    }
  }

  return (
    <PageTransition className="mx-auto flex w-full max-w-xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-1">
        <h1 className="font-serif text-3xl sm:text-4xl">Sell something</h1>
        <p className="text-pretty text-muted-foreground">
          Other students can see and reserve it as soon as you publish. You meet on campus to hand it over.
        </p>
      </Reveal>

      <Reveal>
        <Card>
          <CardHeader>
            <CardTitle className="font-serif text-xl font-normal">Listing details</CardTitle>
            <CardDescription>Be specific: edition, condition, what’s included.</CardDescription>
          </CardHeader>
          <CardContent>
            <form onSubmit={onSubmit} className="flex flex-col gap-5">
              <AnimatePresence initial={false}>
                {error && (
                  <motion.p
                    key="error"
                    role="alert"
                    variants={fadeUp}
                    initial="hidden"
                    animate="visible"
                    exit="exit"
                    className="squircle rounded-md border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive dark:text-foreground"
                  >
                    {error}
                  </motion.p>
                )}
              </AnimatePresence>

              <div className="flex flex-col gap-2">
                <Label htmlFor="title">Title</Label>
                <Input id="title" name="title" required maxLength={MAX_TITLE} placeholder="Calculus I, 3rd edition" autoFocus />
              </div>

              <div className="flex flex-col gap-2">
                <Label htmlFor="description">Description</Label>
                <Textarea
                  id="description"
                  name="description"
                  maxLength={MAX_DESCRIPTION}
                  rows={4}
                  placeholder="Barely used, no notes inside. Pick up near the library."
                />
              </div>

              <div className="grid gap-5 sm:grid-cols-2">
                <div className="flex flex-col gap-2">
                  <Label htmlFor="category">Category</Label>
                  <Select value={category} onValueChange={(v) => setCategory(v as ListingCategory)}>
                    <SelectTrigger id="category" className="w-full">
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      {Object.values(ListingCategory).map((c) => (
                        <SelectItem key={c} value={c}>
                          {categorySingular[c]}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>
                <div className="flex flex-col gap-2">
                  <Label htmlFor="condition">Condition</Label>
                  <Select value={condition} onValueChange={(v) => setCondition(v as ItemCondition)}>
                    <SelectTrigger id="condition" className="w-full">
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      {Object.values(ItemCondition).map((c) => (
                        <SelectItem key={c} value={c}>
                          {conditionLabel[c]}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>
              </div>

              <div className="flex flex-col gap-2">
                <Label htmlFor="price">Price</Label>
                <div className="relative">
                  <Input
                    id="price"
                    name="price"
                    type="number"
                    inputMode="decimal"
                    min="0.01"
                    step="0.01"
                    required
                    placeholder="45"
                    className="tabular pr-14"
                  />
                  <span className="pointer-events-none absolute inset-y-0 right-3 grid place-items-center text-sm text-muted-foreground">
                    {CURRENCY}
                  </span>
                </div>
              </div>

              <div className="flex flex-col-reverse gap-3 pt-1 sm:flex-row sm:justify-end">
                <Button asChild variant="ghost">
                  <Link to="/listings">Cancel</Link>
                </Button>
                <Button type="submit" loading={isPending}>
                  {isPending ? 'Publishing…' : 'Publish listing'}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </Reveal>
    </PageTransition>
  )
}
