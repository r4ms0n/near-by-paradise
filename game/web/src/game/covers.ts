import { FILLER_VARIANTS, SECTIONS, VIDEOS, type Video } from './catalog'

/**
 * Carátulas y letreros dibujados en canvas.
 * En la app real la carátula es la miniatura del video (generador de miniaturas, WebP en la NAS);
 * aquí se dibuja con el mismo estilo: color de la categoría, ilustración y título en burbuja.
 */

export const COLORS: Record<string, { base: string; light: string; dark: string; name: string }> = {
  A: { base: '#5BC17F', light: '#D7F2E0', dark: '#0E3B20', name: 'Números' },
  B: { base: '#3DA5F5', light: '#D6ECFD', dark: '#0B3A66', name: 'Letras' },
  C: { base: '#A78BFA', light: '#ECE6FE', dark: '#2A1A66', name: 'Música' },
  D: { base: '#FF9F45', light: '#FFE6CF', dark: '#4A2300', name: 'Ciencia' },
  E: { base: '#FFC93C', light: '#FFF1C4', dark: '#4A3500', name: 'Cuentos' },
  F: { base: '#FF6B6B', light: '#FFDCDC', dark: '#5C1212', name: 'Valores' },
}
const FONT = '"Nunito", "Trebuchet MS", system-ui, sans-serif'
const EMOJI_FONT = '"Apple Color Emoji", "Segoe UI Emoji", "Noto Color Emoji", sans-serif'
const FILLER_EMOJI: Record<string, string[]> = {
  A: ['🔢', '📐', '🧮', '🔟', '🎲', '📊'], B: ['📚', '✏️', '🔠', '📝', '🦉', '💌'], C: ['🎵', '🎺', '🪇', '🎶', '🪈', '🎼'],
  D: ['🔬', '🌍', '🐞', '🌈', '🧲', '🚀'], E: ['📖', '🧚', '🏰', '🦄', '🐻', '👑'], F: ['💛', '🤗', '🌻', '🫶', '🕊️', '🧺'],
}

function roundRect(g: CanvasRenderingContext2D, x: number, y: number, w: number, h: number, r: number) {
  g.beginPath()
  g.roundRect(x, y, w, h, r)
}

function wrap(g: CanvasRenderingContext2D, text: string, maxW: number): string[] {
  const words = text.split(' ')
  const lines: string[] = []
  let cur = ''
  for (const w of words) {
    const t = cur ? `${cur} ${w}` : w
    if (g.measureText(t).width > maxW && cur) {
      lines.push(cur)
      cur = w
    } else cur = t
  }
  if (cur) lines.push(cur)
  return lines.slice(0, 3)
}

/** Dibuja una carátula en el rectángulo (x, y, w, h). Proporción 5:7 aprox. */
export function drawCover(g: CanvasRenderingContext2D, x: number, y: number, w: number, h: number,
  aisle: string, emoji: string, title: string | null) {
  const c = COLORS[aisle] ?? COLORS.B
  const u = w / 100
  g.save()
  g.fillStyle = c.light
  g.fillRect(x, y, w, h)
  // franja superior con la categoría
  g.fillStyle = c.base
  g.fillRect(x, y, w, 15 * u)
  g.fillStyle = c.dark
  g.font = `800 ${8 * u}px ${FONT}`
  g.textAlign = 'left'
  g.textBaseline = 'middle'
  g.fillText(`${aisle} · ${c.name}`, x + 5 * u, y + 7.8 * u)
  g.textAlign = 'right'
  g.fillText('NBP', x + w - 5 * u, y + 7.8 * u)
  // ilustración
  g.textAlign = 'center'
  g.font = `${title ? 52 * u : 62 * u}px ${EMOJI_FONT}`
  g.fillText(emoji, x + w / 2, y + (title ? 55 : 72) * u)
  // título en burbuja (como en el generador de miniaturas)
  if (title) {
    g.font = `800 ${10.5 * u}px ${FONT}`
    const lines = wrap(g, title, w - 18 * u)
    const lh = 12 * u
    const bh = lines.length * lh + 9 * u
    const by = y + h - bh - 6 * u
    roundRect(g, x + 5 * u, by, w - 10 * u, bh, 7 * u)
    g.fillStyle = '#FFFFFF'
    g.fill()
    g.fillStyle = '#2B2D42'
    lines.forEach((l, i) => g.fillText(l, x + w / 2, by + 4.5 * u + lh / 2 + i * lh))
  }
  // borde
  g.strokeStyle = c.base
  g.lineWidth = 2.5 * u
  g.strokeRect(x + 1.25 * u, y + 1.25 * u, w - 2.5 * u, h - 2.5 * u)
  g.restore()
}

/** Atlas de carátulas: un video por celda + variantes genéricas por pasillo. */
export const COVER_CELL = { w: 160, h: 224 }
export const COVER_COLS = 10

export interface CoverAtlas {
  canvas: HTMLCanvasElement
  cols: number
  rows: number
  cellOf: Map<string, number> // id de video → celda
  fillerCell: (aisle: string, variant: number) => number
}

export function buildCoverAtlas(): CoverAtlas {
  const aisles = Object.keys(COLORS)
  const total = VIDEOS.length + aisles.length * FILLER_VARIANTS
  const rows = Math.ceil(total / COVER_COLS)
  const canvas = document.createElement('canvas')
  canvas.width = COVER_COLS * COVER_CELL.w
  canvas.height = rows * COVER_CELL.h
  const cellOf = new Map<string, number>()
  VIDEOS.forEach((v, i) => cellOf.set(v.id, i))
  const fillerCell = (aisle: string, variant: number) => VIDEOS.length + aisles.indexOf(aisle) * FILLER_VARIANTS + variant
  paintCoverAtlas(canvas, cellOf, fillerCell)
  return { canvas, cols: COVER_COLS, rows, cellOf, fillerCell }
}

export function paintCoverAtlas(canvas: HTMLCanvasElement, cellOf: Map<string, number>, fillerCell: (a: string, v: number) => number) {
  const g = canvas.getContext('2d')!
  const at = (cell: number) => [(cell % COVER_COLS) * COVER_CELL.w, Math.floor(cell / COVER_COLS) * COVER_CELL.h] as const
  for (const v of VIDEOS) {
    const [x, y] = at(cellOf.get(v.id)!)
    drawCover(g, x, y, COVER_CELL.w, COVER_CELL.h, v.aisle, v.emoji, v.title)
  }
  for (const a of Object.keys(COLORS)) {
    for (let k = 0; k < FILLER_VARIANTS; k++) {
      const [x, y] = at(fillerCell(a, k))
      drawCover(g, x, y, COVER_CELL.w, COVER_CELL.h, a, FILLER_EMOJI[a][k], null)
    }
  }
}

/** Carátula suelta como imagen (para la computadora y los paneles). */
const urlCache = new Map<string, string>()
export function coverUrl(video: Video): string {
  let url = urlCache.get(video.id)
  if (!url) {
    const c = document.createElement('canvas')
    c.width = 200
    c.height = 280
    drawCover(c.getContext('2d')!, 0, 0, 200, 280, video.aisle, video.emoji, video.title)
    url = c.toDataURL('image/png')
    urlCache.set(video.id, url)
  }
  return url
}

/** Atlas de letreros de sección: ícono grande + número + nombre. */
export const SIGN_CELL = { w: 256, h: 128 }
export const SIGN_COLS = 7

export function buildSignAtlas(): { canvas: HTMLCanvasElement; cols: number; rows: number; cellOf: (aisle: string, unit: number) => number } {
  const aisles = Object.keys(SECTIONS)
  const canvas = document.createElement('canvas')
  canvas.width = SIGN_COLS * SIGN_CELL.w
  canvas.height = aisles.length * SIGN_CELL.h
  const cellOf = (aisle: string, unit: number) => aisles.indexOf(aisle) * SIGN_COLS + unit
  paintSignAtlas(canvas)
  return { canvas, cols: SIGN_COLS, rows: aisles.length, cellOf }
}

export function paintSignAtlas(canvas: HTMLCanvasElement) {
  const g = canvas.getContext('2d')!
  Object.entries(SECTIONS).forEach(([aisle, secs], r) => {
    const c = COLORS[aisle]
    secs.forEach((s, u) => {
      const x = u * SIGN_CELL.w
      const y = r * SIGN_CELL.h
      g.fillStyle = c.base
      g.fillRect(x, y, SIGN_CELL.w, SIGN_CELL.h)
      roundRect(g, x + 8, y + 8, SIGN_CELL.w - 16, SIGN_CELL.h - 16, 22)
      g.fillStyle = '#FFFFFF'
      g.fill()
      g.textBaseline = 'middle'
      g.textAlign = 'center'
      g.font = `64px ${EMOJI_FONT}`
      g.fillText(s.icon, x + 62, y + 66)
      g.fillStyle = c.dark
      g.textAlign = 'left'
      g.font = `800 22px ${FONT}`
      g.fillText(`Sección ${u + 1}`, x + 112, y + 44)
      g.font = `800 ${s.name.length > 10 ? 22 : 28}px ${FONT}`
      g.fillText(s.name, x + 112, y + 80)
    })
  })
}

/** Pantalla de reposo de la computadora del mostrador. */
export function paintIdleScreen(canvas: HTMLCanvasElement) {
  const g = canvas.getContext('2d')!
  const { width: w, height: h } = canvas
  g.fillStyle = '#3DA5F5'
  g.fillRect(0, 0, w, h)
  g.fillStyle = '#FFFFFF'
  g.textAlign = 'center'
  g.textBaseline = 'middle'
  g.font = `${h * 0.28}px ${EMOJI_FONT}`
  g.fillText('🔎', w / 2, h * 0.34)
  g.font = `800 ${h * 0.12}px ${FONT}`
  g.fillText('Catálogo de la biblioteca', w / 2, h * 0.66)
  g.font = `700 ${h * 0.08}px ${FONT}`
  g.fillText('Acércate y toca la pantalla', w / 2, h * 0.82)
}
