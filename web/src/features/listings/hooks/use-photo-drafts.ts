import { useEffect, useRef, useState } from 'react'

import { useAddListingPhoto, useRemoveListingPhoto } from '@/shared/api/generated/listings/listings'
import type { ListingPhotoResponse } from '@/shared/api/generated/model'

// Domain/Listings/Listing.cs (MaxPhotos) and ListingPhoto.cs (MaxSizeBytes).
export const MAX_PHOTOS = 5
export const MAX_PHOTO_MB = 5
const ACCEPTED_TYPES = ['image/jpeg', 'image/png', 'image/webp']
export const ACCEPT = ACCEPTED_TYPES.join(',')

/** A photo in the form: one the listing already has, or one picked here and not uploaded yet. */
export type PhotoDraft =
  | { key: string; kind: 'saved'; id: string; url: string }
  | { key: string; kind: 'new'; file: File; url: string }

export type PhotoDrafts = ReturnType<typeof usePhotoDrafts>

/**
 * The photos part of the listing form. Changes are only staged: nothing reaches the API until the
 * page calls `save(listingId)` from its submit, so Cancel discards them like any other field.
 * Files are checked here with the API's own limits (type, size, count), so a bad file is explained
 * at once instead of failing the save.
 */
export function usePhotoDrafts(saved: ListingPhotoResponse[] = []) {
  const [items, setItems] = useState<PhotoDraft[]>(() =>
    saved.map((p) => ({ key: p.id, kind: 'saved', id: p.id, url: p.url })),
  )
  // Saved photos the user removed, deleted on save.
  const [removed, setRemoved] = useState<string[]>([])
  const [problem, setProblem] = useState<string | null>(null)
  const [uploading, setUploading] = useState<string | null>(null)

  // Previews of picked files are object URLs: released when the form goes away.
  const previews = useRef(new Set<string>())
  useEffect(() => {
    const urls = previews.current
    return () => urls.forEach((url) => URL.revokeObjectURL(url))
  }, [])

  const addPhoto = useAddListingPhoto({ mutation: { meta: { errorToast: false } } })
  const removePhoto = useRemoveListingPhoto({ mutation: { meta: { errorToast: false } } })

  function add(files: Iterable<File>) {
    const rejected: string[] = []
    const picked: PhotoDraft[] = []
    let room = MAX_PHOTOS - items.length
    for (const file of files) {
      if (!ACCEPTED_TYPES.includes(file.type)) rejected.push(`“${file.name}” isn’t a JPEG, PNG or WebP photo.`)
      else if (file.size > MAX_PHOTO_MB * 1024 * 1024) rejected.push(`“${file.name}” is larger than ${MAX_PHOTO_MB} MB.`)
      else if (room <= 0) {
        rejected.push(`A listing can have up to ${MAX_PHOTOS} photos.`)
        break
      } else {
        const url = URL.createObjectURL(file)
        previews.current.add(url)
        picked.push({ key: url, kind: 'new', file, url })
        room--
      }
    }
    setItems((current) => [...current, ...picked])
    setProblem(rejected.length > 0 ? rejected.join(' ') : null)
  }

  function remove(key: string) {
    const item = items.find((i) => i.key === key)
    if (!item) return
    if (item.kind === 'saved') setRemoved((r) => [...r, item.id])
    setItems((current) => current.filter((i) => i.key !== key))
    setProblem(null)
  }

  /**
   * Applies the staged changes to a listing: removals first (they free slots), then uploads in the
   * order shown, so the first photo stays the cover. Progress is recorded as it goes, so retrying
   * after a failure only does what's left.
   */
  async function save(listingId: string) {
    for (const photoId of removed) {
      await removePhoto.mutateAsync({ id: listingId, photoId })
      setRemoved((r) => r.filter((id) => id !== photoId))
    }
    for (const item of items) {
      if (item.kind !== 'new') continue
      setUploading(item.key)
      try {
        const uploaded = await addPhoto.mutateAsync({ id: listingId, data: { file: item.file } })
        // Keep the local preview as its picture, so nothing flickers.
        setItems((current) =>
          current.map((i) => (i.key === item.key ? { key: i.key, kind: 'saved', id: uploaded.id, url: i.url } : i)),
        )
      } finally {
        setUploading(null)
      }
    }
  }

  return { items, problem, uploading, add, remove, save, full: items.length >= MAX_PHOTOS }
}
