import { describe, expect, it } from 'vitest'
import {
  PER_LEVEL, VIDEOS, fillerSlots, locate, mostRequested, search, slotFor, slotKey, slotPosition, slotStandPoint,
} from './catalog'
import { LAYOUTS } from './layouts'
import { NavGrid, blockedAt } from './nav'

const lib = LAYOUTS.biblioteca_pb
const aisles = lib.aisles!

describe('ubicaciones', () => {
  const pb = VIDEOS.filter((v) => v.floor === 'PB')

  it('cada video de planta baja tiene un lugar único y válido', () => {
    const keys = new Set<string>()
    for (const v of pb) {
      const s = slotFor(v, aisles)!
      expect(s, v.title).not.toBeNull()
      const a = aisles.find((x) => x.id === s.aisle)!
      expect(s.unit).toBeLessThan(a.units)
      expect(s.level).toBeLessThan(a.levels.length)
      expect(s.index).toBeLessThan(PER_LEVEL)
      keys.add(slotKey(s))
    }
    expect(keys.size).toBe(pb.length)
  })

  it('la ubicación es estable (misma entrada, misma salida)', () => {
    for (const v of pb) expect(slotFor(v, aisles)).toEqual(slotFor(v, aisles))
  })

  it('el DVD queda dentro del estante y el punto para tomarlo es caminable y alcanzable', () => {
    const grid = new NavGrid(lib.obstacles, lib.bounds)
    for (const v of pb) {
      const s = slotFor(v, aisles)!
      const a = aisles.find((x) => x.id === s.aisle)!
      const p = slotPosition(s, a)
      expect(Math.abs(p.x - a.x)).toBeLessThan(a.halfDepth)
      expect(s.level, 'nunca en la repisa del piso').toBeGreaterThan(0)
      expect(p.z).toBeGreaterThan(a.z0)
      expect(p.z).toBeLessThan(a.z1)
      const stand = slotStandPoint(s, a)
      expect(blockedAt(lib.obstacles, lib.bounds, stand.x, stand.z), v.title).toBe(false)
      expect(grid.findPath(lib.spawn, stand), v.title).not.toBeNull()
    }
  })

  it('arma la etiqueta legible', () => {
    const v = VIDEOS.find((x) => x.title === 'Instrumentos del mundo')!
    const loc = locate(v, aisles)
    expect(loc.label).toMatch(/^Planta baja · Pasillo C \(Música\) · Sección \d \S+ \S+ · Estante \d$/)
    expect(loc.sectionName).toBeTruthy()
    expect(loc.sectionIcon).toBeTruthy()
    const up = VIDEOS.find((x) => x.floor === '1')!
    expect(locate(up, aisles).label).toContain('toma el elevador')
  })

  it('el relleno no ocupa los lugares de los videos del catálogo', () => {
    const occupied = new Set(pb.map((v) => slotKey(slotFor(v, aisles)!)))
    const filler = fillerSlots(aisles, occupied)
    expect(filler.length).toBeGreaterThan(1500)
    expect(filler.some((f) => occupied.has(slotKey(f.slot)))).toBe(false)
  })
})

describe('búsqueda y más pedidos', () => {
  it('ignora acentos y mayúsculas', () => {
    expect(search('musica').map((v) => v.aisle)).toContain('C')
    expect(search('POR QUE LLUEVE')[0]?.title).toBe('¿Por qué llueve?')
  })
  it('busca por pasillo y etiqueta', () => {
    expect(search('pasillo f').every((v) => v.aisle === 'F')).toBe(true)
    expect(search('cuentos').length).toBeGreaterThan(0)
  })
  it('los préstamos de la sesión suben un video en «Más pedidos»', () => {
    const last = [...VIDEOS].sort((a, b) => a.loans - b.loans)[0]
    expect(mostRequested(VIDEOS, {})[0].id).not.toBe(last.id)
    expect(mostRequested(VIDEOS, { [last.id]: 1000 })[0].id).toBe(last.id)
  })
})
