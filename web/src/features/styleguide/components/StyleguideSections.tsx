import { BookOpenIcon, CopyIcon, LogOutIcon, PackageOpenIcon, PlusIcon, RotateCwIcon, SearchXIcon, Trash2Icon } from 'lucide-react'
import { useState } from 'react'
import { toast } from 'sonner'

import { PhotoPicker, usePhotoDrafts } from '@/features/listings'
import { cn } from '@/shared/lib/utils'
import { Badge } from '@/shared/ui/badge'
import { Button } from '@/shared/ui/button'
import { Card, CardAction, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/shared/ui/card'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/shared/ui/dialog'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/shared/ui/dropdown-menu'
import { EmptyState } from '@/shared/ui/empty-state'
import { Field } from '@/shared/ui/field'
import { Input } from '@/shared/ui/input'
import { Label } from '@/shared/ui/label'
import { PageTransition, Reveal } from '@/shared/ui/reveal'
import { WaveDivider, WaveLayer } from '@/shared/ui/wave'
import { type CarouselPhoto, PhotoCarousel } from '@/shared/ui/photo-carousel'
import { Skeleton } from '@/shared/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/shared/ui/tabs'

import book from '../assets/book.svg'
import computer from '../assets/computer.svg'
import laptop from '../assets/laptop.svg'
import { Section, StateCell } from './Section'
import { Swatch } from './Swatch'
import {
  buttonVariantsList,
  colorGroups,
  radii,
  shadows,
  simulatedFocus,
  simulatedHover,
  simulatedPress,
  typeScale,
} from './tokens'

const samplePhotos: CarouselPhoto[] = [
  { src: laptop, alt: 'Sample photo 1: a laptop' },
  { src: book, alt: 'Sample photo 2: a book' },
  { src: computer, alt: 'Sample photo 3: a computer' },
]

/** The listing form's Photos field, live: pick, drop and remove files (they're only staged here). */
function PhotoPickerDemo({ id }: { id: string }) {
  const photos = usePhotoDrafts()
  return <PhotoPicker photos={photos} id={id} />
}

const supportsSquircle = typeof CSS !== 'undefined' && CSS.supports('corner-shape', 'squircle')

/** Every token, type style, component and state. Rendered once per theme scope by StyleguidePage. */
export function StyleguideSections({ scope }: { scope: 'light' | 'dark' }) {
  const id = (name: string) => `${scope}-${name}`

  return (
    <div className="flex flex-col gap-10">
      <Section title="Colour" description="Use these through Tailwind (bg-primary, text-muted-foreground…). Never raw colours.">
        <div className="flex flex-col gap-6">
          {colorGroups.map((group) => (
            <div key={group.title} className="flex flex-col gap-3">
              <div>
                <p className="text-sm font-medium">{group.title}</p>
                <p className="text-xs text-muted-foreground">{group.note}</p>
              </div>
              <div className="grid grid-cols-1 gap-3 min-[420px]:grid-cols-2 2xl:grid-cols-3">
                {group.tokens.map((token) => (
                  <Swatch key={token} token={token} />
                ))}
              </div>
            </div>
          ))}
        </div>
      </Section>

      <Section title="Type" description="Outfit for headings and prices, Figtree for everything else, DM Mono for codes. Sentence case throughout.">
        <dl className="flex flex-col divide-y">
          {typeScale.map((t) => (
            <div key={t.name} className="flex flex-col gap-1 py-3 first:pt-0">
              <dt className="flex flex-wrap items-baseline justify-between gap-x-3 text-xs text-muted-foreground">
                <span>
                  <span className="font-medium text-foreground">{t.name}</span>, {t.use}
                </span>
                <code className="font-mono">{t.className}</code>
              </dt>
              <dd className={cn('min-w-0 truncate', t.className)}>{t.sample}</dd>
            </div>
          ))}
        </dl>
      </Section>

      <Section
        title="Corners"
        description={`Surfaces use rounded-* plus the squircle utility. ${
          supportsSquircle ? 'This browser draws squircles.' : 'This browser doesn’t support corner-shape yet, so these fall back to round corners.'
        }`}
      >
        <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
          {radii.map((r) => (
            <div key={r} className="flex flex-col gap-2">
              <div className={cn('squircle h-16 border bg-card shadow-xs', r)} />
              <div className={cn('h-16 border border-dashed bg-muted', r)} />
              <code className="font-mono text-[0.6875rem] text-muted-foreground">{r}</code>
            </div>
          ))}
        </div>
        <p className="text-xs text-muted-foreground">Top: with squircle. Bottom (dashed): plain round corner, same step.</p>
        <div className="flex items-center gap-3">
          <span className="grid size-8 place-items-center rounded-full bg-secondary text-xs font-semibold text-secondary-foreground">
            AP
          </span>
          <span className="size-2 rounded-full bg-primary" />
          <span className="text-xs text-muted-foreground">rounded-full stays a circle: never add squircle to avatars or dots.</span>
        </div>
      </Section>

      <Section title="Elevation" description="Shadows are warm in light mode and deep in dark mode.">
        <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
          {shadows.map((s) => (
            <div key={s} className={cn('squircle flex h-16 items-end rounded-lg bg-card p-2', s)}>
              <code className="font-mono text-[0.6875rem] text-muted-foreground">{s}</code>
            </div>
          ))}
        </div>
      </Section>

      <Section
        title="Waves"
        description="Wave dividers replace straight section edges: paint them in the colour of the section they lead into. Wave layers drift slowly behind heroes and bands (static with reduced motion)."
      >
        <div className="squircle overflow-hidden rounded-xl border">
          <div className="relative h-28 overflow-hidden bg-background">
            <WaveLayer className="bottom-0 h-20 text-accent/70" seconds={30} amplitude={36} />
            <WaveLayer className="bottom-0 h-14 text-secondary/15" seconds={24} direction={-1} amplitude={44} />
          </div>
          <WaveDivider className="text-band" />
          <div className="bg-band px-4 py-6 text-sm text-muted-foreground">bg-band section</div>
          <WaveDivider flip className="text-band" />
          <div className="h-6 bg-background" />
        </div>
      </Section>

      <Section
        title="Buttons"
        description="Hover, focus and pressed are shown statically here. Live buttons below them respond for real. On touch screens buttons grow to 44px."
      >
        <div className="@container flex flex-col gap-6">
          {buttonVariantsList.map((variant) => {
            // `inverse` is for primary-coloured surfaces, so its row sits on one (like the landing page's CTA band);
            // `toolbar` sits on the header bar's muted surface.
            const onPrimary = variant === 'inverse'
            // Labels in light text on the coloured panels.
            const onColour = onPrimary || variant === 'overlay'
            return (
              <div
                key={variant}
                className={cn(
                  'grid grid-cols-3 items-end gap-3 @3xl:grid-cols-6',
                  onPrimary && 'squircle -mx-3 rounded-lg bg-primary p-3',
                  variant === 'toolbar' && 'squircle -mx-3 rounded-lg border border-border/70 bg-muted/80 p-3',
                  // `overlay` floats over photos; a secondary panel stands in for one.
                  variant === 'overlay' && 'squircle -mx-3 rounded-lg bg-secondary p-3',
                )}
              >
                <StateCell label={variant} onPrimary={onColour}>
                  <Button variant={variant}>Reserve</Button>
                </StateCell>
                <StateCell label="Hover" onPrimary={onColour}>
                  <Button variant={variant} className={simulatedHover[variant]} tabIndex={-1}>
                    Reserve
                  </Button>
                </StateCell>
                <StateCell label="Focus" onPrimary={onColour}>
                  <Button variant={variant} className={cn(simulatedFocus, onPrimary && 'ring-primary-foreground/50')} tabIndex={-1}>
                    Reserve
                  </Button>
                </StateCell>
                <StateCell label="Pressed" onPrimary={onColour}>
                  <Button variant={variant} className={cn(simulatedHover[variant], simulatedPress)} tabIndex={-1}>
                    Reserve
                  </Button>
                </StateCell>
                <StateCell label="Disabled" onPrimary={onColour}>
                  <Button variant={variant} disabled>
                    Reserve
                  </Button>
                </StateCell>
                <StateCell label="Loading" onPrimary={onColour}>
                  <Button variant={variant} loading>
                    Reserving…
                  </Button>
                </StateCell>
              </div>
            )
          })}
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <Button size="xs">Extra small</Button>
          <Button size="sm">Small</Button>
          <Button>Default</Button>
          <Button size="lg">Large</Button>
          <Button size="icon" aria-label="Add">
            <PlusIcon />
          </Button>
          <Button variant="outline">
            <BookOpenIcon />
            With icon
          </Button>
        </div>
      </Section>

      <Section title="Inputs" description="Labels sit above fields. Errors use aria-invalid so the outline and the screen reader agree. Forms use <Field>; a form with several submit buttons puts the main one first.">
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="flex flex-col gap-2">
            <Label htmlFor={id('in-default')}>Default</Label>
            <Input id={id('in-default')} placeholder="ana.pop@campus.ro" />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor={id('in-filled')}>Filled</Label>
            <Input id={id('in-filled')} defaultValue="Calculus I" />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor={id('in-focus')}>Focus</Label>
            <Input id={id('in-focus')} className={simulatedFocus} defaultValue="Typing…" tabIndex={-1} />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor={id('in-invalid')}>Invalid</Label>
            <Input id={id('in-invalid')} aria-invalid defaultValue="not-an-email" aria-describedby={id('in-invalid-hint')} />
            <p id={id('in-invalid-hint')} className="text-xs text-destructive dark:text-foreground">
              Enter an email like name@campus.ro.
            </p>
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor={id('in-disabled')}>Disabled</Label>
            <Input id={id('in-disabled')} disabled defaultValue="Can’t change this" />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor={id('in-password')}>Password</Label>
            <Input id={id('in-password')} type="password" defaultValue="campus-pass-123" />
          </div>
        </div>
        <div className="grid gap-4 sm:grid-cols-2">
          {/* <Field> from shared/ui/field: label, control, then a hint that an error replaces. */}
          <Field id={id('field-hint')} label="Original price" hint="Optional. What you paid new.">
            <Input id={id('field-hint')} placeholder="120" aria-describedby={`${id('field-hint')}-hint`} />
          </Field>
          <Field id={id('field-error')} label="Price" error="The price must be more than 0.">
            <Input id={id('field-error')} defaultValue="0" aria-invalid aria-describedby={`${id('field-error')}-error`} />
          </Field>
        </div>
        {/* Form footer: primary first in the DOM (Enter submits it), flex-row-reverse puts it on the right. */}
        <div className="flex flex-col gap-3 sm:flex-row-reverse sm:justify-start">
          <Button onClick={() => toast.success('Published “Calculus I”')}>Publish listing</Button>
          <Button variant="outline" onClick={() => toast.success('Saved “Calculus I” as a draft')}>
            Save as draft
          </Button>
          <Button variant="ghost" className="sm:mr-auto">
            Cancel
          </Button>
        </div>
      </Section>

      <Section title="Badges" description="Short statuses. Squircle corners, never pills.">
        <div className="flex flex-wrap gap-2">
          <Badge>Held for you</Badge>
          <Badge variant="secondary">Available</Badge>
          <Badge variant="outline">Reserved</Badge>
          <Badge variant="destructive">Removed</Badge>
        </div>
      </Section>

      <Section title="Cards" description="Static cards never move. Only cards that are clickable as a whole get the interactive lift and press.">
        <div className="grid gap-4 sm:grid-cols-2">
          <Card>
            <CardHeader>
              <CardTitle>Static card</CardTitle>
              <CardDescription>Content container. No hover motion.</CardDescription>
              <CardAction>
                <Badge variant="secondary">Available</Badge>
              </CardAction>
            </CardHeader>
            <CardContent className="text-sm">Barely used, no notes inside.</CardContent>
            <CardFooter className="justify-end">
              <Button size="sm">Reserve</Button>
            </CardFooter>
          </Card>
          <Card
            interactive
            tabIndex={0}
            role="button"
            className="outline-none"
            onClick={() => toast('Card clicked')}
            onKeyDown={(e) => {
              if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault()
                toast('Card clicked')
              }
            }}
          >
            <CardHeader>
              <CardTitle>Interactive card</CardTitle>
              <CardDescription>Hover to lift (mouse only), press to shrink, tab to focus.</CardDescription>
            </CardHeader>
            <CardContent className="text-sm text-muted-foreground">Uses liftAndPress from shared/lib/motion.</CardContent>
          </Card>
          <Card interactive className="relative gap-3 px-5 py-5 sm:col-span-2">
            <p className="text-sm text-muted-foreground">Textbook</p>
            <h4 className="font-semibold">
              {/* The title's link covers the card, so the whole card opens the page with one tab stop. */}
              <a
                href="#cards"
                onClick={(e) => {
                  e.preventDefault()
                  toast('Opens the listing')
                }}
                className="outline-none after:absolute after:inset-0 after:content-['']"
              >
                Card that opens a page and has its own action
              </a>
            </h4>
            <p className="text-sm text-muted-foreground">
              Stretched link on the title (after:inset-0); the button sits above it with relative z-10. Used by ListingCard.
            </p>
            <div className="relative z-10 self-end">
              <Button size="sm" onClick={() => toast.success('Reserved')}>
                Reserve
              </Button>
            </div>
          </Card>
        </div>
      </Section>

      <Section
        title="Photos"
        description="PhotoCarousel: swipe on touch, arrows on hover or keyboard focus (cards), or always (a listing's page, with counter and thumbnails). Dots show the position. The listing form's PhotoPicker stages photos: drop or pick files, remove them; the first is the cover."
      >
        <div className="grid gap-6 sm:grid-cols-2">
          <PhotoCarousel photos={samplePhotos} label="Card photos" />
          <PhotoCarousel photos={samplePhotos} label="Listing page photos" controls="always" counter thumbnails />
        </div>
        {/* One per theme column, each with its own id so the labels stay unique on the page. */}
        <PhotoPickerDemo id={id('photos')} />
      </Section>

      <Section title="Tabs">
        <Tabs defaultValue="all">
          <TabsList>
            <TabsTrigger value="all">Everything</TabsTrigger>
            <TabsTrigger value="books">Textbooks</TabsTrigger>
            <TabsTrigger value="laptops">Laptops</TabsTrigger>
            <TabsTrigger value="off" disabled>
              Disabled
            </TabsTrigger>
          </TabsList>
          <TabsContent value="all" className="pt-2 text-sm text-muted-foreground">
            All categories.
          </TabsContent>
          <TabsContent value="books" className="pt-2 text-sm text-muted-foreground">
            Only textbooks.
          </TabsContent>
          <TabsContent value="laptops" className="pt-2 text-sm text-muted-foreground">
            Only laptops.
          </TabsContent>
        </Tabs>
      </Section>

      <Section
        title="Overlays and toasts"
        description="Dialogs, menus and toasts render at the page root, so they follow the app theme rather than this column."
      >
        <div className="flex flex-wrap gap-3">
          <Dialog>
            <DialogTrigger asChild>
              <Button variant="outline">Open dialog</Button>
            </DialogTrigger>
            <DialogContent>
              <DialogHeader>
                <DialogTitle className="font-display text-2xl">Delete listing?</DialogTitle>
                <DialogDescription>“Calculus I” will be removed for everyone. This can’t be undone.</DialogDescription>
              </DialogHeader>
              <DialogFooter>
                <DialogClose asChild>
                  <Button variant="outline">Keep listing</Button>
                </DialogClose>
                <DialogClose asChild>
                  <Button variant="destructive" onClick={() => toast.success('Listing deleted')}>
                    <Trash2Icon />
                    Delete listing
                  </Button>
                </DialogClose>
              </DialogFooter>
            </DialogContent>
          </Dialog>

          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button variant="outline">Open menu</Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" className="w-52">
              <DropdownMenuLabel>Calculus I</DropdownMenuLabel>
              <DropdownMenuSeparator />
              <DropdownMenuItem>
                <CopyIcon />
                Copy link
              </DropdownMenuItem>
              <DropdownMenuItem disabled>
                <BookOpenIcon />
                Disabled item
              </DropdownMenuItem>
              <DropdownMenuItem variant="destructive">
                <LogOutIcon />
                Destructive item
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>

          <Button variant="secondary" onClick={() => toast.success('Reserved “Calculus I”', { description: 'Held for you until 22 Nov, 14:00.' })}>
            Success toast
          </Button>
          <Button variant="secondary" onClick={() => toast.error('This listing is already reserved.')}>
            Error toast
          </Button>
          <Button
            variant="secondary"
            onClick={() =>
              toast.promise(new Promise((resolve) => setTimeout(resolve, 1200)), {
                loading: 'Reserving…',
                success: 'Reserved',
                error: 'Couldn’t reserve',
              })
            }
          >
            Loading toast
          </Button>
        </div>
      </Section>

      <Section title="Loading" description="Skeletons match the shape of the content they stand in for.">
        <Card className="gap-0 px-5 py-5">
          <div className="flex justify-between">
            <Skeleton className="h-4 w-20" />
            <Skeleton className="h-5 w-16" />
          </div>
          <Skeleton className="mt-3 h-5 w-3/4" />
          <Skeleton className="mt-2 h-4 w-24" />
          <div className="mt-6 flex items-end justify-between">
            <Skeleton className="h-8 w-28" />
            <Skeleton className="h-8 w-20" />
          </div>
        </Card>
      </Section>

      <Section
        title="Empty states"
        description={'<EmptyState> stands in for content that isn’t there: an empty list, no results, a listing that is missing or didn’t load. Say what happened, then offer the next step. Error cards skip the icon; a missing page’s card uses titleAs="h1".'}
      >
        <div className="grid gap-4 lg:grid-cols-3">
          <EmptyState
            icon={PackageOpenIcon}
            title="Nothing for sale yet"
            description="New listings appear here as soon as sellers publish them."
            actions={
              <Button variant="outline" onClick={() => toast('Opens Sell something')}>
                Sell something
              </Button>
            }
          />
          <EmptyState
            icon={SearchXIcon}
            title="Nothing matches “calculus” in laptops"
            description="Check the spelling, or try fewer or shorter words."
            actions={
              <>
                <Button variant="outline" onClick={() => toast('Searches all categories')}>
                  Search all categories
                </Button>
                <Button variant="ghost" onClick={() => toast('Clears the search')}>
                  Clear search
                </Button>
              </>
            }
          />
          <EmptyState
            title="Listings didn’t load"
            description="Check that the API is running, then try again."
            actions={
              <Button variant="outline" onClick={() => toast('Tries again')}>
                <RotateCwIcon />
                Try again
              </Button>
            }
          />
        </div>
      </Section>

      <MotionSection />
    </div>
  )
}

function MotionSection() {
  const [run, setRun] = useState(0)
  return (
    <Section
      title="Motion"
      description="blurIn cards inside a staggerChildren container (~60ms apart). With reduced motion turned on, only the fade remains: no blur, movement or scale."
    >
      <div className="flex flex-col gap-4">
        {/* Keyed so "Replay" remounts it: PageTransition is the container that runs its own entrance. */}
        <PageTransition as="ul" key={run} className="grid grid-cols-3 gap-3">
          {['blurIn', 'staggerChildren', 'pageFrame', 'snappy', 'gentle', 'pressShrink'].map((name) => (
            <Reveal
              as="li"
              key={name}
              className="squircle rounded-lg border bg-card px-3 py-4 text-center font-mono text-xs shadow-xs"
            >
              {name}
            </Reveal>
          ))}
        </PageTransition>
        <Button variant="outline" className="self-start" onClick={() => setRun((n) => n + 1)}>
          Replay entrance
        </Button>
      </div>
    </Section>
  )
}
