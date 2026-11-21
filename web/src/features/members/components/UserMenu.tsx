import { CalendarClockIcon, FilePenLineIcon, LogOutIcon } from 'lucide-react'
import { Link, useLocation, useNavigate } from 'react-router'

import { useSession } from '../hooks/use-session'
import { Button } from '@/shared/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/shared/ui/dropdown-menu'
import { Skeleton } from '@/shared/ui/skeleton'

function initials(name: string) {
  return name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]!.toUpperCase())
    .join('')
}

export function UserMenu() {
  const { isAuthenticated, member, isLoadingMember, signOut } = useSession()
  const location = useLocation()
  const navigate = useNavigate()

  if (!isAuthenticated) {
    if (location.pathname === '/login') return null
    const redirect = encodeURIComponent(location.pathname + location.search)
    return (
      <Button asChild size="sm">
        <Link to={`/login?redirect=${redirect}`}>Sign in</Link>
      </Button>
    )
  }

  if (isLoadingMember || !member) {
    return (
      <div className="flex items-center gap-2" aria-label="Loading your account">
        <Skeleton className="size-8 rounded-full" />
        <Skeleton className="hidden h-4 w-24 sm:block" />
      </div>
    )
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="sm" className="gap-2 pl-1.5" aria-label={`Account menu for ${member.displayName}`}>
          {/* Avatar: a circle, so no squircle. */}
          <span
            aria-hidden
            className="grid size-6 place-items-center rounded-full bg-secondary text-[0.6875rem] font-semibold text-secondary-foreground"
          >
            {initials(member.displayName)}
          </span>
          <span className="hidden max-w-40 truncate sm:inline">{member.displayName}</span>
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-60">
        <DropdownMenuLabel className="font-normal">
          <span className="block truncate font-medium">{member.displayName}</span>
          <span className="block truncate text-xs text-muted-foreground">{member.email}</span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild>
          <Link to="/reservations">
            <CalendarClockIcon />
            My reservations
          </Link>
        </DropdownMenuItem>
        <DropdownMenuItem asChild>
          <Link to="/drafts">
            <FilePenLineIcon />
            My drafts
          </Link>
        </DropdownMenuItem>
        <DropdownMenuItem
          onSelect={() => {
            // Navigate first so a protected page sees itself as leaving (useIsCurrentPage) when the
            // token disappears, instead of redirecting to /login.
            navigate('/listings')
            signOut()
          }}
        >
          <LogOutIcon />
          Log out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
