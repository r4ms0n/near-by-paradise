import { useSyncExternalStore } from 'react'
import type { Video } from './catalog'
import { activeLoans, type AssignedReto, type Loan } from './loans'
import type { Point, ZoneId } from './types'

export type Overlay = null | 'pc' | 'mostrador' | 'prestamos' | 'ayuda'

export interface Prompt {
  id: string
  label: string
}

export interface GameState {
  zone: ZoneId
  fading: boolean
  overlay: Overlay
  /** Video que la maestra está buscando (ruta activa). */
  selected: Video | null
  route: Point[] | null
  /** DVDs tomados del estante que todavía no se anotan con Rosi. */
  pending: string[]
  /** Préstamos anotados (activos y devueltos). Se guardan en el navegador. */
  loans: Loan[]
  retos: AssignedReto[]
  /** Préstamos sumados en esta demo (alimentan «Más pedidos»). */
  sessionLoans: Record<string, number>
  /** Desfase del reloj para la herramienta de demo «adelantar días». */
  clockOffset: number
  prompt: Prompt | null
  toast: { id: number; text: string } | null
  /** Lo que dice Rosi en su globo. */
  rosiSays: { id: number; text: string } | null
  elevatorOpenUntil: number
}

const STORAGE_KEY = 'nbp-biblioteca-demo-v1'
type Persisted = Pick<GameState, 'loans' | 'retos' | 'sessionLoans' | 'clockOffset'>

function load(): Partial<Persisted> {
  try {
    return JSON.parse(globalThis.localStorage?.getItem(STORAGE_KEY) ?? '{}') as Partial<Persisted>
  } catch {
    return {}
  }
}

const saved = load()
const initial: GameState = {
  zone: 'exterior',
  fading: false,
  overlay: null,
  selected: null,
  route: null,
  pending: [],
  loans: saved.loans ?? [],
  retos: saved.retos ?? [],
  sessionLoans: saved.sessionLoans ?? {},
  clockOffset: saved.clockOffset ?? 0,
  prompt: null,
  toast: null,
  rosiSays: null,
  elevatorOpenUntil: 0,
}

let state: GameState = initial
const listeners = new Set<() => void>()

function persist() {
  const p: Persisted = { loans: state.loans, retos: state.retos, sessionLoans: state.sessionLoans, clockOffset: state.clockOffset }
  try {
    globalThis.localStorage?.setItem(STORAGE_KEY, JSON.stringify(p))
  } catch {
    /* modo privado: la demo funciona igual, solo no recuerda */
  }
}

export const game = {
  get: () => state,
  set(patch: Partial<GameState> | ((s: GameState) => Partial<GameState>)) {
    const p = typeof patch === 'function' ? patch(state) : patch
    state = { ...state, ...p }
    if ('loans' in p || 'retos' in p || 'sessionLoans' in p || 'clockOffset' in p) persist()
    listeners.forEach((l) => l())
  },
  subscribe(l: () => void) {
    listeners.add(l)
    return () => listeners.delete(l)
  },
  toast(text: string) {
    game.set({ toast: { id: Date.now() + Math.random(), text } })
  },
  rosi(text: string) {
    game.set({ rosiSays: { id: Date.now() + Math.random(), text } })
  },
  /** Hora del juego (con el desfase de la herramienta de demo). */
  now: () => Date.now() + state.clockOffset,
  resetDemo() {
    try {
      globalThis.localStorage?.removeItem(STORAGE_KEY)
    } catch {
      /* nada */
    }
    state = { ...initial, loans: [], retos: [], sessionLoans: {}, clockOffset: 0 }
    listeners.forEach((l) => l())
  },
}

/** DVDs que la maestra trae consigo: los pendientes de anotar y los préstamos activos. */
export function carriedIds(s: GameState = state): string[] {
  return [...s.pending, ...activeLoans(s.loans).map((l) => l.videoId)]
}

export function useGame<T>(selector: (s: GameState) => T): T {
  return useSyncExternalStore(game.subscribe, () => selector(state), () => selector(state))
}

/** Estado de la maestra en primera persona: mutable y fuera de React (se lee en cada cuadro). */
export const player = {
  x: 0,
  z: 0,
  /** Giro horizontal: 0 = mirando hacia -z. */
  yaw: 0,
  /** Inclinación de la mirada (radianes, + hacia arriba). */
  pitch: -0.05,
  path: [] as Point[],
  onArrive: null as null | (() => void),
  /** Al llegar, girar la vista hacia aquí. */
  faceYaw: null as number | null,
  facePitch: null as number | null,
  moving: false,
  keys: new Set<string>(),
  /** Joystick táctil: -1..1 en cada eje. */
  joy: { x: 0, y: 0 },
}

export function teleport(x: number, z: number, yaw: number, pitch = -0.05) {
  player.x = x
  player.z = z
  player.yaw = yaw
  player.pitch = pitch
  player.path = []
  player.onArrive = null
  player.faceYaw = null
  player.facePitch = null
}
