/**
 * Retos que se imponen cuando un DVD no se devuelve a tiempo.
 * Los cumplen los ALUMNOS del grupo de la maestra: la idea es que aprendan a ser responsables
 * con lo que se les presta.
 *
 * ⚠️ EL KINDER DEFINIRÁ LOS RETOS REALES. Estos son solo ejemplos para que la mecánica
 * se pueda probar en la demo. Para cambiarlos basta con editar esta lista.
 */
export interface Reto {
  id: string
  titulo: string
  descripcion: string
  /** true mientras el kinder no defina los retos reales. */
  ejemplo: boolean
}

export const RETOS: Reto[] = [
  {
    id: 'ejemplo-orden',
    titulo: 'Ordenar el rincón del salón',
    descripcion: 'Entre todos acomodan los libros y materiales del salón y explican por qué cada cosa tiene su lugar.',
    ejemplo: true,
  },
  {
    id: 'ejemplo-cartel',
    titulo: 'Cartel «Cuidamos lo que nos prestan»',
    descripcion: 'El grupo dibuja un cartel sobre cómo cuidar y devolver a tiempo lo que nos prestan.',
    ejemplo: true,
  },
  {
    id: 'ejemplo-cuento',
    titulo: 'Cuento de la responsabilidad',
    descripcion: 'Inventan juntos un cuento corto donde un personaje olvida devolver algo y cómo lo soluciona.',
    ejemplo: true,
  },
]
