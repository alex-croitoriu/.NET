import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { toast } from 'sonner'

import { DEFAULT_CURRENCY, emptyListing, type ListingFormValues, valuesToRequest } from '../components/listing-values'
import { ListingForm } from '../components/ListingForm'
import { PhotoPicker } from '../components/PhotoPicker'
import { usePhotoDrafts } from '../hooks/use-photo-drafts'
import { useRefreshListings } from '../hooks/use-refresh-listings'
import { useCreateListing, usePublishListing } from '@/shared/api/generated/listings/listings'
import { problemMessage } from '@/shared/api/problem'
import { Button } from '@/shared/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card'
import { PageTransition, Reveal } from '@/shared/ui/reveal'

type Intent = 'publish' | 'draft'

export function CreateListingPage() {
  const navigate = useNavigate()
  const refreshListings = useRefreshListings()
  const [error, setError] = useState<string | null>(null)
  // Which button was pressed, so only that one shows the spinner and its "…ing" label.
  const [pending, setPending] = useState<Intent | null>(null)

  const photos = usePhotoDrafts()
  const create = useCreateListing({ mutation: { meta: { errorToast: false } } })
  const publish = usePublishListing({ mutation: { meta: { errorToast: false } } })

  async function onSubmit(values: ListingFormValues, submitted: string) {
    const intent: Intent = submitted === 'draft' ? 'draft' : 'publish'
    setError(null)
    setPending(intent)

    let created: Awaited<ReturnType<typeof create.mutateAsync>> | undefined
    try {
      // The API creates every listing as a draft; publishing makes it visible as available.
      created = await create.mutateAsync({ data: valuesToRequest(values, DEFAULT_CURRENCY) })
      try {
        await photos.save(created.id)
      } catch (err) {
        // The listing exists now (as a draft), so trying again from this page would create a second one.
        // Continue on its edit page, which shows the photos that did upload.
        await refreshListings()
        toast.error(`Saved “${created.title}” as a draft, but a photo couldn’t be uploaded`, {
          description: `${problemMessage(err)} Add it again here, then publish.`,
        })
        navigate(`/listings/${created.id}/edit`)
        return
      }
      if (intent === 'draft') {
        await refreshListings()
        toast.success(`Saved “${created.title}” as a draft`, { description: 'Only you can see it until you publish it.' })
        navigate('/my-listings?tab=drafts')
        return
      }
      await publish.mutateAsync({ id: created.id })
      await refreshListings()
      toast.success(`Published “${created.title}”`)
      navigate(`/listings?category=${values.category}`)
    } catch (err) {
      setPending(null)
      if (created) await refreshListings()
      setError(
        created
          ? `Saved “${created.title}” as a draft, but it couldn’t be published: ${problemMessage(err)} You can publish it from My listings.`
          : problemMessage(err),
      )
    }
  }

  return (
    <PageTransition className="mx-auto flex w-full max-w-xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-1">
        <h1 className="font-display text-3xl sm:text-4xl">Sell something</h1>
        <p className="text-pretty text-muted-foreground">
          Other students can see and reserve it as soon as you publish. Not ready yet? Save it as a draft and finish
          it later.
        </p>
      </Reveal>

      <Reveal>
        <Card>
          <CardHeader>
            <CardTitle className="font-display text-xl">Listing details</CardTitle>
            <CardDescription>Photos first, then be specific: edition, condition, what’s included.</CardDescription>
          </CardHeader>
          <CardContent>
            <ListingForm
              initialValues={emptyListing}
              currency={DEFAULT_CURRENCY}
              error={error}
              autoFocus
              suggestPrice="new"
              onSubmit={onSubmit}
              photos={<PhotoPicker photos={photos} disabled={!!pending} />}
              actions={
                <>
                  {/* First in the DOM so Enter publishes; flex-row-reverse puts it on the right. */}
                  <Button type="submit" name="intent" value="publish" loading={pending === 'publish'} disabled={!!pending}>
                    {pending === 'publish' ? 'Publishing…' : 'Publish listing'}
                  </Button>
                  <Button
                    type="submit"
                    name="intent"
                    value="draft"
                    variant="outline"
                    loading={pending === 'draft'}
                    disabled={!!pending}
                  >
                    {pending === 'draft' ? 'Saving…' : 'Save as draft'}
                  </Button>
                  <Button asChild variant="ghost" className="sm:mr-auto">
                    <Link to="/listings">Cancel</Link>
                  </Button>
                </>
              }
            />
          </CardContent>
        </Card>
      </Reveal>
    </PageTransition>
  )
}
