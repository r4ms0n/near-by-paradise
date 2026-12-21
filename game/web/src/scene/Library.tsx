import { Html, useGLTF } from '@react-three/drei'
import { useFrame, type ThreeEvent } from '@react-three/fiber'
import { useEffect, useMemo, useRef, useState } from 'react'
import * as THREE from 'three'
import { followRoute, goInteract, goTake, interact, targetFor } from '../game/actions'
import { DVD, VIDEOS, fillerSlots, slotFor, slotKey, slotPosition, type Slot } from '../game/catalog'
import { COLORS, buildCoverAtlas, buildSignAtlas, paintCoverAtlas, paintSignAtlas } from '../game/covers'
import { LAYOUTS } from '../game/layouts'
import { carriedIds, game, player, useGame } from '../game/store'
import { aimTarget } from './FirstPerson'

const aisles = LAYOUTS.biblioteca_pb.aisles ?? []
const named = VIDEOS.map((v) => ({ v, slot: slotFor(v, aisles) })).filter((e): e is { v: typeof e.v; slot: Slot } => !!e.slot)
const filler = fillerSlots(aisles, new Set(named.map((n) => slotKey(n.slot))))
const aisleOf = (id: string) => aisles.find((a) => a.id === id)!

/**
 * Material con atlas: cada instancia muestra su propia celda del atlas (atributo aCell).
 * Así miles de carátulas distintas se dibujan en un solo draw call.
 */
function atlasMaterial(texture: THREE.Texture, cols: number, rows: number, opts: THREE.MeshStandardMaterialParameters = {}) {
  const m = new THREE.MeshStandardMaterial({ map: texture, roughness: 0.6, ...opts })
  m.onBeforeCompile = (shader) => {
    shader.uniforms.uGrid = { value: new THREE.Vector2(cols, rows) }
    shader.vertexShader = shader.vertexShader
      .replace('#include <common>', '#include <common>\nattribute vec2 aCell;\nuniform vec2 uGrid;')
      .replace('#include <uv_vertex>', '#include <uv_vertex>\n#ifdef USE_MAP\nvMapUv = (vMapUv + aCell) / uGrid;\n#endif')
  }
  return m
}

function useCanvasTexture(build: () => { canvas: HTMLCanvasElement }, repaint: (c: HTMLCanvasElement) => void) {
  const fns = useRef({ build, repaint })
  const tex = useMemo(() => {
    const t = new THREE.CanvasTexture(fns.current.build().canvas)
    t.colorSpace = THREE.SRGBColorSpace
    t.anisotropy = 8
    return t
  }, [])
  useEffect(() => {
    // las fuentes llegan después: se vuelve a pintar una vez con Nunito
    let alive = true
    document.fonts?.ready.then(() => {
      if (!alive) return
      fns.current.repaint(tex.image as HTMLCanvasElement)
      tex.needsUpdate = true
    })
    return () => {
      alive = false
    }
  }, [tex])
  return tex
}

/** Todos los DVDs de la planta baja: caja + carátula de frente, en 2 mallas instanciadas. */
export function Dvds() {
  const coverRef = useRef<THREE.InstancedMesh>(null)
  const caseRef = useRef<THREE.InstancedMesh>(null)
  const carried = useGame((s) => carriedIds(s).join(','))
  const atlas = useMemo(() => buildCoverAtlas(), [])
  const tex = useCanvasTexture(() => atlas, (c) => paintCoverAtlas(c, atlas.cellOf, atlas.fillerCell))
  const total = named.length + filler.length
  const coverGeom = useMemo(() => {
    const g = new THREE.PlaneGeometry(DVD.width * 0.92, DVD.height * 0.94)
    const cells = new Float32Array(total * 2)
    const cellXY = (cell: number) => [cell % atlas.cols, atlas.rows - 1 - Math.floor(cell / atlas.cols)]
    named.forEach((n, i) => cells.set(cellXY(atlas.cellOf.get(n.v.id)!), i * 2))
    filler.forEach((f, j) => cells.set(cellXY(atlas.fillerCell(f.slot.aisle, f.variant)), (named.length + j) * 2))
    g.setAttribute('aCell', new THREE.InstancedBufferAttribute(cells, 2))
    return g
  }, [atlas, total])
  const coverMat = useMemo(() => atlasMaterial(tex, atlas.cols, atlas.rows), [tex, atlas])
  const caseGeom = useMemo(() => new THREE.BoxGeometry(DVD.thick, DVD.height, DVD.width), [])
  const caseMat = useMemo(() => new THREE.MeshStandardMaterial({ roughness: 0.5 }), [])

  useEffect(() => {
    const covers = coverRef.current!
    const cases = caseRef.current!
    const hidden = new Set(carried ? carried.split(',') : [])
    const m = new THREE.Matrix4()
    const q = new THREE.Quaternion()
    const color = new THREE.Color()
    const zero = new THREE.Vector3(0, 0, 0)
    const one = new THREE.Vector3(1, 1, 1)
    const place = (i: number, slot: Slot, hide: boolean) => {
      const a = aisleOf(slot.aisle)
      const p = slotPosition(slot, a)
      q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), slot.side === 1 ? Math.PI / 2 : -Math.PI / 2)
      m.compose(new THREE.Vector3(p.x + slot.side * (DVD.thick / 2 + 0.003), p.y, p.z), q, hide ? zero : one)
      covers.setMatrixAt(i, m)
      m.compose(new THREE.Vector3(p.x, p.y, p.z), new THREE.Quaternion(), hide ? zero : one)
      cases.setMatrixAt(i, m)
      cases.setColorAt(i, color.set(COLORS[slot.aisle]?.base ?? '#cccccc').multiplyScalar(0.75))
    }
    named.forEach((n, i) => place(i, n.slot, hidden.has(n.v.id)))
    filler.forEach((f, j) => place(named.length + j, f.slot, false))
    for (const mesh of [covers, cases]) {
      mesh.instanceMatrix.needsUpdate = true
      if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true
      mesh.computeBoundingSphere()
    }
    aimTarget.mesh = covers
    aimTarget.videoAt = (i) => (i < named.length ? named[i].v.id : null)
    return () => {
      aimTarget.mesh = null
    }
  }, [carried])

  const onClick = (e: ThreeEvent<MouseEvent>) => {
    e.stopPropagation()
    if (e.delta > 8 || game.get().overlay) return
    const id = e.instanceId
    if (id !== undefined && id < named.length) goTake(named[id].v)
    else game.toast('En la demo solo se pueden tomar los videos del catálogo (los que tienen título en la carátula).')
  }

  return (
    <>
      <instancedMesh ref={caseRef} args={[caseGeom, caseMat, total]} />
      <instancedMesh ref={coverRef} args={[coverGeom, coverMat, total]} onClick={onClick} />
    </>
  )
}

/** Letreros sobre cada sección: ícono, número y nombre (en ambas caras del estante). */
export function SectionSigns() {
  const atlas = useMemo(() => buildSignAtlas(), [])
  const tex = useCanvasTexture(() => atlas, paintSignAtlas)
  const ref = useRef<THREE.InstancedMesh>(null)
  const items = useMemo(() => aisles.flatMap((a) => Array.from({ length: a.units }, (_, u) => [-1, 1].map((side) => ({ a, u, side })))).flat(), [])
  const geom = useMemo(() => {
    const g = new THREE.PlaneGeometry(1.1, 0.55)
    const cells = new Float32Array(items.length * 2)
    items.forEach(({ a, u }, i) => {
      const cell = atlas.cellOf(a.id, u)
      cells.set([cell % atlas.cols, atlas.rows - 1 - Math.floor(cell / atlas.cols)], i * 2)
    })
    g.setAttribute('aCell', new THREE.InstancedBufferAttribute(cells, 2))
    return g
  }, [atlas, items])
  const mat = useMemo(() => atlasMaterial(tex, atlas.cols, atlas.rows, { roughness: 0.8 }), [tex, atlas])

  useEffect(() => {
    const mesh = ref.current!
    const m = new THREE.Matrix4()
    const q = new THREE.Quaternion()
    items.forEach(({ a, u, side }, i) => {
      q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), side === 1 ? Math.PI / 2 : -Math.PI / 2)
      const z = a.z0 + u * a.unitLen + a.unitLen / 2
      m.compose(new THREE.Vector3(a.x + side * 0.006, a.top + 0.5, z), q, new THREE.Vector3(1, 1, 1))
      mesh.setMatrixAt(i, m)
    })
    mesh.instanceMatrix.needsUpdate = true
    mesh.computeBoundingSphere()
  }, [items])

  return <instancedMesh ref={ref} args={[geom, mat, items.length]} />
}

/** DVD buscado: marco que brilla, flecha encima y aro en el piso donde pararse. */
export function TargetDvd() {
  const selected = useGame((s) => s.selected)
  const frame = useRef<THREE.Mesh>(null)
  const arrow = useRef<THREE.Group>(null)
  const ring = useRef<THREE.Mesh>(null)
  const info = useMemo(() => {
    if (!selected) return null
    const slot = slotFor(selected, aisles)
    const stand = targetFor(selected).point
    if (!slot) return { pos: { x: stand.x, y: 0, z: stand.z - 2 }, side: 1, stand, onShelf: false }
    const p = slotPosition(slot, aisleOf(slot.aisle))
    return { pos: p, side: slot.side, stand, onShelf: true }
  }, [selected])

  useFrame((state) => {
    const t = state.clock.elapsedTime
    if (arrow.current && info) arrow.current.position.y = (info.onShelf ? info.pos.y + 0.55 : 4.6) + Math.sin(t * 3) * 0.08
    if (ring.current) ring.current.scale.setScalar(1 + Math.sin(t * 4) * 0.12)
    if (frame.current) (frame.current.material as THREE.MeshBasicMaterial).opacity = 0.55 + Math.sin(t * 6) * 0.35
  })

  if (!info) return null
  return (
    <>
      {info.onShelf && (
        // detrás de la carátula: se ve como un marco brillante alrededor
        <mesh ref={frame} position={[info.pos.x + info.side * (DVD.thick / 2 + 0.0015), info.pos.y, info.pos.z]} rotation={[0, info.side * Math.PI / 2, 0]}>
          <planeGeometry args={[DVD.width + 0.09, DVD.height + 0.09]} />
          <meshBasicMaterial color="#FFC93C" transparent depthWrite={false} toneMapped={false} />
        </mesh>
      )}
      <group ref={arrow} position={[info.onShelf ? info.pos.x + info.side * 0.3 : info.pos.x, 3, info.pos.z]}>
        <mesh rotation={[Math.PI, 0, 0]}>
          <coneGeometry args={[0.09, 0.2, 4]} />
          <meshBasicMaterial color="#FF6B6B" toneMapped={false} />
        </mesh>
      </group>
      <mesh ref={ring} position={[info.stand.x, 0.04, info.stand.z]} rotation={[-Math.PI / 2, 0, 0]}
        onClick={(e) => {
          e.stopPropagation()
          if (Math.hypot(info.stand.x - player.x, info.stand.z - player.z) < 2 && selected) interact(`dvd:${selected.id}`)
          else followRoute()
        }}>
        <ringGeometry args={[0.45, 0.65, 32]} />
        <meshBasicMaterial color="#FFC93C" transparent opacity={0.9} toneMapped={false} />
      </mesh>
    </>
  )
}

/** Ruta luminosa en el piso: puntos que «corren» hacia el destino. */
export function RouteDots() {
  const route = useGame((s) => s.route)
  const ref = useRef<THREE.InstancedMesh>(null)
  const points = useMemo(() => {
    if (!route?.length) return []
    const pts: THREE.Vector3[] = []
    let prev = { x: player.x, z: player.z }
    for (const p of route) {
      const d = Math.hypot(p.x - prev.x, p.z - prev.z)
      const n = Math.max(1, Math.floor(d / 0.55))
      for (let i = 1; i <= n; i++) pts.push(new THREE.Vector3(prev.x + ((p.x - prev.x) * i) / n, 0.04, prev.z + ((p.z - prev.z) * i) / n))
      prev = p
    }
    return pts // se calcula una vez, al elegir el video
  }, [route])

  useFrame((state) => {
    const mesh = ref.current
    if (!mesh || !points.length) return
    const t = state.clock.elapsedTime
    const m = new THREE.Matrix4()
    points.forEach((p, i) => {
      const near = Math.hypot(p.x - player.x, p.z - player.z) < 0.7
      const s = near ? 0 : 0.75 + 0.35 * Math.max(0, Math.sin(t * 6 - i * 0.45))
      m.makeScale(s, s, s).setPosition(p)
      mesh.setMatrixAt(i, m)
    })
    mesh.instanceMatrix.needsUpdate = true
  })

  if (!points.length) return null
  return (
    <instancedMesh key={points.length} ref={ref} args={[undefined, undefined, points.length]}>
      <cylinderGeometry args={[0.13, 0.13, 0.03, 12]} />
      <meshBasicMaterial color="#FFC93C" toneMapped={false} />
    </instancedMesh>
  )
}

/** Rosi, la bibliotecaria: sigue a la maestra con la mirada, saluda y habla en un globo. */
export function Librarian() {
  const { scene } = useGLTF('/models/bibliotecaria.glb')
  const npc = LAYOUTS.biblioteca_pb.npc?.bibliotecaria
  const parts = useMemo(() => {
    const g = (n: string) => scene.getObjectByName(n)!
    scene.traverse((o) => ((o as THREE.Mesh).isMesh ? (o.castShadow = true) : null))
    const body = g('body')
    return { head: g('head'), armR: g('arm_R'), armL: g('arm_L'), body, bodyY: body.position.y }
  }, [scene])
  const says = useGame((s) => s.rosiSays)
  const [bubble, setBubble] = useState<string | null>(null)
  const waveUntil = useRef(0)

  useEffect(() => {
    if (!says) return
    setBubble(says.text)
    waveUntil.current = performance.now() + 1600
    const id = window.setTimeout(() => setBubble(null), Math.max(4500, says.text.length * 70))
    return () => window.clearTimeout(id)
  }, [says])

  // saluda la primera vez que la maestra se acerca
  const greeted = useRef(false)
  useFrame((state, dt) => {
    if (!npc) return
    const t = state.clock.elapsedTime
    const dx = player.x - npc.x
    const dz = player.z - npc.z
    const d = Math.hypot(dx, dz)
    const k = 1 - Math.exp(-dt * 5)
    if (d < 5.5 && !greeted.current) {
      greeted.current = true
      const s = game.get()
      if (s.pending.length) game.rosi('¡Hola, Maestra Ana! ¿Le anoto esos DVDs?')
      else if (!game.get().rosiSays) game.rosi('¡Hola, Maestra Ana! ¿Qué video buscamos hoy?')
    }
    if (d > 9) greeted.current = false
    const look = d < 10 ? Math.max(-1, Math.min(1, Math.atan2(dx, dz))) : Math.sin(t * 0.4) * 0.3
    parts.head.rotation.y += (look - parts.head.rotation.y) * k
    parts.head.rotation.x = Math.sin(t * 1.4) * 0.03
    const waving = performance.now() < waveUntil.current
    parts.armR.rotation.z += ((waving ? -2.5 + Math.sin(t * 14) * 0.35 : 0) - parts.armR.rotation.z) * k * 2
    // escribe en la computadora/registro cuando no saluda
    parts.armL.rotation.x += ((waving ? 0 : -0.7 + Math.sin(t * 9) * 0.06) - parts.armL.rotation.x) * k
    parts.body.position.y = parts.bodyY + Math.sin(t * 2) * 0.01
  })

  if (!npc) return null
  return (
    // sobre una tarima detrás del mostrador para que se le vea medio cuerpo
    <group position={[npc.x, 0.28, npc.z]} rotation={[0, npc.yaw, 0]} scale={1}
      onClick={(e) => {
        e.stopPropagation()
        if (e.delta > 8) return
        goInteract('mostrador')
      }}>
      <primitive object={scene} />
      {bubble && (
        <Html position={[0, 2.75, 0]} center distanceFactor={7} zIndexRange={[10, 0]}>
          <div className="bubble3d">{bubble}</div>
        </Html>
      )}
    </group>
  )
}

useGLTF.preload('/models/bibliotecaria.glb')

/** Nombre corto para el panel: «A · Números». */
export const aisleLabel = (id: string) => `${id} · ${COLORS[id]?.name ?? ''}`
