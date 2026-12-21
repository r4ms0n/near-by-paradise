import { useProgress } from '@react-three/drei'
import { useEffect, useState } from 'react'
import { advanceDays, followRoute, goInteract, interact, quickTravel, targetFor, walkTo } from '../game/actions'
import { locate, videoById } from '../game/catalog'
import { LAYOUTS, ZONE_NAME } from '../game/layouts'
import { activeLoans, pendingRetos } from '../game/loans'
import { RETOS } from '../game/retos'
import { carriedIds, game, useGame, type GameState } from '../game/store'
import { Joystick } from './Joystick'
import { Mostrador } from './Mostrador'
import { PcScreen } from './PcScreen'
import { Prestamos } from './Prestamos'

interface Objective {
  text: string
  actions: { label: string; run: () => void; primary?: boolean }[]
}

function objectiveFor(s: GameState): Objective {
  const aisles = LAYOUTS.biblioteca_pb.aisles ?? []
  const retos = pendingRetos(s.retos)
  const active = activeLoans(s.loans)
  if (retos.length && !s.selected && !s.pending.length) {
    const reto = RETOS.find((r) => r.id === retos[0].retoId)
    return {
      text: `Tu grupo tiene un reto pendiente: «${reto?.titulo}». Márcalo cuando tus alumnos lo cumplan.`,
      actions: [{ label: 'Ver reto', primary: true, run: () => game.set({ overlay: 'prestamos' }) }],
    }
  }
  if (s.zone === 'exterior') {
    return {
      text: active.length
        ? 'Llevas DVDs prestados. El jardín y tu aula llegan en la siguiente entrega; vuelve a la biblioteca para devolverlos a Rosi.'
        : 'Entra a la biblioteca por la puerta principal.',
      actions: [{ label: 'Caminar a la puerta', primary: true, run: () => walkTo(LAYOUTS.exterior.interact.biblioteca) }],
    }
  }
  if (s.selected) {
    const loc = locate(s.selected, aisles)
    const { point, yaw, pitch } = targetFor(s.selected)
    if (s.selected.floor !== 'PB') {
      return {
        text: `«${s.selected.title}» está en ${loc.floor}, Pasillo ${loc.aisle}. Toma el elevador.`,
        actions: [{ label: 'Caminar al elevador', primary: true, run: followRoute }],
      }
    }
    return {
      text: `Pasillo ${loc.aisle} (${loc.aisleName}) · Sección ${loc.section} ${loc.sectionIcon} ${loc.sectionName} · Estante ${loc.shelf}: busca la carátula de «${s.selected.title}».`,
      actions: [
        { label: 'Caminar ahí', primary: true, run: followRoute },
        { label: 'Ir rápido', run: () => quickTravel(point, yaw, pitch, () => game.set({ route: null })) },
      ],
    }
  }
  if (s.pending.length) {
    return {
      text: `Llevas ${s.pending.length === 1 ? 'un DVD' : `${s.pending.length} DVDs`} sin anotar. Pide a Rosi que anote el préstamo.`,
      actions: [{ label: 'Ir con Rosi', primary: true, run: () => goInteract('mostrador') },
        { label: 'Buscar otro', run: () => goInteract('pc') }],
    }
  }
  if (active.length) {
    return {
      text: 'Préstamo anotado. Sal al jardín para llevarlos a tu aula, o devuélvelos con Rosi.',
      actions: [{ label: 'Ir a la salida', primary: true, run: () => walkTo(LAYOUTS.biblioteca_pb.interact.salida) },
        { label: 'Ir con Rosi', run: () => goInteract('mostrador') }],
    }
  }
  return {
    text: 'Busca un video en la computadora del mostrador, o recorre los pasillos y toca la carátula que quieras.',
    actions: [{ label: 'Ir a la computadora', primary: true, run: () => goInteract('pc') }],
  }
}

export function Hud({ touch }: { touch: boolean }) {
  const s = useGame((x) => x)
  const objective = objectiveFor(s)
  const { active, progress } = useProgress()
  const [toast, setToast] = useState<string | null>(null)
  const [hint, setHint] = useState(true)
  const carried = carriedIds(s)
  const retos = pendingRetos(s.retos).length

  useEffect(() => {
    if (!s.toast) return
    setToast(s.toast.text)
    const id = window.setTimeout(() => setToast(null), 3800)
    return () => window.clearTimeout(id)
  }, [s.toast])

  useEffect(() => {
    const id = window.setTimeout(() => setHint(false), 9000)
    return () => window.clearTimeout(id)
  }, [])

  return (
    <div className="hud">
      <header className="top">
        <div className="brand">
          <span className="mark">✿</span>
          <span>Near By <b className="a">Para</b><b className="b">dise</b></span>
          <small>{ZONE_NAME[s.zone]}</small>
        </div>
        <div className="top-actions">
          <button onClick={() => game.set({ overlay: 'prestamos' })}>
            📋 <span className="lbl">Mis préstamos</span>{retos > 0 && <i className="badge">{retos}</i>}
          </button>
          <button onClick={() => game.set({ overlay: 'ayuda' })} aria-label="Ayuda">?</button>
        </div>
      </header>

      {!s.overlay && <div className="crosshair" aria-hidden="true" />}
      {hint && !s.overlay && (
        <div className="hint">{touch ? 'Arrastra para mirar · usa el círculo para caminar · toca para ir o usar' : 'Arrastra con el mouse para mirar · W A S D para caminar · clic para ir o usar'}</div>
      )}

      {toast && <div className="toast" key={s.toast?.id}>{toast}</div>}

      {!s.overlay && (
        <section className="objective">
          <span className="bird" aria-hidden="true">🐦</span>
          <div>
            <p>{objective.text}</p>
            {objective.actions.length > 0 && (
              <div className="row">
                {objective.actions.map((a) => (
                  <button key={a.label} className={a.primary ? 'btn primary' : 'btn'} onClick={a.run}>{a.label}</button>
                ))}
              </div>
            )}
          </div>
        </section>
      )}

      {s.prompt && !s.overlay && (
        <button className="prompt" onClick={() => interact(s.prompt!.id)}>
          {!touch && <kbd>E</kbd>} {s.prompt.label}
        </button>
      )}

      {carried.length > 0 && !s.overlay && (
        <aside className="tray" aria-label="DVDs que llevas">
          {carried.map((id) => (
            <span key={id} className={`chip aisle-${videoById(id)?.aisle}`}>
              {s.pending.includes(id) ? '💿 ' : '✓ '}{videoById(id)?.title}
            </span>
          ))}
        </aside>
      )}

      {touch && !s.overlay && <Joystick />}

      {s.overlay === 'pc' && <PcScreen />}
      {s.overlay === 'mostrador' && <Mostrador />}
      {s.overlay === 'prestamos' && <Prestamos />}
      {s.overlay === 'ayuda' && <Help />}

      <div className={`fade ${s.fading ? 'on' : ''}`} />
      {active && (
        <div className="loader">
          <span className="bird big" aria-hidden="true">🐦</span>
          <p>Cargando el paraíso… {Math.round(progress)}%</p>
        </div>
      )}
    </div>
  )
}

function Help() {
  const offset = useGame((s) => s.clockOffset)
  const close = () => game.set({ overlay: null })
  return (
    <div className="modal-back" onClick={close}>
      <div className="modal help" onClick={(e) => e.stopPropagation()}>
        <h2>Cómo jugar</h2>
        <ul>
          <li><b>Mirar:</b> arrastra con el mouse o con el dedo.</li>
          <li><b>Caminar:</b> W A S D o flechas (en celular, el círculo de abajo). También puedes tocar el piso.</li>
          <li><b>Usar o tomar:</b> apunta con la mira o toca el objeto; también el botón amarillo o la tecla <kbd>E</kbd>.</li>
          <li><b>Buscar:</b> en la computadora del mostrador. Te dice pasillo, sección y estante, y marca la ruta.</li>
          <li><b>Préstamos:</b> Rosi los anota. Devuélvelos a tiempo o tu grupo recibirá un reto.</li>
        </ul>
        <h3>Herramientas de la demo</h3>
        <p className="small">Para probar los vencimientos sin esperar días reales. {offset > 0 && `Reloj adelantado ${Math.round(offset / 86400000)} días.`}</p>
        <div className="row">
          <button className="btn" onClick={() => { advanceDays(4); close() }}>⏩ Adelantar 4 días</button>
          <button className="btn" onClick={() => { game.resetDemo(); close(); location.reload() }}>Reiniciar demo</button>
        </div>
        <div className="row"><button className="btn primary" onClick={close}>¡Entendido!</button></div>
      </div>
    </div>
  )
}
