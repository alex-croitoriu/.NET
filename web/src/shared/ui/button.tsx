import * as React from "react"
import { cva, type VariantProps } from "class-variance-authority"
import { Loader2Icon } from "lucide-react"
import { motion, type HTMLMotionProps } from "motion/react"
import { Slot } from "radix-ui"

import { pressShrink } from "@/shared/lib/motion"
import { cn } from "@/shared/lib/utils"

const buttonVariants = cva(
  // Hover colours come from Tailwind's `hover:` (only on devices that can hover). Press = pressShrink.
  // Touch: no tap highlight, no double-tap zoom, and 44px targets on coarse pointers (see `size`).
  "squircle inline-flex shrink-0 cursor-pointer touch-manipulation items-center justify-center gap-2 rounded-md text-sm font-medium whitespace-nowrap select-none transition-[color,background-color,border-color,box-shadow,opacity] duration-150 ease-out outline-none focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 aria-busy:cursor-progress aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
  {
    variants: {
      variant: {
        default: "bg-primary text-primary-foreground hover:bg-primary/90 active:bg-primary/85",
        destructive:
          "bg-destructive text-white hover:bg-destructive/90 active:bg-destructive/85 focus-visible:ring-destructive/20 dark:bg-destructive/60 dark:focus-visible:ring-destructive/40",
        outline:
          "border bg-background shadow-xs hover:bg-accent hover:text-accent-foreground active:bg-accent dark:border-input dark:bg-input/30 dark:hover:bg-input/50",
        secondary:
          "bg-secondary text-secondary-foreground hover:bg-secondary/80 active:bg-secondary/75",
        ghost:
          "hover:bg-accent hover:text-accent-foreground active:bg-accent dark:hover:bg-accent/50",
        link: "text-primary underline-offset-4 hover:underline",
        // For a button on the header bar (muted, frosted): hover lightens, like the bar's tabs.
        toolbar:
          "text-foreground hover:bg-background/60 active:bg-background/70 dark:hover:bg-input/30 dark:active:bg-input/40",
        // For a button floating over a photo (carousel arrows): a frosted chip that stays readable on any image.
        overlay:
          "bg-background/85 text-foreground shadow-sm backdrop-blur-sm hover:bg-background active:bg-background/95",
        // For a button on a primary-coloured surface (the landing page's CTA band): the colours swap.
        inverse:
          "bg-primary-foreground text-primary hover:bg-primary-foreground/90 active:bg-primary-foreground/85 focus-visible:ring-primary-foreground/50",
      },
      size: {
        default: "h-9 px-4 py-2 has-[>svg]:px-3 pointer-coarse:h-11",
        xs: "h-6 gap-1 rounded-md px-2 text-xs has-[>svg]:px-1.5 pointer-coarse:h-9 [&_svg:not([class*='size-'])]:size-3",
        sm: "h-8 gap-1.5 rounded-md px-3 has-[>svg]:px-2.5 pointer-coarse:h-10",
        lg: "h-10 rounded-md px-6 has-[>svg]:px-4 pointer-coarse:h-12",
        icon: "size-9 pointer-coarse:size-11",
        "icon-xs": "size-6 rounded-md pointer-coarse:size-9 [&_svg:not([class*='size-'])]:size-3",
        "icon-sm": "size-8 pointer-coarse:size-10",
        "icon-lg": "size-10 pointer-coarse:size-12",
      },
    },
    defaultVariants: {
      variant: "default",
      size: "default",
    },
  }
)

const MotionSlot = motion.create(Slot.Root)

type ButtonProps = React.ComponentProps<"button"> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean
    /** Shows a spinner in place of the leading icon, disables the button and sets aria-busy. */
    loading?: boolean
  }

function Button({
  className,
  variant = "default",
  size = "default",
  asChild = false,
  loading = false,
  disabled,
  children,
  ...props
}: ButtonProps) {
  const Comp = asChild ? MotionSlot : motion.button
  const isDisabled = disabled || loading

  // While loading, a spinner takes the place of the leading icon (or is prepended), so the label
  // stays where it was.
  let content = children
  if (loading && !asChild) {
    const [first, ...rest] = React.Children.toArray(children)
    const leadingIcon = React.isValidElement(first) && typeof first.type !== "string"
    const spinner = <Loader2Icon key="spinner" className="animate-spin" aria-hidden />
    content = leadingIcon ? [spinner, ...rest] : [spinner, first, ...rest]
  }

  return (
    <Comp
      data-slot="button"
      data-variant={variant}
      data-size={size}
      className={cn(buttonVariants({ variant, size, className }))}
      disabled={asChild ? undefined : isDisabled}
      aria-disabled={asChild && isDisabled ? true : undefined}
      aria-busy={loading || undefined}
      {...(isDisabled ? {} : pressShrink)}
      {...(props as HTMLMotionProps<"button">)}
    >
      {content}
    </Comp>
  )
}

export { Button, buttonVariants }
export type { ButtonProps }
