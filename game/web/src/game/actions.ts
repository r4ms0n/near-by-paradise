import { locate, slotFor, slotPosition, slotStandPoint, videoById, type Video } from './catalog'
import { LAYOUTS } from './layouts'
import { canBorrow, createLoans, evaluate, formatDue, pendingRetos, returnLoans, completeReto } from './loans'
import { NavGrid } from './nav'
import { carriedIds, game, player, teleport } from './store'
import { RETOS } from './retos'
import type { Point, ZoneId } from './types'

export const EYE = 1.62
const DAY = 24 * 60 * 60 * 1000

const grids = new Map<ZoneId, NavGrid>()
export function gridFor(zone: ZoneId): NavGrid {
  let g = grids.get(zone)
  if (!g) {
    const l = LAYOUTS[zone]
    g = new NavGrid(l.obstacles, l.bounds)
    grids.set(zone, g)
  }
  return g
}

/** Camina hasta un punto por la ruta más corta; al llegar mira hacia (yaw, pitch) si se indica. */
export function walkTo(target: Point, onArrive?: () => void, face?: { yaw: number; pitch?: number }): boolean {
  const path = gridFor(game.get().zone).findPath(player, target)
  if (!path) {
    game.toast('No encuentro cómo llegar ahí.')
    return false
  }
  player.path = path
  player.onArrive = onArrive ?? null
  player.faceYaw = face?.yaw ?? null
  player.facePitch = face?.pitch ?? null
  return true
}

/** Transición con fundido entre zonas. */
export function changeZone(zone: ZoneId, spawn?: Point & { yaw: number }) {
  if (game.get().fading) return
  game.set({ fading: true, prompt: null })
  window.setTimeout(() => {
    const s = spawn ?? LAYOUTS[zone].spawn
    teleport(s.x, s.z, s.yaw)
    game.set({ zone, route: zone === 'biblioteca_pb' ? game.get().route : null })
    if (zone === 'biblioteca_pb') checkLoans(true)
    window.setTimeout(() => game.set({ fading: false }), 350)
  }, 450)
}

/** Fundido corto y aparecer en otro punto de la misma zona («Ir rápido»). */
export function quickTravel(target: Point, yaw: number, pitch = -0.05, then?: () => void) {
  if (game.get().fading) return
  game.set({ fading: true })
  window.setTimeout(() => {
    const g = gridFor(game.get().zone)
    const free = g.nearestFree(target)
    const p = free && !g.isFree(...g.toCell(target)) ? g.center(...free) : target
    teleport(p.x, p.z, yaw, pitch)
    window.setTimeout(() => {
      game.set({ fading: false })
      then?.()
    }, 300)
  }, 380)
}

/** Punto donde pararse para tomar un video, y hacia dónde mirar (o el elevador si está en otro piso). */
export function targetFor(video: Video): { point: Point; yaw: number; pitch: number } {
  const lib = LAYOUTS.biblioteca_pb
  const slot = slotFor(video, lib.aisles ?? [])
  if (!slot) return { point: lib.interact.elevador, yaw: 0, pitch: 0.05 }
  const aisle = lib.aisles!.find((a) => a.id === slot.aisle)!
  const stand = slotStandPoint(slot, aisle)
  const dvd = slotPosition(slot, aisle)
  const dist = Math.abs(stand.x - dvd.x)
  // de pie en el pasillo mirando de frente a la repisa (+x → yaw -π/2, -x → yaw π/2)
  return { point: stand, yaw: slot.side === 1 ? Math.PI / 2 : -Math.PI / 2, pitch: Math.atan2(dvd.y - EYE, dist) }
}

/** Elegir un video en la computadora: marca destino y dibuja la ruta. */
export function chooseVideo(video: Video, mode: 'ruta' | 'rapido') {
  const { point, yaw, pitch } = targetFor(video)
  const route = gridFor('biblioteca_pb').findPath(player, point)
  game.set({ selected: video, route, overlay: null })
  if (mode === 'rapido') quickTravel(point, yaw, pitch, () => game.set({ route: null }))
  else game.toast(`Sigue la ruta amarilla: ${locate(video, LAYOUTS.biblioteca_pb.aisles ?? []).label}`)
}

export function followRoute() {
  const s = game.get()
  if (!s.selected) return
  const { point, yaw, pitch } = targetFor(s.selected)
  walkTo(point, undefined, { yaw, pitch })
}

/** Tomar un DVD del estante (cualquiera del catálogo, no solo el buscado). */
export function takeVideo(video: Video) {
  const s = game.get()
  if (carriedIds(s).includes(video.id)) return
  if (!canBorrow(s.retos)) {
    game.toast('Tu grupo tiene un reto pendiente. Cúmplelo para volver a pedir DVDs.')
    game.rosi('Maestra, primero su grupo debe cumplir el reto pendiente. ¡Ustedes pueden!')
    return
  }
  const isTarget = s.selected?.id === video.id
  game.set({ pending: [...s.pending, video.id], ...(isTarget ? { selected: null, route: null } : {}) })
  game.toast(`¡Tomaste «${video.title}»! Pide a Rosi que anote el préstamo.`)
}

export function registerPending() {
  const s = game.get()
  if (!s.pending.length) return
  if (!canBorrow(s.retos)) {
    game.rosi('Primero cumplan el reto pendiente y con gusto se los presto.')
    return
  }
  const now = game.now()
  const nuevos = createLoans(s.pending, now)
  const sessionLoans = { ...s.sessionLoans }
  s.pending.forEach((id) => (sessionLoans[id] = (sessionLoans[id] ?? 0) + 1))
  game.set({ loans: [...s.loans, ...nuevos], pending: [], sessionLoans })
  game.rosi(`¡Listo, anotado! Devuélvelo${nuevos.length > 1 ? 's' : ''} a más tardar el ${formatDue(nuevos[0].dueAt).toLowerCase()}.`)
}

export function returnVideos(ids: string[]) {
  const s = game.get()
  const now = game.now()
  const r = returnLoans(s.loans, s.retos, ids, now)
  game.set({ loans: r.loans, retos: r.retos })
  // ¿alguno de los que se acaban de devolver llegó tarde? (su reto pudo asignarse antes, al vencerse)
  const tarde = r.loans.find((l) => ids.includes(l.videoId) && l.returnedAt === now && l.late)
  const retoTarde = tarde && r.retos.find((x) => x.videoId === tarde.videoId && x.doneAt === undefined)
  if (retoTarde) {
    const reto = RETOS.find((x) => x.id === retoTarde.retoId)
    game.rosi(`Gracias por traerlo. Como llegó tarde, tu grupo tiene el reto «${reto?.titulo}». ¡Ustedes pueden!`)
  } else {
    game.rosi(ids.length > 1 ? '¡Gracias por devolverlos a tiempo! Así otros grupos también los disfrutan.' : '¡Gracias por devolverlo a tiempo!')
  }
}

export function markRetoDone(id: string) {
  const s = game.get()
  const retos = completeReto(s.retos, id, game.now())
  game.set({ retos })
  game.toast(pendingRetos(retos).length ? '¡Reto cumplido! Aún queda otro pendiente.' : '¡Reto cumplido! Ya pueden volver a pedir DVDs.')
}

/** Revisa vencimientos. Si hay retos nuevos, avisa (y Rosi lo dice si estamos en la biblioteca). */
export function checkLoans(onEnter = false) {
  const s = game.get()
  const r = evaluate(s.loans, s.retos, game.now())
  if (r.nuevos.length) {
    game.set({ loans: r.loans, retos: r.retos })
    const v = videoById(r.nuevos[0].videoId)
    game.toast(`«${v?.title}» se pasó de su fecha: tu grupo tiene un reto nuevo.`)
  }
  if (onEnter) {
    const pend = pendingRetos(game.get().retos).length
    if (pend) game.rosi(`¡Hola, Maestra Ana! Tienen ${pend === 1 ? 'un reto pendiente' : `${pend} retos pendientes`}. Pásele al mostrador y le cuento.`)
    else game.rosi('¡Hola, Maestra Ana! Bienvenida a la biblioteca. La computadora está aquí a mi lado.')
  }
}

/** Herramienta de demo: simula que pasan días para probar vencimientos. */
export function advanceDays(n: number) {
  game.set({ clockOffset: game.get().clockOffset + n * DAY })
  checkLoans()
  game.toast(`⏩ Pasaron ${n} días (solo en la demo).`)
}

/** Acción del punto de interacción `id` (cuando la maestra ya está cerca). */
export function interact(id: string) {
  if (id === 'pc') game.set({ overlay: 'pc' })
  else if (id === 'mostrador') game.set({ overlay: 'mostrador' })
  else if (id === 'elevador') {
    game.set({ elevatorOpenUntil: performance.now() + 4000 })
    game.toast('¡Ding! Los pisos 1 y 2 llegan en la siguiente entrega de la demo.')
  } else if (id.startsWith('dvd:')) {
    const v = videoById(id.slice(4))
    if (v) takeVideo(v)
  }
}

/** Ir al punto de interacción y usarlo. */
export function goInteract(id: string) {
  const p = LAYOUTS[game.get().zone].interact[id]
  if (!p) return
  walkTo(p, () => interact(id), { yaw: 0, pitch: -0.12 })
}

/** Ir a un DVD concreto del estante y tomarlo. */
export function goTake(video: Video) {
  const { point, yaw, pitch } = targetFor(video)
  const d = Math.hypot(point.x - player.x, point.z - player.z)
  if (d < 1.2) takeVideo(video)
  else walkTo(point, () => takeVideo(video), { yaw, pitch })
}
