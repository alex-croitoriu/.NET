import { ImagePlusIcon, Loader2Icon, XIcon } from 'lucide-react'
import { AnimatePresence, motion } from 'motion/react'
import { type DragEvent, useRef, useState } from 'react'

import { ACCEPT, MAX_PHOTO_MB, MAX_PHOTOS, type PhotoDrafts } from '../hooks/use-photo-drafts'
import { popIn, spring } from '@/shared/lib/motion'
import { cn } from '@/shared/lib/utils'
import { Button } from '@/shared/ui/button'
import { Field } from '@/shared/ui/field'

/**
 * The Photos field of the listing form: thumbnails of the photos (the first is the cover), a remove
 * button on each, and an "Add photos" tile that opens the file picker or takes dropped files.
 * Tiles fade in and out and the rest slide into place, so adding and removing stays legible.
 * `id` names the field (its label, hint and error point at it); change it only when a page shows two.
 */
export function PhotoPicker({
  photos,
  disabled = false,
  id = 'photos',
}: {
  photos: PhotoDrafts
  disabled?: boolean
  id?: string
}) {
  const input = useRef<HTMLInputElement>(null)
  const [dragging, setDragging] = useState(false)
  const count = photos.items.length

  function onDrop(event: DragEvent) {
    event.preventDefault()
    setDragging(false)
    if (!disabled) photos.add(event.dataTransfer.files)
  }

  return (
    <Field
      id={id}
      label="Photos"
      hint={`Up to ${MAX_PHOTOS} JPEG, PNG or WebP photos, ${MAX_PHOTO_MB} MB each. The first one is the cover.`}
      error={photos.problem}
    >
      <div
        onDragOver={(e) => {
          e.preventDefault()
          if (!disabled) setDragging(true)
        }}
        onDragLeave={() => setDragging(false)}
        onDrop={onDrop}
        className={cn(
          'squircle -m-1 rounded-lg p-1 transition-[background-color,box-shadow] duration-150 ease-out',
          dragging && 'bg-primary/5 ring-2 ring-primary/40',
        )}
      >
        <ul className="grid grid-cols-3 gap-2 sm:grid-cols-5" aria-label={`${count} of ${MAX_PHOTOS} photos`}>
          <AnimatePresence initial={false} mode="popLayout">
            {photos.items.map((item, i) => (
              <motion.li
                key={item.key}
                layout
                variants={popIn}
                initial="hidden"
                animate="visible"
                exit="exit"
                transition={spring.snappy}
                className="squircle relative aspect-square overflow-hidden rounded-md bg-muted"
              >
                <PhotoTile
                  url={item.url}
                  index={i}
                  uploading={photos.uploading === item.key}
                  disabled={disabled}
                  onRemove={() => photos.remove(item.key)}
                />
              </motion.li>
            ))}
            {!photos.full && (
              <motion.li key="add" layout transition={spring.snappy} className="aspect-square">
                <AddPhotosButton
                  id={id}
                  count={count}
                  disabled={disabled}
                  described={photos.problem ? `${id}-error` : `${id}-hint`}
                  onClick={() => input.current?.click()}
                />
              </motion.li>
            )}
          </AnimatePresence>
        </ul>
      </div>
      <input
        ref={input}
        type="file"
        accept={ACCEPT}
        multiple
        hidden
        onChange={(e) => {
          photos.add(e.target.files ?? [])
          // Reset, so picking the same file again after removing it still fires a change.
          e.target.value = ''
        }}
      />
    </Field>
  )
}

/** A chosen photo: the first is marked as the cover; a spinner while it uploads, otherwise a remove button. */
function PhotoTile({
  url,
  index,
  uploading,
  disabled,
  onRemove,
}: {
  url: string
  index: number
  uploading: boolean
  disabled: boolean
  onRemove: () => void
}) {
  return (
    <>
      <img
        src={url}
        alt={index === 0 ? 'Photo 1, the cover' : `Photo ${index + 1}`}
        width={160}
        height={160}
        decoding="async"
        draggable={false}
        className="size-full object-cover"
      />
      {index === 0 && (
        <span className="pointer-events-none absolute bottom-1 left-1 rounded-full bg-foreground/60 px-1.5 py-0.5 text-[0.6875rem] font-medium text-background backdrop-blur-sm">
          Cover
        </span>
      )}
      {uploading ? (
        <div className="absolute inset-0 grid place-items-center bg-background/60" aria-label="Uploading">
          <Loader2Icon className="size-5 animate-spin text-foreground" aria-hidden />
        </div>
      ) : (
        <Button
          type="button"
          variant="overlay"
          size="icon-xs"
          aria-label={`Remove photo ${index + 1}`}
          disabled={disabled}
          onClick={onRemove}
          className="absolute top-1 right-1"
        >
          <XIcon />
        </Button>
      )}
    </>
  )
}

/** The tile that opens the file picker, with how many photos there are of the maximum. */
function AddPhotosButton({
  id,
  count,
  disabled,
  described,
  onClick,
}: {
  id: string
  count: number
  disabled: boolean
  /** The id of the hint or, when there's a problem, the error. */
  described: string
  onClick: () => void
}) {
  return (
    <button
      id={id}
      type="button"
      disabled={disabled}
      onClick={onClick}
      aria-describedby={described}
      className="squircle flex size-full cursor-pointer touch-manipulation flex-col items-center justify-center gap-1 rounded-md border-2 border-dashed border-border text-muted-foreground outline-none transition-colors duration-150 ease-out hover:border-primary/50 hover:bg-muted/60 hover:text-foreground focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 active:bg-muted disabled:pointer-events-none disabled:opacity-50"
    >
      <ImagePlusIcon className="size-5" aria-hidden />
      <span className="text-xs font-medium">{count === 0 ? 'Add photos' : 'Add more'}</span>
      <span className="tabular text-[0.6875rem]">
        {count} of {MAX_PHOTOS}
      </span>
    </button>
  )
}
