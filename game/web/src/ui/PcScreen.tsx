import { useEffect, useMemo, useRef, useState } from 'react'
import { chooseVideo } from '../game/actions'
import { VIDEOS, locate, mostRequested, search, type Video } from '../game/catalog'
import { coverUrl } from '../game/covers'
import { LAYOUTS } from '../game/layouts'
import { canBorrow } from '../game/loans'
import { carriedIds, game, useGame } from '../game/store'
import { pcScreen } from '../scene/FirstPerson'

const aisles = LAYOUTS.biblioteca_pb.aisles ?? []

/**
 * Catálogo de la computadora del mostrador. Se dibuja exactamente encima de la pantalla
 * del monitor 3D (FirstPerson calcula el rectángulo); en celular vertical ocupa la pantalla.
 */
export function PcScreen() {
  const [query, setQuery] = useState('')
  const [picked, setPicked] = useState<Video | null>(null)
  const sessionLoans = useGame((s) => s.sessionLoans)
  const carried = useGame((s) => carriedIds(s).join(','))
  const blocked = useGame((s) => !canBorrow(s.retos))
  const top = useMemo(() => mostRequested(VIDEOS, sessionLoans), [sessionLoans])
  const results = query.trim() ? search(query) : top
  const ref = useRef<HTMLDivElement>(null)
  const close = () => game.set({ overlay: null })
  const has = (v: Video) => carried.split(',').includes(v.id)

  useEffect(() => {
    pcScreen.el = ref.current
    return () => {
      pcScreen.el = null
    }
  }, [])

  return (
    <div className="pc-screen" ref={ref} data-compact="true" role="dialog" aria-label="Computadora de la biblioteca">
      <div className="pc-bar">
        <span className="dots"><i /><i /><i /></span>
        <b>Catálogo de la biblioteca</b>
        <button className="x" onClick={close}>Salir ✕</button>
      </div>
      {blocked && <div className="pc-warn">Tu grupo tiene un reto pendiente: puedes buscar, pero Rosi no prestará DVDs hasta que lo cumplan.</div>}

      {!picked ? (
        <div className="pc-body">
          <input
            autoFocus
            className="pc-search"
            placeholder="Busca un título, #etiqueta o pasillo…"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            aria-label="Buscar video"
          />
          <h3>{query.trim() ? `${results.length} resultado${results.length === 1 ? '' : 's'}` : '⭐ Más pedidos'}</h3>
          <ul className="pc-grid">
            {results.map((v) => (
              <li key={v.id}>
                <button onClick={() => setPicked(v)} disabled={has(v)}>
                  <img src={coverUrl(v)} alt="" />
                  <span className="t">
                    <b>{v.title}</b>
                    <small>{has(v) ? 'Ya lo llevas' : `${v.floor === 'PB' ? 'PB' : `Piso ${v.floor}`} · Pasillo ${v.aisle}`}</small>
                  </span>
                </button>
              </li>
            ))}
            {!results.length && <li className="empty">No encontré ese video. Prueba con otra palabra.</li>}
          </ul>
        </div>
      ) : (
        <PickedVideo video={picked} onBack={() => setPicked(null)} />
      )}
    </div>
  )
}

function PickedVideo({ video, onBack }: { video: Video; onBack: () => void }) {
  const loc = locate(video, aisles)
  const upper = video.floor !== 'PB'
  return (
    <div className="pc-detail">
      <img className="cover" src={coverUrl(video)} alt={`Carátula de ${video.title}`} />
      <div className="info">
        <button className="link" onClick={onBack}>← Volver</button>
        <h2>{video.title}</h2>
        <p className="tags">{video.tags.map((t) => `#${t}`).join(' ')} · {video.duration}</p>
        <div className="where">
          <div><small>Piso</small><b>{video.floor}</b></div>
          <div><small>Pasillo</small><b>{loc.aisle}</b><em>{loc.aisleName}</em></div>
          <div><small>Sección</small><b>{loc.sectionIcon ?? '—'}</b><em>{loc.section ? `${loc.section} · ${loc.sectionName}` : ''}</em></div>
          <div><small>Estante</small><b>{loc.shelf ?? '—'}</b><em>{loc.shelf ? 'desde abajo' : ''}</em></div>
        </div>
        {upper && <p className="note">Está en otro piso. El elevador abre sus puertas en la demo; los pisos 1 y 2 llegan en la siguiente entrega.</p>}
        <div className="row">
          <button className="btn primary" onClick={() => chooseVideo(video, 'ruta')}>Mostrar ruta</button>
          {!upper && <button className="btn" onClick={() => chooseVideo(video, 'rapido')}>Ir rápido</button>}
        </div>
      </div>
    </div>
  )
}
