import exteriorJson from '../generated/exterior.layout.json'
import bibliotecaJson from '../generated/biblioteca_pb.layout.json'
import type { ZoneId, ZoneLayout } from './types'

export const LAYOUTS: Record<ZoneId, ZoneLayout> = {
  exterior: exteriorJson as unknown as ZoneLayout,
  biblioteca_pb: bibliotecaJson as unknown as ZoneLayout,
}

export const MODEL_URL: Record<ZoneId, string> = {
  exterior: '/models/exterior.glb',
  biblioteca_pb: '/models/biblioteca_pb.glb',
}

export const ZONE_NAME: Record<ZoneId, string> = {
  exterior: 'Jardín del kinder',
  biblioteca_pb: 'Biblioteca · Planta baja',
}
