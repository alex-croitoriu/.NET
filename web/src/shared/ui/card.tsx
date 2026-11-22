import * as React from "react"
import { motion, type HTMLMotionProps } from "motion/react"

import { liftAndPress } from "@/shared/lib/motion"
import { cn } from "@/shared/lib/utils"

type CardProps = HTMLMotionProps<"div"> & {
  /**
   * The whole card is clickable (it wraps a link or handles onClick): adds hover lift + press shrink
   * and a pointer cursor. Static cards never move.
   */
  interactive?: boolean
}

// A motion.div for the interactive lift/press. Entrances come from wrapping it in <Reveal>.
function Card({ className, interactive = false, ...props }: CardProps) {
  return (
    <motion.div
      data-slot="card"
      data-interactive={interactive || undefined}
      className={cn(
        "squircle flex flex-col gap-6 rounded-xl border bg-card py-6 text-card-foreground shadow-sm",
        interactive &&
          "cursor-pointer transition-shadow duration-200 ease-out hover:shadow-md has-focus-visible:ring-[3px] has-focus-visible:ring-ring/50",
        className
      )}
      {...(interactive ? liftAndPress : {})}
      {...props}
    />
  )
}

function CardHeader({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-header"
      className={cn(
        "@container/card-header grid auto-rows-min grid-rows-[auto_auto] items-start gap-2 px-6 has-data-[slot=card-action]:grid-cols-[1fr_auto] [.border-b]:pb-6",
        className
      )}
      {...props}
    />
  )
}

function CardTitle({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-title"
      className={cn("leading-none font-semibold", className)}
      {...props}
    />
  )
}

function CardDescription({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-description"
      className={cn("text-sm text-muted-foreground", className)}
      {...props}
    />
  )
}

function CardAction({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-action"
      className={cn(
        "col-start-2 row-span-2 row-start-1 self-start justify-self-end",
        className
      )}
      {...props}
    />
  )
}

function CardContent({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-content"
      className={cn("px-6", className)}
      {...props}
    />
  )
}

function CardFooter({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-footer"
      className={cn("flex items-center px-6 [.border-t]:pt-6", className)}
      {...props}
    />
  )
}

export {
  Card,
  CardHeader,
  CardFooter,
  CardTitle,
  CardAction,
  CardDescription,
  CardContent,
}
export type { CardProps }
