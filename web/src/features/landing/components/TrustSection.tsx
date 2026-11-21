import { Clock3Icon, MailCheckIcon, MapPinnedIcon } from 'lucide-react'

import studentUrl from '../assets/student.svg'
import { Reveal, RevealGroup } from '@/shared/ui/reveal'

const points = [
  {
    Icon: MapPinnedIcon,
    title: 'Meet in public campus spots',
    body: 'Libraries, cafeterias and lobbies are busy and well lit. Check the item before you pay.',
  },
  {
    Icon: MailCheckIcon,
    title: 'Sign up with your campus email',
    body: 'Using your university address tells buyers and sellers they’re dealing with another student.',
  },
  {
    Icon: Clock3Icon,
    title: 'Reservations hold for 48 hours',
    body: 'Time to arrange a meetup without someone else taking it. Each buyer can hold up to three at once.',
  },
]

export function TrustSection() {
  return (
    <RevealGroup
      as="section"
      inView
      aria-labelledby="trust-title"
      className="mx-auto grid max-w-6xl items-center gap-10 px-4 py-16 sm:px-6 sm:py-20 lg:grid-cols-[0.8fr_1fr] lg:gap-16"
    >
      <Reveal className="order-last mx-auto w-full max-w-sm lg:order-first">
        <div className="squircle overflow-hidden rounded-xl border shadow-md">
          <img
            src={studentUrl}
            alt="A student holding a tablet"
            width={869}
            height={1086}
            loading="lazy"
            decoding="async"
            className="aspect-[4/5] w-full object-cover dark:brightness-90"
          />
        </div>
      </Reveal>

      <div className="flex flex-col gap-8">
        <Reveal className="flex flex-col gap-2">
          <h2 id="trust-title" className="font-display text-3xl sm:text-4xl">
            Made for meeting up on campus
          </h2>
          <p className="max-w-md text-pretty text-muted-foreground">
            No shipping, no strangers from across the country. Just students handing things on.
          </p>
        </Reveal>
        <ul className="flex flex-col gap-6">
          {points.map(({ Icon, title, body }) => (
            <Reveal as="li" key={title} className="flex gap-4">
              <span className="squircle grid size-10 shrink-0 place-items-center rounded-lg bg-secondary/15 text-secondary dark:text-foreground">
                <Icon className="size-5" aria-hidden />
              </span>
              <div className="flex flex-col gap-1">
                <h3 className="font-semibold">{title}</h3>
                <p className="max-w-md text-pretty text-muted-foreground">{body}</p>
              </div>
            </Reveal>
          ))}
        </ul>
      </div>
    </RevealGroup>
  )
}
