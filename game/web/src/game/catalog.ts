import type { Aisle, Point } from './types'

/**
 * Catálogo de ejemplo y reglas de ubicación en la biblioteca.
 * En la app real esto viene de la API (tablas `media_items`, `library_locations`) y la
 * carátula es la miniatura hecha con el generador de miniaturas. Aquí se calcula igual
 * que lo haría el backend: categoría → pasillo, subcategoría → sección, índice estable → estante.
 */

export interface Video {
  id: string
  title: string
  emoji: string
  aisle: string // letra del pasillo (= categoría)
  floor: 'PB' | '1' | '2'
  duration: string
  tags: string[]
  /** Préstamos históricos (alimenta «Más pedidos»). */
  loans: number
}

export interface Section {
  name: string
  icon: string
}

/** DVDs de frente por repisa y por sección (se ve la carátula completa). */
export const PER_LEVEL = 6
/** Caja de DVD de frente: grosor (x), alto (y), ancho (z). */
export const DVD = { thick: 0.05, height: 0.34, width: 0.25 }

/** Una sección por subcategoría, con su ícono (se ve en el letrero sobre el estante). */
export const SECTIONS: Record<string, Section[]> = {
  A: [{ name: 'Contar', icon: '🔢' }, { name: 'Formas', icon: '🔺' }, { name: 'Sumas', icon: '➕' }, { name: 'Restas', icon: '➖' },
    { name: 'Tamaños', icon: '📏' }, { name: 'Patrones', icon: '🧩' }, { name: 'El reloj', icon: '⏰' }],
  B: [{ name: 'Vocales', icon: '🅰️' }, { name: 'Abecedario', icon: '🔤' }, { name: 'Mi nombre', icon: '📛' }, { name: 'Rimas', icon: '🎶' },
    { name: 'Sílabas', icon: '🧱' }, { name: 'Palabras', icon: '💬' }, { name: 'Trabalenguas', icon: '👅' }],
  C: [{ name: 'Baile', icon: '💃' }, { name: 'Instrumentos', icon: '🎸' }, { name: 'Canciones', icon: '🎤' }, { name: 'Ritmo', icon: '🥁' },
    { name: 'Rutinas', icon: '🧹' }, { name: 'Orquesta', icon: '🎻' }, { name: 'Arrullos', icon: '🌙' }],
  D: [{ name: 'Clima', icon: '🌦️' }, { name: 'Espacio', icon: '🪐' }, { name: 'Agua', icon: '💧' }, { name: 'Plantas', icon: '🌱' },
    { name: 'Experimentos', icon: '🧪' }, { name: 'Dinosaurios', icon: '🦕' }, { name: 'Cuerpo', icon: '🫀' }],
  E: [{ name: 'Para dormir', icon: '🛌' }, { name: 'Clásicos', icon: '🏰' }, { name: 'Fantasía', icon: '🐉' }, { name: 'Animales', icon: '🐢' },
    { name: 'La luna', icon: '🌜' }, { name: 'Familia', icon: '🏠' }, { name: 'Fábulas', icon: '🦊' }],
  F: [{ name: 'Colores', icon: '🌈' }, { name: 'Compartir', icon: '🤲' }, { name: 'Cortesía', icon: '🙏' }, { name: 'Emociones', icon: '😊' },
    { name: 'Amistad', icon: '🤝' }, { name: 'Planeta', icon: '🌎' }, { name: 'Turnos', icon: '⏳' }],
}

const RAW: [aisle: string, items: [title: string, emoji: string][]][] = [
  ['A', [['Contamos hasta 10 con ranitas', '🐸'], ['Formas en el parque', '🔺'], ['Sumas con manzanas', '🍎'], ['El tren de los números', '🚂'],
    ['Grande, mediano y pequeño', '🐻'], ['Contamos estrellas', '⭐'], ['Figuras que bailan', '🟣'], ['Restas con globos', '🎈']]],
  ['B', [['La canción de las vocales', '🎵'], ['El abecedario de los animales', '🦁'], ['Mi nombre empieza con…', '✏️'], ['Rimas del zoológico', '🦒'],
    ['La M de mamá', '💐'], ['Palabras que vuelan', '🦋'], ['Trabalenguas para peques', '👅'], ['Letras escondidas', '🔍']]],
  ['C', [['Baile de los animales', '🐘'], ['Instrumentos del mundo', '🎸'], ['La orquesta de la granja', '🐄'], ['Ritmo con palmas', '👏'],
    ['Canciones para guardar', '🧸'], ['El piano gigante', '🎹'], ['Cantemos los colores', '🎨'], ['Música para dormir', '🌙']]],
  ['D', [['¿Por qué llueve?', '🌧️'], ['Planetas para peques', '🪐'], ['El ciclo del agua', '💧'], ['Las plantas también comen', '🌻'],
    ['Imanes mágicos', '🧲'], ['Los dinosaurios', '🦖'], ['El cuerpo humano', '🫀'], ['Volcanes de colores', '🌋']]],
  ['E', [['El osito que no quería dormir', '🧸'], ['La nube que quería ser lluvia', '☁️'], ['El dragón que no sabía volar', '🐉'], ['La tortuga valiente', '🐢'],
    ['El ratón y la luna', '🐭'], ['Un elefante en mi casa', '🐘'], ['La semilla mágica', '🌱'], ['El zorro y las uvas', '🦊']]],
  ['F', [['Los colores del arcoíris', '🌈'], ['Compartir es divertido', '🍪'], ['Gracias y por favor', '🙏'], ['Mis emociones', '😊'],
    ['El amigo nuevo', '🤝'], ['Cuidemos el planeta', '🌎'], ['Turnos en el columpio', '🎠'], ['Decir la verdad', '💛']]],
]
// Videos en pisos superiores (llegan con el elevador en la siguiente entrega).
const UPPER: [string, string, string, '1' | '2'][] = [
  ['A', 'Geometría en la cocina', '🍕', '1'], ['C', 'Canciones del mundo', '🌍', '1'],
  ['D', 'Viaje al fondo del mar', '🐙', '2'], ['E', 'Cuentos de la selva', '🐒', '2'],
]
const TAGS: Record<string, string[]> = {
  A: ['EDUCACION', 'NUMEROS'], B: ['EDUCACION', 'LETRAS'], C: ['MUSICA', 'DIVERSION'],
  D: ['CIENCIA', 'EDUCACION'], E: ['CUENTOS'], F: ['VALORES'],
}

export function seeded(seed: number) {
  let s = seed >>> 0
  return () => {
    s = (s * 1664525 + 1013904223) >>> 0
    return s / 2 ** 32
  }
}

export const VIDEOS: Video[] = (() => {
  const rnd = seeded(42)
  const list: Video[] = []
  for (const [aisle, items] of RAW) {
    items.forEach(([title, emoji], k) => list.push({
      id: `${aisle}${k + 1}`, title, emoji, aisle, floor: 'PB',
      duration: `${3 + Math.floor(rnd() * 6)}:${String(Math.floor(rnd() * 60)).padStart(2, '0')}`,
      tags: TAGS[aisle], loans: Math.floor(rnd() * 40),
    }))
  }
  UPPER.forEach(([aisle, title, emoji, floor], k) => list.push({
    id: `P${floor}-${k + 1}`, title, emoji, aisle, floor, duration: '6:30', tags: TAGS[aisle], loans: Math.floor(rnd() * 20),
  }))
  return list
})()

export const videoById = (id: string) => VIDEOS.find((v) => v.id === id)

/** Posición lógica dentro de un pasillo. */
export interface Slot {
  aisle: string
  unit: number // sección (0..units-1)
  side: -1 | 1 // cara del estante
  level: number // estante desde abajo (0..)
  index: number // posición en la repisa (0..PER_LEVEL-1)
}

/** Ubicación estable de un video de planta baja: misma entrada → misma salida. */
export function slotFor(video: Video, aisles: Aisle[]): Slot | null {
  if (video.floor !== 'PB') return null
  const aisle = aisles.find((a) => a.id === video.aisle)
  if (!aisle) return null
  const k = Number(video.id.slice(1)) - 1
  return {
    aisle: aisle.id,
    unit: (k * 3) % aisle.units,
    side: k % 2 === 0 ? 1 : -1,
    level: 1 + ((k * 2) % (aisle.levels.length - 1)), // nunca en la repisa del piso: se ve mejor
    index: (k * 5 + 2) % PER_LEVEL,
  }
}

export function slotKey(s: Slot): string {
  return `${s.aisle}|${s.unit}|${s.side}|${s.level}|${s.index}`
}

/** Centro 3D del DVD (de frente, la carátula mira hacia el pasillo). */
export function slotPosition(s: Slot, aisle: Aisle): { x: number; y: number; z: number } {
  const pitch = (aisle.unitLen - 0.16) / PER_LEVEL
  return {
    x: aisle.x + s.side * (aisle.halfDepth - DVD.thick / 2 - 0.04),
    y: aisle.levels[s.level] + 0.02 + DVD.height / 2,
    z: aisle.z0 + s.unit * aisle.unitLen + 0.08 + (s.index + 0.5) * pitch,
  }
}

/** Dónde se para la maestra para tomar ese DVD (en el pasillo, frente a la repisa). */
export function slotStandPoint(s: Slot, aisle: Aisle): Point {
  const p = slotPosition(s, aisle)
  return { x: aisle.x + s.side * (aisle.halfDepth + 1.0), z: p.z }
}

const FLOOR_NAME = { PB: 'Planta baja', '1': 'Piso 1', '2': 'Piso 2' } as const

export interface Location {
  floor: string
  aisle: string
  aisleName: string
  section?: number
  sectionName?: string
  sectionIcon?: string
  shelf?: number
  label: string
}

export function locate(video: Video, aisles: Aisle[]): Location {
  const aisle = aisles.find((a) => a.id === video.aisle)
  const aisleName = aisle?.name ?? video.aisle
  const slot = slotFor(video, aisles)
  if (!slot) {
    return {
      floor: FLOOR_NAME[video.floor], aisle: video.aisle, aisleName,
      label: `${FLOOR_NAME[video.floor]} · Pasillo ${video.aisle} (${aisleName}) · toma el elevador`,
    }
  }
  const sec = SECTIONS[slot.aisle]?.[slot.unit]
  return {
    floor: FLOOR_NAME.PB, aisle: slot.aisle, aisleName, section: slot.unit + 1, sectionName: sec?.name, sectionIcon: sec?.icon,
    shelf: slot.level + 1,
    label: `Planta baja · Pasillo ${slot.aisle} (${aisleName}) · Sección ${slot.unit + 1} ${sec?.icon ?? ''} ${sec?.name ?? ''} · Estante ${slot.level + 1}`
      .replace(/\s+/g, ' '),
  }
}

/** Búsqueda sin acentos ni mayúsculas, por título, pasillo o etiqueta. */
export function search(query: string, videos = VIDEOS): Video[] {
  const norm = (s: string) => s.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase()
  const q = norm(query.trim())
  if (!q) return videos
  return videos.filter((v) => norm(`${v.title} ${v.tags.join(' ')} pasillo ${v.aisle}`).includes(q))
}

export function mostRequested(videos: Video[], extraLoans: Record<string, number>, n = 6): Video[] {
  return [...videos].sort((a, b) => (b.loans + (extraLoans[b.id] ?? 0)) - (a.loans + (extraLoans[a.id] ?? 0))).slice(0, n)
}

/** Carátulas genéricas por pasillo para el relleno (en la app real cada DVD es un video real). */
export const FILLER_VARIANTS = 6

/** DVDs de relleno: la biblioteca se ve llena aunque el catálogo de ejemplo sea chico. */
export function fillerSlots(aisles: Aisle[], occupied: Set<string>, fill = 0.8): { slot: Slot; variant: number }[] {
  const rnd = seeded(7)
  const out: { slot: Slot; variant: number }[] = []
  for (const a of aisles) {
    for (let unit = 0; unit < a.units; unit++) {
      for (const side of [-1, 1] as const) {
        for (let level = 0; level < a.levels.length; level++) {
          for (let index = 0; index < PER_LEVEL; index++) {
            const slot: Slot = { aisle: a.id, unit, side, level, index }
            const r = rnd()
            const v = rnd()
            if (occupied.has(slotKey(slot)) || r > fill) continue
            out.push({ slot, variant: Math.floor(v * FILLER_VARIANTS) })
          }
        }
      }
    }
  }
  return out
}
