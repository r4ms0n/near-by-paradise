import { registerPending, returnVideos } from '../game/actions'
import { videoById } from '../game/catalog'
import { coverUrl } from '../game/covers'
import { activeLoans, canBorrow, dueDateFor, formatDue, loanStatus, pendingRetos } from '../game/loans'
import { game, useGame } from '../game/store'

const STATUS_TEXT = { 'a-tiempo': 'A tiempo', 'vence-hoy': 'Vence hoy', vencido: 'Vencido', devuelto: 'Devuelto', 'devuelto-tarde': 'Devuelto tarde' }

/** El mostrador: Rosi anota préstamos y recibe devoluciones. La cámara mira a Rosi detrás de este panel. */
export function Mostrador() {
  const s = useGame((x) => x)
  const now = game.now()
  const active = activeLoans(s.loans)
  const retos = pendingRetos(s.retos)
  const blocked = !canBorrow(s.retos)
  const close = () => game.set({ overlay: null })

  return (
    <div className="side-panel" role="dialog" aria-label="Mostrador de préstamos">
      <div className="panel-head">
        <span className="avatar">👵🏽</span>
        <div>
          <h2>Rosi · Préstamos</h2>
          <small>Bibliotecaria del kinder</small>
        </div>
        <button className="x" onClick={close} aria-label="Cerrar">✕</button>
      </div>

      {s.pending.length > 0 && (
        <section>
          <h3>Para anotar</h3>
          {s.pending.map((id) => {
            const v = videoById(id)!
            return (
              <div className="loan" key={id}>
                <img src={coverUrl(v)} alt="" />
                <span><b>{v.title}</b><small>Se devuelve a más tardar el {formatDue(dueDateFor(now)).toLowerCase()}</small></span>
              </div>
            )
          })}
          {blocked
            ? <p className="warn">Primero tu grupo debe cumplir {retos.length === 1 ? 'el reto pendiente' : 'los retos pendientes'}. Mientras, Rosi no puede prestar.</p>
            : <button className="btn primary block" onClick={registerPending}>✍️ Anotar préstamo</button>}
        </section>
      )}

      {active.length > 0 && (
        <section>
          <h3>Para devolver</h3>
          {active.map((l) => {
            const v = videoById(l.videoId)!
            const st = loanStatus(l, now)
            return (
              <div className="loan" key={l.videoId + l.takenAt}>
                <img src={coverUrl(v)} alt="" />
                <span>
                  <b>{v.title}</b>
                  <small><i className={`status ${st}`}>{STATUS_TEXT[st]}</i> · vence el {formatDue(l.dueAt).toLowerCase()}</small>
                </span>
                <button className="btn" onClick={() => returnVideos([l.videoId])}>Devolver</button>
              </div>
            )
          })}
          {active.length > 1 && <button className="btn block" onClick={() => returnVideos(active.map((l) => l.videoId))}>Devolver todos</button>}
        </section>
      )}

      {retos.length > 0 && (
        <section className="retos-mini">
          <h3>Retos pendientes del grupo</h3>
          <p>{retos.length === 1 ? 'Hay 1 reto' : `Hay ${retos.length} retos`} por cumplir con tus alumnos.</p>
          <button className="btn block" onClick={() => game.set({ overlay: 'prestamos' })}>Ver retos</button>
        </section>
      )}

      {!s.pending.length && !active.length && !retos.length && (
        <p className="empty">No traes DVDs. Búscalos en la computadora o recorre los pasillos y toca la carátula que quieras.</p>
      )}
    </div>
  )
}
