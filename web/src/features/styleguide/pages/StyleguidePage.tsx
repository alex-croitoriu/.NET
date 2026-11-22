import { StyleguideSections } from '../components/StyleguideSections'
import { cn } from '@/shared/lib/utils'
import { PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'

const scopes = [
  { scope: 'light', title: 'Light' },
  { scope: 'dark', title: 'Dark' },
] as const

/**
 * Both themes at once: each column re-scopes the tokens with `.light` / `.dark` (see the custom
 * dark variant in src/index.css), independent of the app's own theme.
 */
export function StyleguidePage() {
  return (
    <PageTransition as="section" className="flex flex-col gap-8">
      <Reveal as="header" className="flex flex-col gap-2">
        <h1 className="font-display text-4xl sm:text-5xl">Styleguide</h1>
        <p className="max-w-prose text-pretty text-muted-foreground">
          Every token, type style, component and state, in both themes. If something isn’t here, add it here first and
          then use it.
        </p>
      </Reveal>

      <RevealGroup className="grid gap-6 xl:grid-cols-2">
        {scopes.map(({ scope, title }) => (
          // Each pane is thousands of pixels tall: fade only, no blur (see motion.ts performance rules).
          <Reveal
            key={scope}
            blur={false}
            className={cn(scope, 'squircle min-w-0 rounded-xl border bg-background p-5 text-foreground sm:p-8')}
          >
            <p className="mb-8 text-sm font-medium text-muted-foreground">{title} theme</p>
            <StyleguideSections scope={scope} />
          </Reveal>
        ))}
      </RevealGroup>
    </PageTransition>
  )
}
