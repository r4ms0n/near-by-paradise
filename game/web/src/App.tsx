import { Canvas } from '@react-three/fiber'
import { useEffect, useMemo } from 'react'
import { checkLoans, interact } from './game/actions'
import { LAYOUTS } from './game/layouts'
import { game, player, teleport } from './game/store'
import { World } from './scene/World'
import { Hud } from './ui/Hud'

export function App() {
  // celulares y tablets: sin sombras y menos resolución para mantener la fluidez
  const lowPower = useMemo(() => window.matchMedia('(pointer: coarse)').matches, [])

  useEffect(() => {
    const s = LAYOUTS.exterior.spawn
    teleport(s.x, s.z, s.yaw)
    checkLoans()
    const timer = window.setInterval(() => checkLoans(), 15000)
    const down = (e: KeyboardEvent) => {
      if ((e.target as HTMLElement)?.tagName === 'INPUT') return
      if (e.code === 'Escape') game.set({ overlay: null })
      if (e.code === 'KeyE' || e.code === 'Enter') {
        const p = game.get().prompt
        if (p && !game.get().overlay) interact(p.id)
      }
      if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Space'].includes(e.code)) e.preventDefault()
      player.keys.add(e.code)
    }
    const up = (e: KeyboardEvent) => player.keys.delete(e.code)
    const blur = () => player.keys.clear()
    window.addEventListener('keydown', down)
    window.addEventListener('keyup', up)
    window.addEventListener('blur', blur)
    return () => {
      window.clearInterval(timer)
      window.removeEventListener('keydown', down)
      window.removeEventListener('keyup', up)
      window.removeEventListener('blur', blur)
    }
  }, [])

  return (
    <div className="app">
      <Canvas
        flat
        shadows={!lowPower}
        dpr={lowPower ? [1, 1.5] : [1, 2]}
        camera={{ fov: 70, near: 0.05, far: 200, position: [0, 1.62, 47] }}
      >
        <World shadows={!lowPower} />
      </Canvas>
      <Hud touch={lowPower} />
    </div>
  )
}
