export const colorGroups: { title: string; note: string; tokens: string[] }[] = [
  { title: 'Surfaces', note: 'Page, cards and popovers, each with its text colour. Band: tinted sections behind wave dividers.', tokens: ['background', 'foreground', 'card', 'card-foreground', 'popover', 'popover-foreground', 'band'] },
  { title: 'Actions', note: 'Primary for the main action on a screen, secondary for supporting ones.', tokens: ['primary', 'primary-foreground', 'secondary', 'secondary-foreground', 'accent', 'accent-foreground'] },
  { title: 'Quiet and feedback', note: 'Muted for de-emphasised text and fills, destructive for irreversible actions and errors.', tokens: ['muted', 'muted-foreground', 'destructive', 'destructive-foreground'] },
  { title: 'Lines', note: 'Borders, input outlines and the focus ring.', tokens: ['border', 'input', 'ring'] },
  { title: 'Charts', note: 'Categorical series, in order.', tokens: ['chart-1', 'chart-2', 'chart-3', 'chart-4', 'chart-5'] },
  { title: 'Sidebar', note: 'Reserved for a future navigation rail.', tokens: ['sidebar', 'sidebar-foreground', 'sidebar-primary', 'sidebar-primary-foreground', 'sidebar-accent', 'sidebar-accent-foreground', 'sidebar-border', 'sidebar-ring'] },
]

export const typeScale: { name: string; className: string; sample: string; use: string }[] = [
  { name: 'Display', className: 'font-display text-5xl', sample: 'What’s for sale', use: 'One per page, landing headings' },
  { name: 'Heading 1', className: 'font-display text-4xl', sample: 'My reservations', use: 'Page titles' },
  { name: 'Heading 2', className: 'font-display text-2xl', sample: 'Sign in', use: 'Card and dialog titles' },
  { name: 'Heading 3', className: 'text-lg font-semibold', sample: 'Calculus I, 3rd edition', use: 'Section and item titles' },
  { name: 'Price', className: 'tabular font-display text-[2rem] leading-none', sample: '1,500', use: 'Prices, with tabular figures' },
  { name: 'Body', className: 'text-base', sample: 'Barely used, no notes inside. Pick up near the library.', use: 'Running text' },
  { name: 'Small', className: 'text-sm', sample: 'Good condition', use: 'Labels, buttons, metadata' },
  { name: 'Muted', className: 'text-sm text-muted-foreground', sample: 'Held until 21 Nov, 14:00', use: 'Secondary information' },
  { name: 'Caption', className: 'text-xs text-muted-foreground', sample: 'At least 8 characters.', use: 'Hints under fields' },
  { name: 'Mono', className: 'font-mono text-sm', sample: 'ana.pop@campus.ro', use: 'Codes, emails in help text' },
]

export const radii = ['rounded-sm', 'rounded-md', 'rounded-lg', 'rounded-xl'] as const
export const shadows = ['shadow-2xs', 'shadow-xs', 'shadow-sm', 'shadow', 'shadow-md', 'shadow-lg', 'shadow-xl', 'shadow-2xl'] as const

export type ButtonVariant = 'default' | 'secondary' | 'outline' | 'ghost' | 'destructive' | 'link' | 'toolbar' | 'overlay' | 'inverse'
export const buttonVariantsList: ButtonVariant[] = ['default', 'secondary', 'outline', 'ghost', 'destructive', 'link', 'toolbar', 'overlay', 'inverse']

/** Static stand-ins for pseudo-class states, so every state is visible at once. */
export const simulatedHover: Record<ButtonVariant, string> = {
  default: 'bg-primary/90',
  secondary: 'bg-secondary/80',
  outline: 'bg-accent text-accent-foreground',
  ghost: 'bg-accent text-accent-foreground',
  destructive: 'bg-destructive/90',
  link: 'underline',
  toolbar: 'bg-background/60',
  overlay: 'bg-background',
  inverse: 'bg-primary-foreground/90',
}
export const simulatedFocus = 'border-ring ring-[3px] ring-ring/50'
export const simulatedPress = 'scale-[0.97]'
