/** Only same-origin paths ("/x", not "//evil.com" or "https://…") may be used after sign-in. */
export function safeRedirect(value: string | null, fallback = '/listings'): string {
  return value && value.startsWith('/') && !value.startsWith('//') && !value.startsWith('/\\') ? value : fallback
}
