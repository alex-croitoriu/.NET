import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { describe, expect, it, vi } from 'vitest'

import { type CarouselPhoto, PhotoCarousel } from './photo-carousel'

const photos: CarouselPhoto[] = [
  { src: '/a.jpg', alt: 'Front' },
  { src: '/b.jpg', alt: 'Back' },
  { src: '/c.jpg', alt: 'Charger' },
]
const WIDTH = 400

function renderCarousel(props: Partial<Parameters<typeof PhotoCarousel>[0]> = {}) {
  const router = createMemoryRouter([
    { path: '/', element: <PhotoCarousel photos={photos} label="Photos of the laptop" {...props} /> },
  ])
  render(<RouterProvider router={router} />)
  return { user: userEvent.setup() }
}

/** The scrolling strip that holds the slides. jsdom doesn't lay out, so give it a width and scroll it by hand. */
function strip() {
  const el = screen.getByRole('group', { name: '1 of 3' }).parentElement!
  Object.defineProperty(el, 'clientWidth', { configurable: true, value: WIDTH })
  return el
}

function scrollToPhoto(el: HTMLElement, index: number) {
  Object.defineProperty(el, 'scrollLeft', { configurable: true, value: index * WIDTH })
  fireEvent.scroll(el)
}

describe('PhotoCarousel', () => {
  it('is a labelled carousel with one slide per photo', () => {
    renderCarousel()

    expect(screen.getByRole('group', { name: 'Photos of the laptop' })).toHaveAttribute('aria-roledescription', 'carousel')
    expect(screen.getByRole('group', { name: '2 of 3' })).toHaveAttribute('aria-roledescription', 'slide')
    expect(screen.getAllByRole('img').map((img) => img.getAttribute('alt'))).toEqual(['Front', 'Back', 'Charger'])
  })

  it('loads the first photo eagerly only when it has priority', () => {
    renderCarousel({ priority: true })
    const [first, second] = screen.getAllByRole('img')
    expect(first).toHaveAttribute('loading', 'eager')
    expect(first).toHaveAttribute('fetchpriority', 'high')
    expect(second).toHaveAttribute('loading', 'lazy')
  })

  it('starts on the first photo, with Previous disabled', () => {
    renderCarousel()

    expect(screen.getByRole('button', { name: 'Previous photo' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Next photo' })).toBeEnabled()
    expect(screen.getByText('Photo 1 of 3')).toBeInTheDocument()
  })

  it('Next scrolls the strip one photo along', async () => {
    const scrollTo = vi.spyOn(Element.prototype, 'scrollTo')
    const { user } = renderCarousel()
    strip()

    await user.click(screen.getByRole('button', { name: 'Next photo' }))

    expect(scrollTo).toHaveBeenCalledWith({ left: WIDTH, behavior: 'smooth' })
  })

  it('follows the strip as it scrolls, and disables Next on the last photo', () => {
    renderCarousel()
    const el = strip()

    scrollToPhoto(el, 2)

    expect(screen.getByText('Photo 3 of 3')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Next photo' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Previous photo' })).toBeEnabled()
  })

  it('arrow keys move from anything focused inside, without going past the ends', async () => {
    const scrollTo = vi.spyOn(Element.prototype, 'scrollTo')
    const { user } = renderCarousel()
    const el = strip()
    scrollToPhoto(el, 2)

    screen.getByRole('button', { name: 'Previous photo' }).focus()
    await user.keyboard('{ArrowLeft}')
    expect(scrollTo).toHaveBeenLastCalledWith({ left: WIDTH, behavior: 'smooth' })

    await user.keyboard('{ArrowRight}')
    expect(scrollTo).toHaveBeenLastCalledWith({ left: 2 * WIDTH, behavior: 'smooth' })
  })

  it('shows a visible counter instead of the screen-reader text when asked', () => {
    renderCarousel({ counter: true })

    expect(screen.getByText('1 / 3')).toBeInTheDocument()
    expect(screen.queryByText('Photo 1 of 3')).not.toBeInTheDocument()
  })

  it('thumbnails jump to their photo and mark the current one', async () => {
    const scrollTo = vi.spyOn(Element.prototype, 'scrollTo')
    const { user } = renderCarousel({ thumbnails: true })
    strip()

    expect(screen.getByRole('button', { name: 'Show photo 1' })).toHaveAttribute('aria-current', 'true')
    await user.click(screen.getByRole('button', { name: 'Show photo 3' }))

    expect(scrollTo).toHaveBeenCalledWith({ left: 2 * WIDTH, behavior: 'smooth' })
  })

  it('a single photo has no arrows, position or thumbnails', () => {
    renderCarousel({ photos: photos.slice(0, 1), thumbnails: true, counter: true })

    expect(screen.queryByRole('button')).not.toBeInTheDocument()
    expect(screen.queryByText('1 / 1')).not.toBeInTheDocument()
  })

  it('with a link, a tap on any photo opens it (hidden from assistive tech: the card’s title is the link)', () => {
    renderCarousel({ link: '/listings/l-1' })

    const slide = screen.getByRole('group', { name: '1 of 3' })
    const link = slide.querySelector('a')!
    expect(link).toHaveAttribute('href', '/listings/l-1')
    expect(link).toHaveAttribute('aria-hidden', 'true')
    expect(link).toHaveAttribute('tabindex', '-1')
  })
})
