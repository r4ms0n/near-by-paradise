#!/usr/bin/env bash
# Atajos del proyecto Unity de la biblioteca 3D (Android).
# Uso: game/unity/nbp.sh <comando>
#   setup    configura el proyecto (Android, calidad, escena de prueba)
#   escena   arma la escena jugable de la biblioteca (después de exportar desde Blender)
#   test     corre las pruebas de Unity (EditMode)
#   build    compila el APK (agrega --dev para build de desarrollo)
#   install  instala el APK en el teléfono conectado por USB
#   run      abre la app en el teléfono
#   fps      muestra en vivo los fps que reporta el juego
#   shot     guarda una captura del teléfono en game/unity/Builds/captura.png
#   all      build + install + run
set -euo pipefail

UNITY_VERSION="${UNITY_VERSION:-6000.7.1f1}"
EDITOR="/Applications/Unity/Hub/Editor/$UNITY_VERSION"
UNITY="$EDITOR/Unity.app/Contents/MacOS/Unity"
ADB="${ADB:-$EDITOR/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb}"
HERE="$(cd "$(dirname "$0")" && pwd)"
APK="$HERE/Builds/nbp-biblioteca.apk"
APP="com.nearbyparadise.biblioteca"
LOGS="$HERE/Logs"
mkdir -p "$LOGS"

unity() {
  local log="$LOGS/$1.log"; shift
  "$UNITY" -batchmode -nographics -projectPath "$HERE" -buildTarget Android "$@" -logFile "$log" || {
    echo "Unity falló. Últimas líneas de $log:"; grep -E "error CS|Exception|\[NBP\]" "$log" | tail -20; exit 1; }
  grep -E "\[NBP\]" "$log" || true
}

case "${1:-}" in
  setup)   unity setup -executeMethod Nbp.EditorTools.NbpSetup.ConfigureAll -quit ;;
  escena)  unity escena -executeMethod Nbp.EditorTools.NbpRebanada.Crear -quit ;;
  test)    "$UNITY" -batchmode -nographics -projectPath "$HERE" -runTests -testPlatform EditMode \
             -testResults "$LOGS/pruebas.xml" -logFile "$LOGS/pruebas.log" || true
           python3 - "$LOGS/pruebas.xml" <<'EOF'
import sys, xml.etree.ElementTree as ET
r = ET.parse(sys.argv[1]).getroot()
print(f"Pruebas: {r.get('passed')} pasaron, {r.get('failed')} fallaron (de {r.get('total')})")
for t in r.iter('test-case'):
    if t.get('result') != 'Passed':
        print(' ✗', t.get('fullname')); print('  ', (t.findtext('failure/message') or '').strip())
sys.exit(0 if r.get('failed') == '0' else 1)
EOF
           ;;
  build)   shift; unity build -executeMethod Nbp.EditorTools.NbpBuild.Android ${1:+-nbpDev}; ls -lh "$APK" ;;
  install) "$ADB" install -r "$APK" ;;
  run)     "$ADB" shell am force-stop "$APP"; "$ADB" shell monkey -p "$APP" -c android.intent.category.LAUNCHER 1 >/dev/null ;;
  fps)     "$ADB" logcat -c; echo "Leyendo fps (Ctrl+C para salir)…"; "$ADB" logcat -s Unity:I | grep --line-buffered "\[NBP\]" ;;
  shot)    "$ADB" exec-out screencap -p > "$HERE/Builds/captura.png"; echo "$HERE/Builds/captura.png" ;;
  all)     "$0" build; "$0" install; "$0" run ;;
  *)       sed -n '2,14p' "$0"; exit 1 ;;
esac
