/** Metadata a route can declare in `handle`; read by src/app/layout/AppLayout.tsx. */
export type RouteHandle = {
  /** Skip the centred page container: the page spans the viewport and sets its own widths. */
  fullBleed?: boolean
}
