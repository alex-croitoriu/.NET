import '@tanstack/react-query'

declare module '@tanstack/react-query' {
  interface Register {
    /** `errorToast: false` → the caller shows the error inline; the global toast stays quiet. */
    queryMeta: { errorToast?: boolean }
    mutationMeta: { errorToast?: boolean }
  }
}
