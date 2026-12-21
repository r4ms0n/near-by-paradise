import { useState } from 'react'
import { markRetoDone } from '../game/actions'
import { videoById } from '../game/catalog'
import { LOAN_DAYS, formatDue, loanStatus } from '../game/loans'
import { RETOS } from '../game/retos'
import { game, useGame } from '../game/store'

const STATUS_TEXT = { 'a-tiempo': 'A tiempo', 'vence-hoy': 'Vence hoy', vencido: 'Vencido', devuelto: 'Devuelto', 'devuelto-tarde': 'Devuelto tarde' }

/** Mis préstamos y los retos del grupo. Se puede abrir desde cualquier lugar. */
export function Prestamos() {
  const s = useGame((x) => x)
  const now = game.now()
  const [confirm, setConfirm] = useState<string | null>(null)
  const pendientes = s.retos.filter((r) => r.doneAt === undefined)
  const hechos = s.retos.filter((r) => r.doneAt !== undefined)
  const loans = [...s.loans].sort((a, b) => b.takenAt - a.takenAt)

  return (
    <div className="modal-back" onClick={() => game.set({ overlay: null })}>
      <div className="modal prestamos" onClick={(e) => e.stopPropagation()} role="dialog" aria-label="Mis préstamos y retos">
        <div className="panel-head">
          <h2>Mis préstamos y retos</h2>
          <button className="x" onClick={() => game.set({ overlay: null })} aria-label="Cerrar">✕</button>
        </div>
        <p className="rule">Cada DVD se presta {LOAN_DAYS} días. Si se pasa de su fecha, tus alumnos reciben un reto para aprender a ser responsables; hasta cumplirlo no se prestan más DVDs.</p>

        <h3>Retos del grupo</h3>
        {!s.retos.length && <p className="empty">Sin retos. ¡Tu grupo va muy bien! ⭐</p>}
        {pendientes.map((r) => {
          const reto = RETOS.find((x) => x.id === r.retoId)
          const v = videoById(r.videoId)
          return (
            <div className="reto" key={r.id}>
              <div className="reto-top">
                <b>🏅 {reto?.titulo}</b>
                {reto?.ejemplo && <i className="ejemplo">Ejemplo · el kinder definirá los retos</i>}
              </div>
              <p>{reto?.descripcion}</p>
              <small>Por el retraso de «{v?.title}».</small>
              {confirm === r.id ? (
                <div className="row">
                  <button className="btn primary" onClick={() => { markRetoDone(r.id); setConfirm(null) }}>Sí, mi grupo lo cumplió</button>
                  <button className="btn" onClick={() => setConfirm(null)}>Todavía no</button>
                </div>
              ) : (
                <button className="btn" onClick={() => setConfirm(r.id)}>Marcar como cumplido</button>
              )}
            </div>
          )
        })}
        {hechos.map((r) => (
          <div className="reto done" key={r.id}>✅ {RETOS.find((x) => x.id === r.retoId)?.titulo} <small>cumplido el {formatDue(r.doneAt!).toLowerCase()}</small></div>
        ))}

        <h3>Préstamos</h3>
        {!loans.length && <p className="empty">Todavía no tienes préstamos.</p>}
        <ul className="loans-list">
          {loans.map((l) => {
            const st = loanStatus(l, now)
            return (
              <li key={l.videoId + l.takenAt}>
                <span>{videoById(l.videoId)?.title}</span>
                <i className={`status ${st}`}>{STATUS_TEXT[st]}</i>
                <small>vence el {formatDue(l.dueAt).toLowerCase()}</small>
              </li>
            )
          })}
        </ul>
      </div>
    </div>
  )
}
