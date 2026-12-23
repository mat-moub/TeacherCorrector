import { useEffect, useRef, useState } from 'react'
import { api } from '../../api'
import type { AssignmentDetail } from '../../api'
import { distribute, groupCopies } from './distribute'
import type { PendingPhoto } from './distribute'

/** How the pupil of each photo is known: by the name read on the copy, or by its place in the pile. */
export type Filing = 'name' | 'order'

/** The photos waiting to be sent for one assignment: filing them under the pupils, then sending them. */
export function usePhotoPile(detail: AssignmentDetail, onSent: () => Promise<void>, firstFiling: Filing) {
  const [photos, setPhotos] = useState<PendingPhoto[]>([])
  const [absent, setAbsent] = useState<ReadonlySet<number>>(new Set())
  const [filing, setFiling] = useState(firstFiling)
  const [pagesPerCopy, setPagesPerCopy] = useState(1)
  const [progress, setProgress] = useState<{ done: number; total: number }>()
  const [sentCount, setSentCount] = useState(0)
  const [sendingId, setSendingId] = useState<string>()
  const previews = usePreviews()
  useLeaveWarning(photos.length > 0)

  const seats = detail.copies.map(c => ({ studentId: c.studentId, received: c.pageIds.length }))
  const places = distribute(photos, seats, absent, pagesPerCopy)
  const copies = groupCopies(photos, pagesPerCopy)

  const add = (files: FileList | null) => {
    const images = Array.from(files ?? []).filter(f => f.type.startsWith('image/'))
    const added = images.map(file => ({ id: crypto.randomUUID(), file, url: previews.create(file), studentId: null }))
    setSentCount(0)
    setPhotos(p => [...p, ...added])
  }

  const remove = (photo: PendingPhoto) => {
    previews.revoke(photo.url)
    setPhotos(p => p.filter(x => x.id !== photo.id))
  }

  const update = (id: string, change: Partial<PendingPhoto>) => setPhotos(p => p.map(x => x.id === id ? { ...x, ...change } : x))

  const toggleAbsent = (studentId: number) => setAbsent(current => {
    const next = new Set(current)
    if (!next.delete(studentId)) next.add(studentId)
    return next
  })

  const sendOne = async <T,>(photo: PendingPhoto, post: () => Promise<T>) => {
    setSendingId(photo.id)
    try {
      const sent = await post()
      remove(photo)
      return sent
    } catch (e) {
      update(photo.id, { error: (e as Error).message })
      return undefined
    } finally {
      setSendingId(undefined)
    }
  }

  /** Sends one photo after the other, so that the pages of a copy keep their order. `sendNext` tells whether a photo has left. */
  const sendAll = async <T,>(queue: T[], sendNext: (item: T) => Promise<boolean>) => {
    setProgress({ done: 0, total: queue.length })
    let succeeded = 0
    for (const [index, item] of queue.entries()) {
      if (await sendNext(item)) succeeded++
      setProgress({ done: index + 1, total: queue.length })
    }
    await onSent()
    setSentCount(succeeded)
    setProgress(undefined)
  }

  const sendByName = async () => {
    const queue = copies.flatMap((pages, copy) => pages.map(photo => ({ photo, copy })))
    for (const { photo } of queue) update(photo.id, { error: undefined })
    const copyIds = new Map(copies.map((pages, copy) => [copy, pages[0].copyId]))
    const stopped = new Set<number>()
    await sendAll(queue, async ({ photo, copy }) => {
      if (stopped.has(copy)) {
        // Sent alone, this page would come before the one that failed, or start another copy.
        update(photo.id, { copyId: copyIds.get(copy), error: 'Une page précédente de cette copie n’est pas partie.' })
        return false
      }
      const sent = await sendOne(photo, () => api.sendUnassignedPage(detail.assignment.id, photo.file, copyIds.get(copy)))
      if (sent) copyIds.set(copy, sent.copyId)
      else {
        stopped.add(copy)
        update(photo.id, { copyId: copyIds.get(copy) })
      }
      return sent !== undefined
    })
  }

  const sendInOrder = async () => {
    // The places are fixed first: they would shift as soon as a sent photo leaves the pile.
    const queue = photos.flatMap(photo => {
      const studentId = places.get(photo.id)
      return studentId == null ? [] : [{ photo, studentId }]
    })
    for (const { photo, studentId } of queue) update(photo.id, { studentId, error: undefined })
    await sendAll(queue, async ({ photo, studentId }) => await sendOne(photo, () => api.sendPage(detail.assignment.id, studentId, photo.file)) !== undefined)
  }

  return {
    photos, copies, filing, absent, pagesPerCopy, progress, sentCount, sendingId,
    photosOf: (studentId: number | null) => photos.filter(p => places.get(p.id) === studentId),
    readyCount: filing === 'name' ? photos.length : photos.filter(p => places.get(p.id) != null).length,
    send: filing === 'name' ? sendByName : sendInOrder,
    add, remove, setFiling, setPagesPerCopy, toggleAbsent,
    move: (id: string, studentId: number) => update(id, { studentId, error: undefined }),
  }
}

/** Object URLs for the previews, all released when the screen closes. */
function usePreviews() {
  const urls = useRef(new Set<string>())
  useEffect(() => {
    const created = urls.current
    return () => { for (const url of created) URL.revokeObjectURL(url); created.clear() }
  }, [])
  return {
    create: (file: File) => {
      const url = URL.createObjectURL(file)
      urls.current.add(url)
      return url
    },
    revoke: (url: string) => {
      URL.revokeObjectURL(url)
      urls.current.delete(url)
    },
  }
}

/** Asks before closing the tab while photos are still unsent. */
function useLeaveWarning(active: boolean) {
  useEffect(() => {
    if (!active) return
    const warn = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [active])
}
