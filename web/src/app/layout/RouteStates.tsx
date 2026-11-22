import { isRouteErrorResponse, Link, useRouteError } from 'react-router'

import { Button } from '@/shared/ui/button'
import { PageTransition, Reveal } from '@/shared/ui/reveal'

function Message({ title, body }: { title: string; body: string }) {
  return (
    <PageTransition className="mx-auto flex max-w-md flex-col items-start gap-3 py-16">
      <Reveal as="header" className="flex flex-col gap-3">
        <h1 className="font-display text-4xl">{title}</h1>
        <p className="text-pretty text-muted-foreground">{body}</p>
      </Reveal>
      <Reveal className="mt-2">
        <Button asChild variant="outline">
          <Link to="/listings">Go to listings</Link>
        </Button>
      </Reveal>
    </PageTransition>
  )
}

export function NotFound() {
  return <Message title="Page not found" body="The address may be mistyped, or the page has moved." />
}

export function RouteError() {
  const error = useRouteError()
  if (isRouteErrorResponse(error) && error.status === 404) return <NotFound />
  return <Message title="This page crashed" body="Reload to try again. If it keeps happening, the error is in the browser console." />
}
