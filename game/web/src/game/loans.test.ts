import { describe, expect, it } from 'vitest'
import {
  LOAN_DAYS, activeLoans, canBorrow, completeReto, createLoans, dueDateFor, evaluate, loanStatus, pendingRetos, returnLoans,
} from './loans'
import { RETOS } from './retos'

const DAY = 24 * 60 * 60 * 1000
const t0 = new Date(2026, 11, 21, 9, 0).getTime() // lunes 21 de diciembre, 9:00

describe('préstamos', () => {
  it(`vencen al final del día ${LOAN_DAYS} después de pedirlos`, () => {
    const due = new Date(dueDateFor(t0))
    expect(due.getDate()).toBe(21 + LOAN_DAYS)
    expect(due.getHours()).toBe(23)
  })

  it('estado: a tiempo, vence hoy, vencido', () => {
    const [l] = createLoans(['C2'], t0)
    expect(loanStatus(l, t0)).toBe('a-tiempo')
    expect(loanStatus(l, t0 + LOAN_DAYS * DAY)).toBe('vence-hoy')
    expect(loanStatus(l, t0 + (LOAN_DAYS + 1) * DAY)).toBe('vencido')
  })
})

describe('retos por retraso', () => {
  it('no hay reto si se devuelve a tiempo', () => {
    const loans = createLoans(['C2'], t0)
    const r = returnLoans(loans, [], ['C2'], t0 + DAY)
    expect(r.nuevos).toHaveLength(0)
    expect(activeLoans(r.loans)).toHaveLength(0)
    expect(loanStatus(r.loans[0], t0 + DAY)).toBe('devuelto')
    expect(canBorrow(r.retos)).toBe(true)
  })

  it('un préstamo vencido genera un solo reto aunque se revise varias veces', () => {
    const loans = createLoans(['C2', 'A1'], t0)
    const late = t0 + (LOAN_DAYS + 2) * DAY
    const a = evaluate(loans, [], late)
    expect(a.nuevos).toHaveLength(2)
    const b = evaluate(a.loans, a.retos, late + DAY)
    expect(b.nuevos).toHaveLength(0)
    expect(pendingRetos(b.retos)).toHaveLength(2)
    expect(canBorrow(b.retos)).toBe(false)
  })

  it('devolver tarde también genera reto, y devolverlo después no duplica', () => {
    const loans = createLoans(['E1'], t0)
    const late = t0 + (LOAN_DAYS + 1) * DAY
    const vencido = evaluate(loans, [], late)
    const devuelto = returnLoans(vencido.loans, vencido.retos, ['E1'], late + 1000)
    expect(devuelto.nuevos).toHaveLength(0)
    expect(devuelto.retos).toHaveLength(1)
    expect(loanStatus(devuelto.loans[0], late)).toBe('devuelto-tarde')

    const directo = returnLoans(createLoans(['E2'], t0), [], ['E2'], late)
    expect(directo.nuevos).toHaveLength(1)
  })

  it('cumplir el reto vuelve a permitir préstamos', () => {
    const { retos } = evaluate(createLoans(['B3'], t0), [], t0 + 10 * DAY)
    expect(canBorrow(retos)).toBe(false)
    const hechos = completeReto(retos, retos[0].id, t0 + 11 * DAY)
    expect(canBorrow(hechos)).toBe(true)
    expect(hechos[0].doneAt).toBe(t0 + 11 * DAY)
  })

  it('los retos asignados existen en el catálogo de retos y rotan', () => {
    const { nuevos } = evaluate(createLoans(['A1', 'A2', 'A3', 'A4'], t0), [], t0 + 10 * DAY)
    const ids = RETOS.map((r) => r.id)
    nuevos.forEach((n) => expect(ids).toContain(n.retoId))
    expect(new Set(nuevos.slice(0, RETOS.length).map((n) => n.retoId)).size).toBe(RETOS.length)
  })
})
