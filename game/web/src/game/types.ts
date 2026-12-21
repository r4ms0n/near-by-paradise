/** Formato de los layouts que genera Blender (game/blender/lib/nbp.py → src/generated). */

export type Rect = [x0: number, z0: number, x1: number, z1: number]
export type Circle = [x: number, z: number, r: number]

export interface Obstacles {
  rects: Rect[]
  circles: Circle[]
}

export interface Point {
  x: number
  z: number
}

export interface InteractPoint extends Point {
  label: string
}

export interface Aisle {
  id: string
  name: string
  color: string
  x: number
  z0: number
  z1: number
  units: number
  unitLen: number
  halfDepth: number
  levels: number[]
  top: number
}

export interface ZoneLayout {
  zone: ZoneId
  obstacles: Obstacles
  bounds: [x0: number, z0: number, x1: number, z1: number]
  /** yaw: 0 = mirando hacia -z (primera persona). */
  spawn: Point & { yaw: number }
  interact: Record<string, InteractPoint>
  aisles?: Aisle[]
  doors?: { left: string; right: string; x: number; z: number; openDistance: number }
  elevator?: { left: string; right: string }
  npc?: Record<string, Point & { yaw: number }>
  floor?: string
}

export type ZoneId = 'exterior' | 'biblioteca_pb'
