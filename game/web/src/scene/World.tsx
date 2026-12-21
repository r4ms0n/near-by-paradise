import { Suspense } from 'react'
import { useGame } from '../game/store'
import { FirstPerson } from './FirstPerson'
import { Dvds, Librarian, RouteDots, SectionSigns, TargetDvd } from './Library'
import { Zone } from './Zone'

const SKY = { exterior: '#A9DBFB', biblioteca_pb: '#FFF3DE' }

export function World({ shadows }: { shadows: boolean }) {
  const zone = useGame((s) => s.zone)
  const outside = zone === 'exterior'
  return (
    <>
      <color attach="background" args={[SKY[zone]]} />
      <fog attach="fog" args={[SKY[zone], outside ? 40 : 30, outside ? 110 : 60]} />
      <hemisphereLight args={[outside ? '#E3F4FF' : '#FFF8EC', outside ? '#86C96B' : '#E7C597', outside ? 1.5 : 1.9]} />
      {outside ? (
        <directionalLight
          position={[18, 30, 16]}
          intensity={2.3}
          castShadow={shadows}
          shadow-mapSize={[2048, 2048]}
          shadow-camera-left={-45}
          shadow-camera-right={45}
          shadow-camera-top={45}
          shadow-camera-bottom={-45}
          shadow-bias={-0.0005}
        />
      ) : (
        <>
          {/* luz de lámparas: suave, desde arriba, sin que el techo la bloquee */}
          <directionalLight position={[8, 30, 14]} intensity={1.1} castShadow={shadows}
            shadow-mapSize={[2048, 2048]} shadow-camera-left={-24} shadow-camera-right={24}
            shadow-camera-top={24} shadow-camera-bottom={-24} shadow-camera-near={1} shadow-camera-far={70} shadow-bias={-0.0008} />
          <ambientLight intensity={0.35} />
        </>
      )}
      <Suspense fallback={null}>
        <Zone key={zone} zone={zone} shadows={shadows} />
        {zone === 'biblioteca_pb' && (
          <>
            <Dvds />
            <SectionSigns />
            <TargetDvd />
            <RouteDots />
            <Librarian />
          </>
        )}
        <FirstPerson />
      </Suspense>
    </>
  )
}
