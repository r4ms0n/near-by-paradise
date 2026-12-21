import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { App } from './App'
import './styles.css'
import * as actions from './game/actions'
import { game, player } from './game/store'

// solo en desarrollo: acceso desde la consola para probar sin recorrer todo
if (import.meta.env.DEV) Object.assign(window, { __nbp: { game, player, actions } })

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
