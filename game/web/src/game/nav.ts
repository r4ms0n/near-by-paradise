import type { Obstacles, Point } from './types'

/** Radio del personaje para colisiones y rutas. */
export const PLAYER_RADIUS = 0.38

/** ¿El círculo del personaje en (x, z) choca con algo o sale de los límites? */
export function blockedAt(
  obstacles: Obstacles,
  bounds: [number, number, number, number],
  x: number,
  z: number,
  r = PLAYER_RADIUS,
): boolean {
  const [bx0, bz0, bx1, bz1] = bounds
  if (x - r < bx0 || x + r > bx1 || z - r < bz0 || z + r > bz1) return true
  for (const [x0, z0, x1, z1] of obstacles.rects) {
    const cx = Math.max(x0, Math.min(x, x1))
    const cz = Math.max(z0, Math.min(z, z1))
    if ((x - cx) ** 2 + (z - cz) ** 2 < r * r) return true
  }
  for (const [cx, cz, cr] of obstacles.circles) {
    if ((x - cx) ** 2 + (z - cz) ** 2 < (r + cr) ** 2) return true
  }
  return false
}

/** Rejilla de navegación precalculada a partir del layout de Blender. */
export class NavGrid {
  readonly cols: number
  readonly rows: number
  private readonly blocked: Uint8Array

  constructor(
    readonly obstacles: Obstacles,
    readonly bounds: [number, number, number, number],
    readonly cell = 0.35,
  ) {
    const [x0, z0, x1, z1] = bounds
    this.cols = Math.ceil((x1 - x0) / cell)
    this.rows = Math.ceil((z1 - z0) / cell)
    this.blocked = new Uint8Array(this.cols * this.rows)
    for (let r = 0; r < this.rows; r++) {
      for (let c = 0; c < this.cols; c++) {
        const p = this.center(c, r)
        this.blocked[r * this.cols + c] = blockedAt(obstacles, bounds, p.x, p.z) ? 1 : 0
      }
    }
  }

  center(c: number, r: number): Point {
    return { x: this.bounds[0] + (c + 0.5) * this.cell, z: this.bounds[1] + (r + 0.5) * this.cell }
  }

  toCell(p: Point): [number, number] {
    const c = Math.floor((p.x - this.bounds[0]) / this.cell)
    const r = Math.floor((p.z - this.bounds[1]) / this.cell)
    return [Math.min(this.cols - 1, Math.max(0, c)), Math.min(this.rows - 1, Math.max(0, r))]
  }

  isFree(c: number, r: number): boolean {
    return c >= 0 && r >= 0 && c < this.cols && r < this.rows && this.blocked[r * this.cols + c] === 0
  }

  /** Celda libre más cercana (búsqueda en anchura). */
  nearestFree(p: Point): [number, number] | null {
    const [sc, sr] = this.toCell(p)
    if (this.isFree(sc, sr)) return [sc, sr]
    const seen = new Uint8Array(this.cols * this.rows)
    const queue: [number, number][] = [[sc, sr]]
    seen[sr * this.cols + sc] = 1
    for (let i = 0; i < queue.length; i++) {
      const [c, r] = queue[i]
      for (const [dc, dr] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
        const nc = c + dc
        const nr = r + dr
        if (nc < 0 || nr < 0 || nc >= this.cols || nr >= this.rows || seen[nr * this.cols + nc]) continue
        if (this.isFree(nc, nr)) return [nc, nr]
        seen[nr * this.cols + nc] = 1
        queue.push([nc, nr])
      }
    }
    return null
  }

  /** ¿Se puede caminar en línea recta de a a b sin chocar? */
  lineOfSight(a: Point, b: Point): boolean {
    const d = Math.hypot(b.x - a.x, b.z - a.z)
    const steps = Math.max(1, Math.ceil(d / (this.cell * 0.4)))
    for (let i = 0; i <= steps; i++) {
      const t = i / steps
      if (blockedAt(this.obstacles, this.bounds, a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t)) return false
    }
    return true
  }

  /** A* en 8 direcciones + suavizado por línea de vista. Devuelve los puntos a recorrer (sin el inicio). */
  findPath(from: Point, to: Point): Point[] | null {
    const start = this.nearestFree(from)
    const goal = this.nearestFree(to)
    if (!start || !goal) return null
    const goalPoint = this.isFree(...this.toCell(to)) ? to : this.center(...goal)
    const idx = (c: number, r: number) => r * this.cols + c
    const n = this.cols * this.rows
    const g = new Float32Array(n).fill(Infinity)
    const came = new Int32Array(n).fill(-1)
    const closed = new Uint8Array(n)
    const h = (c: number, r: number) => {
      const dx = Math.abs(c - goal[0])
      const dz = Math.abs(r - goal[1])
      return dx + dz + (Math.SQRT2 - 2) * Math.min(dx, dz)
    }
    const open = new MinHeap()
    const s = idx(...start)
    g[s] = 0
    open.push(s, h(...start))
    const target = idx(...goal)
    const dirs: [number, number, number][] = [
      [1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1],
      [1, 1, Math.SQRT2], [1, -1, Math.SQRT2], [-1, 1, Math.SQRT2], [-1, -1, Math.SQRT2],
    ]
    while (open.size) {
      const cur = open.pop()
      if (cur === target) break
      if (closed[cur]) continue
      closed[cur] = 1
      const c = cur % this.cols
      const r = (cur - c) / this.cols
      for (const [dc, dr, cost] of dirs) {
        const nc = c + dc
        const nr = r + dr
        if (!this.isFree(nc, nr)) continue
        if (dc && dr && (!this.isFree(c + dc, r) || !this.isFree(c, r + dr))) continue // no cortar esquinas
        const ni = idx(nc, nr)
        const ng = g[cur] + cost
        if (ng < g[ni]) {
          g[ni] = ng
          came[ni] = cur
          open.push(ni, ng + h(nc, nr))
        }
      }
    }
    if (target !== s && came[target] === -1) return null
    const cells: Point[] = []
    for (let i = target; i !== -1 && i !== s; i = came[i]) {
      const c = i % this.cols
      cells.push(this.center(c, (i - c) / this.cols))
    }
    cells.reverse()
    if (cells.length) cells[cells.length - 1] = goalPoint
    else cells.push(goalPoint)
    return this.smooth(from, cells)
  }

  private smooth(from: Point, pts: Point[]): Point[] {
    const out: Point[] = []
    let anchor = from
    let i = 0
    while (i < pts.length) {
      let j = pts.length - 1
      while (j > i && !this.lineOfSight(anchor, pts[j])) j--
      out.push(pts[j])
      anchor = pts[j]
      i = j + 1
    }
    return out
  }
}

class MinHeap {
  private ids: number[] = []
  private keys: number[] = []
  get size() {
    return this.ids.length
  }
  push(id: number, key: number) {
    this.ids.push(id)
    this.keys.push(key)
    let i = this.ids.length - 1
    while (i > 0) {
      const p = (i - 1) >> 1
      if (this.keys[p] <= this.keys[i]) break
      this.swap(i, p)
      i = p
    }
  }
  pop(): number {
    const top = this.ids[0]
    const lastId = this.ids.pop()!
    const lastKey = this.keys.pop()!
    if (this.ids.length) {
      this.ids[0] = lastId
      this.keys[0] = lastKey
      let i = 0
      for (;;) {
        const l = 2 * i + 1
        const r = l + 1
        let m = i
        if (l < this.ids.length && this.keys[l] < this.keys[m]) m = l
        if (r < this.ids.length && this.keys[r] < this.keys[m]) m = r
        if (m === i) break
        this.swap(i, m)
        i = m
      }
    }
    return top
  }
  private swap(a: number, b: number) {
    ;[this.ids[a], this.ids[b]] = [this.ids[b], this.ids[a]]
    ;[this.keys[a], this.keys[b]] = [this.keys[b], this.keys[a]]
  }
}

export function pathLength(from: Point, path: Point[]): number {
  let len = 0
  let prev = from
  for (const p of path) {
    len += Math.hypot(p.x - prev.x, p.z - prev.z)
    prev = p
  }
  return len
}
