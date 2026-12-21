import { useFrame, useThree } from '@react-three/fiber'
import { useEffect, useMemo, useRef } from 'react'
import * as THREE from 'three'
import { EYE, changeZone } from '../game/actions'
import { videoById } from '../game/catalog'
import { drawCover } from '../game/covers'
import { LAYOUTS } from '../game/layouts'
import { blockedAt } from '../game/nav'
import { carriedIds, game, player, useGame } from '../game/store'
import { aim, proximityPrompt } from './proximity'

const SPEED = 3.6
const TURN_SPEED = 1.9
const LOOK = 0.0042
const AIM_RANGE = 2.9

/** Malla instanciada de carátulas y cómo traducir instanceId → id de video (la registra Library). */
export const aimTarget = { mesh: null as THREE.InstancedMesh | null, videoAt: (_i: number): string | null => null }
/** Rectángulo en pantalla de la computadora (lo usa la interfaz para dibujarse encima del monitor). */
export const pcScreen = { el: null as HTMLElement | null }

const angleDiff = (a: number, b: number) => Math.atan2(Math.sin(b - a), Math.cos(b - a))

export function FirstPerson() {
  const { camera, gl, scene, size } = useThree()
  const cam = camera as THREE.PerspectiveCamera
  const phase = useRef(0)
  const lastCheck = useRef(0)
  const lastAim = useRef(0)
  const ray = useMemo(() => new THREE.Raycaster(), [])
  const tmp = useMemo(() => ({
    pos: new THREE.Vector3(), quat: new THREE.Quaternion(), euler: new THREE.Euler(0, 0, 0, 'YXZ'),
    box: new THREE.Box3(), v: new THREE.Vector3(), m: new THREE.Matrix4(), up: new THREE.Vector3(0, 1, 0),
  }), [])

  // mirar arrastrando (mouse o dedo)
  useEffect(() => {
    const el = gl.domElement
    let id: number | null = null
    let lx = 0
    let ly = 0
    const down = (e: PointerEvent) => {
      if (game.get().overlay) return
      id = e.pointerId
      lx = e.clientX
      ly = e.clientY
    }
    const move = (e: PointerEvent) => {
      if (e.pointerId !== id || game.get().overlay) return
      const dx = e.clientX - lx
      const dy = e.clientY - ly
      lx = e.clientX
      ly = e.clientY
      const k = e.pointerType === 'touch' ? 1.35 : 1
      player.yaw -= dx * LOOK * k
      player.pitch = Math.max(-1.1, Math.min(0.95, player.pitch - dy * LOOK * k))
      if (Math.abs(dx) + Math.abs(dy) > 1) {
        player.faceYaw = null
        player.facePitch = null
      }
    }
    const up = (e: PointerEvent) => {
      if (e.pointerId === id) id = null
    }
    el.addEventListener('pointerdown', down)
    window.addEventListener('pointermove', move)
    window.addEventListener('pointerup', up)
    window.addEventListener('pointercancel', up)
    return () => {
      el.removeEventListener('pointerdown', down)
      window.removeEventListener('pointermove', move)
      window.removeEventListener('pointerup', up)
      window.removeEventListener('pointercancel', up)
    }
  }, [gl])

  useFrame((state, rawDt) => {
    const dt = Math.min(rawDt, 0.05)
    const s = game.get()
    const layout = LAYOUTS[s.zone]
    const blocked = (x: number, z: number) => blockedAt(layout.obstacles, layout.bounds, x, z)
    const busy = s.overlay !== null || s.fading
    let dx = 0
    let dz = 0

    if (!busy) {
      const k = player.keys
      const fwd = (k.has('KeyW') || k.has('ArrowUp') ? 1 : 0) - (k.has('KeyS') || k.has('ArrowDown') ? 1 : 0) - player.joy.y
      const strafe = (k.has('KeyD') ? 1 : 0) - (k.has('KeyA') ? 1 : 0) + player.joy.x
      const turn = (k.has('ArrowLeft') ? 1 : 0) - (k.has('ArrowRight') ? 1 : 0)
      if (turn) {
        player.yaw += turn * TURN_SPEED * dt
        player.faceYaw = null
      }
      if (Math.abs(fwd) > 0.05 || Math.abs(strafe) > 0.05) {
        player.path = []
        player.onArrive = null
        const len = Math.max(1, Math.hypot(fwd, strafe))
        const sy = Math.sin(player.yaw)
        const cy = Math.cos(player.yaw)
        dx = ((-sy * fwd + cy * strafe) / len) * SPEED * dt
        dz = ((-cy * fwd - sy * strafe) / len) * SPEED * dt
      } else if (player.path.length) {
        const next = player.path[0]
        const vx = next.x - player.x
        const vz = next.z - player.z
        const d = Math.hypot(vx, vz)
        const step = SPEED * 1.15 * dt
        if (d <= step) {
          player.x = next.x
          player.z = next.z
          player.path.shift()
          if (!player.path.length && player.onArrive) {
            const cb = player.onArrive
            player.onArrive = null
            cb()
          }
        } else {
          dx = (vx / d) * step
          dz = (vz / d) * step
          // la vista gira sola hacia donde camina
          player.yaw += angleDiff(player.yaw, Math.atan2(-vx, -vz)) * Math.min(1, dt * 5)
          player.pitch += (-0.08 - player.pitch) * Math.min(1, dt * 3)
        }
      }
    }

    if (dx || dz) {
      const nx = player.x + dx
      const nz = player.z + dz
      if (!blocked(nx, nz)) {
        player.x = nx
        player.z = nz
      } else if (!blocked(nx, player.z)) player.x = nx
      else if (!blocked(player.x, nz)) player.z = nz
    }
    player.moving = Boolean(dx || dz)

    // girar la vista hacia lo que se va a usar (al llegar, o hacia Rosi al hablarle)
    const npc = layout.npc?.bibliotecaria
    if (s.overlay === 'mostrador' && npc) {
      player.faceYaw = Math.atan2(-(npc.x - player.x), -(npc.z - player.z))
      player.facePitch = 0.12
    }
    if (!player.path.length && player.faceYaw !== null) {
      const d = angleDiff(player.yaw, player.faceYaw)
      player.yaw += d * Math.min(1, dt * 6)
      if (player.facePitch !== null) player.pitch += (player.facePitch - player.pitch) * Math.min(1, dt * 6)
      if (Math.abs(d) < 0.01 && s.overlay !== 'mostrador') {
        player.faceYaw = null
        player.facePitch = null
      }
    }

    // pose de la cámara: ojos de la maestra, o frente al monitor cuando usa la computadora
    phase.current += dt * (player.moving ? 10 : 0)
    const bob = player.moving ? Math.sin(phase.current) * 0.035 : 0
    tmp.pos.set(player.x, EYE + bob, player.z)
    tmp.euler.set(player.pitch, player.yaw, 0, 'YXZ')
    tmp.quat.setFromEuler(tmp.euler)
    const portrait = size.width < size.height
    const fov = portrait ? 82 : 70
    if (cam.fov !== fov) {
      cam.fov = fov
      cam.updateProjectionMatrix()
    }
    const screen = s.overlay === 'pc' ? scene.getObjectByName('pc_screen') : undefined
    if (screen) {
      tmp.box.setFromObject(screen)
      const c = tmp.box.getCenter(tmp.v)
      const w = tmp.box.max.x - tmp.box.min.x
      const h = tmp.box.max.y - tmp.box.min.y
      const tanV = Math.tan(THREE.MathUtils.degToRad(fov / 2))
      // la pantalla ocupa ~2/3 de la vista: se ven el monitor y el mostrador alrededor
      const d = Math.max((h * 1.55) / 2 / tanV, (w * 1.4) / 2 / (tanV * cam.aspect))
      tmp.pos.set(c.x, c.y, tmp.box.max.z + d)
      tmp.m.lookAt(tmp.pos, c, tmp.up)
      tmp.quat.setFromRotationMatrix(tmp.m)
    }
    const k = 1 - Math.exp(-dt * (screen ? 6 : 14))
    if (state.clock.elapsedTime < 0.2 || s.fading) {
      cam.position.copy(tmp.pos)
      cam.quaternion.copy(tmp.quat)
    } else {
      cam.position.lerp(tmp.pos, k)
      cam.quaternion.slerp(tmp.quat, k)
    }

    // la interfaz de la computadora se dibuja exactamente sobre la pantalla del monitor
    if (screen && pcScreen.el) {
      cam.updateMatrixWorld()
      const corners = [
        new THREE.Vector3(tmp.box.min.x, tmp.box.max.y, tmp.box.max.z),
        new THREE.Vector3(tmp.box.max.x, tmp.box.min.y, tmp.box.max.z),
      ].map((p) => p.project(cam))
      const x0 = ((corners[0].x + 1) / 2) * size.width
      const y0 = ((1 - corners[0].y) / 2) * size.height
      const x1 = ((corners[1].x + 1) / 2) * size.width
      const y1 = ((1 - corners[1].y) / 2) * size.height
      // en pantallas chicas (celular vertical) el monitor no alcanza: se usa a pantalla completa
      const compact = y1 - y0 < 340 || x1 - x0 < 520
      const st = pcScreen.el.style
      pcScreen.el.dataset.compact = String(compact)
      if (compact) {
        st.left = st.top = st.width = st.height = ''
      } else {
        st.left = `${x0}px`
        st.top = `${y0}px`
        st.width = `${x1 - x0}px`
        st.height = `${y1 - y0}px`
      }
    }

    // salidas automáticas
    if (!busy) {
      const door = layout.interact.biblioteca
      const exit = layout.interact.salida
      if (s.zone === 'exterior' && door && player.z < door.z + 0.15 && Math.abs(player.x - door.x) < 1.4) {
        changeZone('biblioteca_pb')
      } else if (s.zone === 'biblioteca_pb' && exit && player.z > exit.z - 0.15 && Math.abs(player.x - exit.x) < 1.6) {
        if (s.pending.length) {
          player.z = exit.z - 1
          player.path = []
          game.toast('Antes de salir, pide a Rosi que anote tu préstamo.')
          game.rosi('¡Maestra! Le anoto esos DVDs antes de que se vaya.')
        } else {
          changeZone('exterior', { x: 0, z: 5.2, yaw: Math.PI })
        }
      }
    }

    // ¿qué DVD está en la mira? (unas 7 veces por segundo)
    const t = state.clock.elapsedTime
    if (t - lastAim.current > 0.14) {
      lastAim.current = t
      aim.videoId = null
      if (!busy && aimTarget.mesh && s.zone === 'biblioteca_pb') {
        ray.setFromCamera(new THREE.Vector2(0, 0), cam)
        ray.far = AIM_RANGE
        const hit = ray.intersectObject(aimTarget.mesh, false)[0]
        if (hit?.instanceId !== undefined) aim.videoId = aimTarget.videoAt(hit.instanceId)
      }
    }
    if (t - lastCheck.current > 0.2) {
      lastCheck.current = t
      const p = proximityPrompt()
      const cur = game.get().prompt
      if (p?.id !== cur?.id || p?.label !== cur?.label) game.set({ prompt: p })
    }
  })

  return <HandDvds />
}

const coverTex = new Map<string, THREE.CanvasTexture>()
function textureFor(id: string): THREE.CanvasTexture | null {
  const v = videoById(id)
  if (!v) return null
  let tex = coverTex.get(id)
  if (!tex) {
    const c = document.createElement('canvas')
    c.width = 160
    c.height = 224
    drawCover(c.getContext('2d')!, 0, 0, 160, 224, v.aisle, v.emoji, v.title)
    tex = new THREE.CanvasTexture(c)
    tex.colorSpace = THREE.SRGBColorSpace
    coverTex.set(id, tex)
  }
  return tex
}

/** Los DVDs que lleva la maestra, abajo a la derecha de la vista. */
function HandDvds() {
  const carried = useGame((s) => carriedIds(s).join(','))
  const group = useRef<THREE.Group>(null)
  const { camera } = useThree()
  const ids = carried ? carried.split(',') : []
  const offset = useMemo(() => new THREE.Vector3(), [])

  useFrame((state) => {
    const g = group.current
    if (!g) return
    const s = game.get()
    const hide = s.overlay !== null || s.fading
    const sway = player.moving ? Math.sin(state.clock.elapsedTime * 10) * 0.01 : 0
    offset.set(0.36, -0.34 + sway + (hide ? -0.6 : 0), -0.62)
    g.position.copy(offset.applyQuaternion(camera.quaternion).add(camera.position))
    g.quaternion.copy(camera.quaternion)
  })

  if (!ids.length) return null
  return (
    <group ref={group}>
      {ids.slice(-4).map((id, i, arr) => {
        const tex = textureFor(id)
        const depth = arr.length - 1 - i
        return (
          <group key={id} position={[-depth * 0.035, depth * 0.03, -depth * 0.02]} rotation={[0.08, -0.32, 0.05]}>
            {/* se dibujan encima de todo para no atravesar estantes al acercarse */}
            <mesh renderOrder={20 + i * 2}>
              <boxGeometry args={[0.2, 0.28, 0.025]} />
              <meshBasicMaterial color="#e9e4da" depthTest={false} />
            </mesh>
            <mesh position={[0, 0, 0.0131]} renderOrder={21 + i * 2}>
              <planeGeometry args={[0.2, 0.28]} />
              <meshBasicMaterial map={tex ?? undefined} toneMapped={false} depthTest={false} />
            </mesh>
          </group>
        )
      })}
    </group>
  )
}
