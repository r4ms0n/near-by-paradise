import { RETOS } from './retos'

/**
 * Préstamos, devoluciones y retos. Funciones puras (sin React ni navegador) para poder probarlas.
 *
 * Reglas propuestas (por validar con el kinder):
 * - Un préstamo dura LOAN_DAYS días y vence al final de ese día.
 * - Si un DVD sigue prestado después de su fecha, o se devuelve tarde, se le asigna un reto al grupo.
 * - Mientras haya retos sin cumplir, Rosi no presta más DVDs (sí se pueden devolver).
 * - La maestra marca el reto como cumplido cuando su grupo lo termina.
 */

export const LOAN_DAYS = 3
const DAY = 24 * 60 * 60 * 1000

export interface Loan {
  videoId: string
  takenAt: number
  dueAt: number
  returnedAt?: number
  /** Ya generó su reto por retraso. */
  late?: boolean
}

export interface AssignedReto {
  id: string
  retoId: string
  videoId: string
  createdAt: number
  doneAt?: number
}

export type LoanStatus = 'a-tiempo' | 'vence-hoy' | 'vencido' | 'devuelto' | 'devuelto-tarde'

export function dueDateFor(takenAt: number): number {
  const d = new Date(takenAt + LOAN_DAYS * DAY)
  d.setHours(23, 59, 59, 999)
  return d.getTime()
}

export function createLoans(videoIds: string[], now: number): Loan[] {
  return videoIds.map((videoId) => ({ videoId, takenAt: now, dueAt: dueDateFor(now) }))
}

export const activeLoans = (loans: Loan[]) => loans.filter((l) => l.returnedAt === undefined)
export const pendingRetos = (retos: AssignedReto[]) => retos.filter((r) => r.doneAt === undefined)
export const canBorrow = (retos: AssignedReto[]) => pendingRetos(retos).length === 0

export function loanStatus(l: Loan, now: number): LoanStatus {
  if (l.returnedAt !== undefined) return l.returnedAt > l.dueAt ? 'devuelto-tarde' : 'devuelto'
  if (now > l.dueAt) return 'vencido'
  if (new Date(now).toDateString() === new Date(l.dueAt).toDateString()) return 'vence-hoy'
  return 'a-tiempo'
}

/**
 * Revisa vencimientos: cada préstamo vencido (o devuelto tarde) genera UN reto, una sola vez.
 * Devuelve el estado nuevo y los retos que se acaban de asignar.
 */
export function evaluate(loans: Loan[], retos: AssignedReto[], now: number) {
  const nuevos: AssignedReto[] = []
  const next = loans.map((l) => {
    const tarde = l.returnedAt !== undefined ? l.returnedAt > l.dueAt : now > l.dueAt
    if (!tarde || l.late) return l
    const reto = RETOS[(retos.length + nuevos.length) % RETOS.length]
    nuevos.push({ id: `${l.videoId}-${l.takenAt}`, retoId: reto.id, videoId: l.videoId, createdAt: now })
    return { ...l, late: true }
  })
  return { loans: next, retos: [...retos, ...nuevos], nuevos }
}

/** Devolver DVDs: marca la fecha y después evalúa si llegaron tarde. */
export function returnLoans(loans: Loan[], retos: AssignedReto[], videoIds: string[], now: number) {
  const marked = loans.map((l) => (l.returnedAt === undefined && videoIds.includes(l.videoId) ? { ...l, returnedAt: now } : l))
  return evaluate(marked, retos, now)
}

export function completeReto(retos: AssignedReto[], id: string, now: number): AssignedReto[] {
  return retos.map((r) => (r.id === id && r.doneAt === undefined ? { ...r, doneAt: now } : r))
}

export function formatDue(ts: number): string {
  const s = new Date(ts).toLocaleDateString('es-MX', { weekday: 'long', day: 'numeric', month: 'long' })
  return s.charAt(0).toUpperCase() + s.slice(1)
}
