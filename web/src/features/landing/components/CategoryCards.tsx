import { FlaskConicalIcon } from 'lucide-react'
import { Link } from 'react-router'

import bookUrl from '../assets/book.svg'
import laptopUrl from '../assets/laptop.svg'
import objectsUrl from '../assets/objects.svg'
import student2Url from '../assets/student2.svg'
import { categoryLabel } from '@/features/listings'
import type { ListingCategory } from '@/shared/api/generated/model'
import { cn } from '@/shared/lib/utils'
import { Card } from '@/shared/ui/card'
import { Reveal, RevealGroup } from '@/shared/ui/reveal'
import { WaveDivider } from '@/shared/ui/wave'

type CategoryArt = {
  category: ListingCategory
  blurb: string
  /** `position`: where to anchor object-cover when the art isn't centred. */
  image?: { src: string; alt: string; position?: string }
}

// One card per API category (ListingCategory), so every card filters /listings for real.
const categories: CategoryArt[] = [
  { category: 'Textbook', blurb: 'Course books and readers', image: { src: bookUrl, alt: 'An open textbook and reading glasses', position: 'object-left' } },
  { category: 'ProblemSet', blurb: 'Solved exercises and notes', image: { src: student2Url, alt: 'A student working through notes at a laptop' } },
  { category: 'Laptop', blurb: 'Laptops for every budget', image: { src: laptopUrl, alt: 'An open grey laptop' } },
  // TODO(assets): add src/features/landing/assets/lab-equipment.svg; a placeholder is shown until then.
  { category: 'LabEquipment', blurb: 'Kits, coats and calculators' },
  { category: 'Other', blurb: 'Lamps, clocks and the rest', image: { src: objectsUrl, alt: 'A desk lamp, a stack of books and a clock' } },
]

export function CategoryCards() {
  return (
    <section aria-labelledby="categories-title" className="relative">
      <WaveDivider className="text-band" />
      <div className="bg-band">
        <RevealGroup inView className="mx-auto flex max-w-6xl flex-col gap-8 px-4 py-10 sm:px-6 sm:py-14">
          <Reveal className="flex flex-col gap-2">
            <h2 id="categories-title" className="font-display text-3xl sm:text-4xl">
              Browse by category
            </h2>
            <p className="max-w-md text-pretty text-muted-foreground">Jump straight to the shelf you need.</p>
          </Reveal>

          {/* Mobile: one row that scrolls sideways with snap points. From sm: a grid. */}
          <RevealGroup
            as="ul"
            className="-mx-4 flex snap-x snap-mandatory gap-4 overflow-x-auto px-4 pb-2 [scrollbar-width:none] sm:mx-0 sm:grid sm:snap-none sm:grid-cols-3 sm:overflow-visible sm:px-0 sm:pb-0 lg:grid-cols-5"
          >
            {categories.map(({ category, blurb, image }) => (
              <Reveal as="li" key={category} className="w-[72%] shrink-0 snap-start sm:w-auto">
                <Link
                  to={`/listings?category=${category}`}
                  className="squircle block h-full rounded-xl outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"
                >
                  <Card interactive className="h-full gap-0 overflow-hidden p-2">
                    <div className="squircle aspect-[4/3] overflow-hidden rounded-lg bg-muted">
                      {image ? (
                        <img
                          src={image.src}
                          alt={image.alt}
                          width={400}
                          height={300}
                          loading="lazy"
                          decoding="async"
                          className={cn('size-full object-cover dark:brightness-90', image.position)}
                        />
                      ) : (
                        <div className="grid size-full place-items-center text-muted-foreground" data-placeholder>
                          <FlaskConicalIcon className="size-10" aria-hidden />
                        </div>
                      )}
                    </div>
                    <div className="flex flex-col gap-0.5 px-2 pt-3 pb-1.5">
                      <span className="font-medium">{categoryLabel[category]}</span>
                      <span className="text-sm text-muted-foreground">{blurb}</span>
                    </div>
                  </Card>
                </Link>
              </Reveal>
            ))}
          </RevealGroup>
        </RevealGroup>
      </div>
      <WaveDivider flip className="text-band" />
    </section>
  )
}
