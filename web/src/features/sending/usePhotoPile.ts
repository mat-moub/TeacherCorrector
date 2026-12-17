import { useEffect, useRef, useState } from 'react'
import { api } from '../../api'
import type { AssignmentDetail } from '../../api'
import { distribute } from './distribute'
import type { PendingPhoto } from './distribute'

/** The photos waiting to be sent for one assignment: filing them under the pupils, then sending them. */
export function usePhotoPile(detail: AssignmentDetail, onSent: () => Promise<void>) {
  const [photos, setPhotos] = useState<PendingPhoto[]>([])
  const [absent, setAbsent] = useState<ReadonlySet<number>>(new Set())
  const [pagesPerCopy, setPagesPerCopy] = useState(1)
  const [progress, setProgress] = useState<{ done: number; total: number }>()
  const [sentCount, setSentCount] = useState(0)
  const previews = usePreviews()
  useLeaveWarning(photos.length > 0)

  const seats = detail.copies.map(c => ({ studentId: c.studentId, received: c.pageIds.length }))
  const places = distribute(photos, seats, absent, pagesPerCopy)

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

  const sendOne = async (photo: PendingPhoto, studentId: number) => {
    try {
      await api.sendPage(detail.assignment.id, studentId, photo.file)
      remove(photo)
      return true
    } catch (e) {
      update(photo.id, { error: (e as Error).message })
      return false
    }
  }

  const send = async () => {
    // The places are fixed first: they would shift as soon as a sent photo leaves the pile.
    const queue = photos.flatMap(photo => {
      const studentId = places.get(photo.id)
      return studentId == null ? [] : [{ photo, studentId }]
    })
    for (const { photo, studentId } of queue) update(photo.id, { studentId, error: undefined })
    setProgress({ done: 0, total: queue.length })
    let succeeded = 0
    // One at a time, so that the pages of a copy keep their order.
    for (const [index, { photo, studentId }] of queue.entries()) {
      if (await sendOne(photo, studentId)) succeeded++
      setProgress({ done: index + 1, total: queue.length })
    }
    await onSent()
    setSentCount(succeeded)
    setProgress(undefined)
  }

  return {
    photos, absent, pagesPerCopy, progress, sentCount,
    photosOf: (studentId: number | null) => photos.filter(p => places.get(p.id) === studentId),
    readyCount: photos.filter(p => places.get(p.id) != null).length,
    add, remove, send, setPagesPerCopy, toggleAbsent,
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
