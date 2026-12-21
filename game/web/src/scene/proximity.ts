import { carriedIds, game, player, type Prompt } from '../game/store'
import { LAYOUTS } from '../game/layouts'
import { targetFor } from '../game/actions'
import { videoById } from '../game/catalog'

const NEAR = 1.9
const AUTO = new Set(['biblioteca', 'salida']) // se activan caminando, sin botón

/** Lo que la mira (centro de la pantalla) apunta: lo actualiza el controlador en primera persona. */
export const aim = { videoId: null as string | null }

/** Qué acción ofrecer: primero el DVD que se mira de cerca, luego el buscado, luego lo cercano. */
export function proximityPrompt(): Prompt | null {
  const s = game.get()
  if (s.overlay || s.fading) return null
  const carried = carriedIds(s)
  if (aim.videoId && !carried.includes(aim.videoId)) {
    const v = videoById(aim.videoId)
    if (v) return { id: `dvd:${v.id}`, label: `Tomar «${v.title}»` }
  }
  if (s.zone === 'biblioteca_pb' && s.selected && s.selected.floor === 'PB') {
    const { point } = targetFor(s.selected)
    if (Math.hypot(point.x - player.x, point.z - player.z) < NEAR) {
      return { id: `dvd:${s.selected.id}`, label: `Tomar «${s.selected.title}»` }
    }
  }
  let best: Prompt | null = null
  let bestD = NEAR
  for (const [id, p] of Object.entries(LAYOUTS[s.zone].interact)) {
    if (AUTO.has(id)) continue
    const d = Math.hypot(p.x - player.x, p.z - player.z)
    if (d < bestD) {
      bestD = d
      best = { id, label: p.label }
    }
  }
  return best
}
