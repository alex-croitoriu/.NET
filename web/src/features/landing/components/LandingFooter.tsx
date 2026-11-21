import { Link } from 'react-router'

const links = [
  { to: '/listings', label: 'Listings' },
  { to: '/listings/new', label: 'Sell something' },
  { to: '/login', label: 'Sign in' },
  { to: '/styleguide', label: 'Styleguide' },
]

export function LandingFooter() {
  return (
    <footer className="border-t">
      <div className="mx-auto flex max-w-6xl flex-col gap-6 px-4 py-10 sm:flex-row sm:items-center sm:justify-between sm:px-6">
        <div className="flex flex-col gap-1">
          <span className="font-display text-xl">CampusMarket</span>
          <span className="text-sm text-muted-foreground">Second-hand, between students.</span>
        </div>
        <nav aria-label="Footer">
          <ul className="flex flex-wrap gap-x-1 gap-y-1">
            {links.map(({ to, label }) => (
              <li key={to}>
                <Link
                  to={to}
                  className="squircle inline-flex h-9 items-center rounded-md px-3 text-sm text-muted-foreground transition-colors duration-150 ease-out outline-none hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 active:bg-accent pointer-coarse:h-11"
                >
                  {label}
                </Link>
              </li>
            ))}
          </ul>
        </nav>
      </div>
      <p className="mx-auto max-w-6xl px-4 pb-8 text-xs text-muted-foreground sm:px-6">© 2026 CampusMarket</p>
    </footer>
  )
}
