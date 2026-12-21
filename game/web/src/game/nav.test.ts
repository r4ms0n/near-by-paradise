import { describe, expect, it } from 'vitest'
import { LAYOUTS } from './layouts'
import { NavGrid, blockedAt, pathLength } from './nav'
import type { Point } from './types'

const lib = LAYOUTS.biblioteca_pb
const ext = LAYOUTS.exterior

function walkable(grid: NavGrid, from: Point, path: Point[]) {
  let prev = from
  for (const p of path) {
    expect(grid.lineOfSight(prev, p), `tramo ${JSON.stringify(prev)} → ${JSON.stringify(p)}`).toBe(true)
    prev = p
  }
}

describe('blockedAt', () => {
  it('bloquea dentro de un estante y libera el pasillo', () => {
    const a = lib.aisles![0]
    expect(blockedAt(lib.obstacles, lib.bounds, a.x, (a.z0 + a.z1) / 2)).toBe(true)
    expect(blockedAt(lib.obstacles, lib.bounds, a.x + 2.5, (a.z0 + a.z1) / 2)).toBe(false)
  })
  it('bloquea fuera de los límites', () => {
    expect(blockedAt(lib.obstacles, lib.bounds, 100, 0)).toBe(true)
  })
})

describe('NavGrid en la biblioteca', () => {
  const grid = new NavGrid(lib.obstacles, lib.bounds)

  it('los puntos de aparición e interacción son alcanzables', () => {
    const spawn = lib.spawn
    for (const [id, p] of Object.entries(lib.interact)) {
      const path = grid.findPath(spawn, p)
      expect(path, id).not.toBeNull()
      walkable(grid, spawn, path!)
    }
  })

  it('rodea los estantes en lugar de atravesarlos', () => {
    const a = lib.aisles![2]
    const from = { x: a.x - 2.4, z: a.z0 + 2 }
    const to = { x: a.x + 2.4, z: a.z0 + 2 }
    const path = grid.findPath(from, to)!
    expect(path).not.toBeNull()
    walkable(grid, from, path)
    // da la vuelta por el extremo del estante: más largo que la línea recta
    expect(pathLength(from, path)).toBeGreaterThan(Math.hypot(to.x - from.x, to.z - from.z) + 2)
  })

  it('acerca el destino a la celda libre más cercana si se pide un punto bloqueado', () => {
    const a = lib.aisles![0]
    const path = grid.findPath(lib.spawn, { x: a.x, z: (a.z0 + a.z1) / 2 })
    expect(path).not.toBeNull()
    const end = path![path!.length - 1]
    expect(blockedAt(lib.obstacles, lib.bounds, end.x, end.z)).toBe(false)
  })
})

describe('NavGrid en el exterior', () => {
  const grid = new NavGrid(ext.obstacles, ext.bounds)
  it('de la entrada del jardín a la puerta de la biblioteca', () => {
    const path = grid.findPath(ext.spawn, ext.interact.biblioteca)
    expect(path).not.toBeNull()
    walkable(grid, ext.spawn, path!)
  })
})
