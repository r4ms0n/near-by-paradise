import { useGLTF } from '@react-three/drei'
import { useFrame, type ThreeEvent } from '@react-three/fiber'
import { useEffect, useMemo } from 'react'
import * as THREE from 'three'
import { goInteract, walkTo } from '../game/actions'
import { paintIdleScreen } from '../game/covers'
import { LAYOUTS, MODEL_URL } from '../game/layouts'
import { game, player } from '../game/store'
import type { ZoneId } from '../game/types'

/** Nombre de malla de Blender → punto de interacción. */
const CLICKABLE: Record<string, string> = {
  pc_monitor: 'pc', pc_screen: 'pc', registro_libro: 'mostrador', elev_L: 'elevador', elev_R: 'elevador',
}

function interactionFor(obj: THREE.Object3D | null): string | null {
  for (let o = obj; o; o = o.parent) if (CLICKABLE[o.name]) return CLICKABLE[o.name]
  return null
}

/** En interiores, techo y muros no proyectan sombra (si no, todo quedaría a oscuras). */
const NO_CAST = /techo|muro|lampara|dintel|piso|pasto|cloud_/

export function Zone({ zone, shadows }: { zone: ZoneId; shadows: boolean }) {
  const { scene } = useGLTF(MODEL_URL[zone])
  const layout = LAYOUTS[zone]

  const nodes = useMemo(() => {
    const byName = (n: string) => scene.getObjectByName(n)
    const many = (prefix: string) => {
      const list: THREE.Object3D[] = []
      scene.traverse((o) => o.name.startsWith(prefix) && !o.name.includes('.') && list.push(o))
      return list
    }
    return {
      doorL: layout.doors ? byName(layout.doors.left) : undefined,
      doorR: layout.doors ? byName(layout.doors.right) : undefined,
      elevL: layout.elevator ? byName(layout.elevator.left) : undefined,
      elevR: layout.elevator ? byName(layout.elevator.right) : undefined,
      screen: byName('pc_screen') as THREE.Mesh | undefined,
      book: byName('registro_libro'),
      trees: many('sway_tree_'),
      swings: many('swing_'),
      clouds: many('cloud_'),
      flag: byName('flag'),
    }
  }, [scene, layout])

  useEffect(() => {
    scene.traverse((o) => {
      const m = o as THREE.Mesh
      if (!m.isMesh) return
      m.castShadow = shadows && !NO_CAST.test(o.name)
      m.receiveShadow = shadows && (o.name.startsWith('static_') || o.name === 'pasto')
    })
  }, [scene, shadows])

  // pantalla de reposo de la computadora del mostrador
  useEffect(() => {
    if (!nodes.screen) return
    const c = document.createElement('canvas')
    c.width = 512
    c.height = 320
    paintIdleScreen(c)
    const tex = new THREE.CanvasTexture(c)
    tex.colorSpace = THREE.SRGBColorSpace
    // la cara frontal del monitor ocupa toda la textura
    const geo = nodes.screen.geometry
    geo.computeBoundingBox()
    const bb = geo.boundingBox!
    const pos = geo.attributes.position
    const uv = new Float32Array(pos.count * 2)
    for (let i = 0; i < pos.count; i++) {
      uv[i * 2] = (pos.getX(i) - bb.min.x) / (bb.max.x - bb.min.x)
      uv[i * 2 + 1] = (pos.getY(i) - bb.min.y) / (bb.max.y - bb.min.y)
    }
    geo.setAttribute('uv', new THREE.BufferAttribute(uv, 2))
    nodes.screen.material = new THREE.MeshBasicMaterial({ map: tex, toneMapped: false })
    document.fonts?.ready.then(() => {
      paintIdleScreen(c)
      tex.needsUpdate = true
    })
  }, [nodes.screen])

  const base = useMemo(() => ({
    elevL: nodes.elevL?.position.x ?? 0,
    elevR: nodes.elevR?.position.x ?? 0,
    bookY: nodes.book?.position.y ?? 0,
  }), [nodes])

  useFrame((state, dt) => {
    const t = state.clock.elapsedTime
    const k = 1 - Math.exp(-dt * 5)
    if (layout.doors && nodes.doorL && nodes.doorR) {
      const d = Math.hypot(player.x - layout.doors.x, player.z - layout.doors.z)
      const open = d < layout.doors.openDistance ? 1.45 : 0
      nodes.doorL.rotation.y += (open - nodes.doorL.rotation.y) * k
      nodes.doorR.rotation.y += (-open - nodes.doorR.rotation.y) * k
    }
    nodes.trees.forEach((tr, i) => {
      tr.rotation.z = Math.sin(t * 0.9 + i * 1.7) * 0.035
      tr.rotation.x = Math.cos(t * 0.7 + i) * 0.025
    })
    nodes.swings.forEach((s, i) => (s.rotation.x = Math.sin(t * 1.7 + i * 1.3) * 0.38))
    if (nodes.flag) nodes.flag.rotation.y = Math.sin(t * 2.2) * 0.18 + Math.sin(t * 5.1) * 0.05
    nodes.clouds.forEach((c, i) => {
      c.position.x += dt * (0.5 + (i % 3) * 0.2)
      if (c.position.x > 60) c.position.x = -60
    })
    if (nodes.elevL && nodes.elevR) {
      const open = performance.now() < game.get().elevatorOpenUntil ? 1.25 : 0
      nodes.elevL.position.x += (base.elevL - open - nodes.elevL.position.x) * k
      nodes.elevR.position.x += (base.elevR + open - nodes.elevR.position.x) * k
    }
    if (nodes.book) {
      const pending = game.get().pending.length > 0
      nodes.book.position.y = base.bookY + (pending ? Math.abs(Math.sin(t * 4)) * 0.08 : 0)
    }
  })

  const onClick = (e: ThreeEvent<MouseEvent>) => {
    e.stopPropagation()
    if (e.delta > 8 || game.get().overlay || game.get().fading) return
    const id = interactionFor(e.object)
    if (id) goInteract(id)
    else walkTo({ x: e.point.x, z: e.point.z }) // piso, puerta o pared: camina hacia ahí
  }

  return <primitive object={scene} onClick={onClick} />
}

useGLTF.preload(MODEL_URL.exterior)
useGLTF.preload(MODEL_URL.biblioteca_pb)
