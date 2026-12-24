#!/usr/bin/env bash
# Atajos del proyecto Unity del kinder 3D (Android).
# Uso: game/unity/nbp.sh <comando>
#   setup    configura el proyecto (Android y niveles de calidad)
#   escena   arma el kinder: escena principal y una escena por zona (después de exportar desde Blender);
#            con nombres, rehace solo esas zonas: escena banos,salones   (o patio: solo la principal)
#   previa   renderiza las vistas del recorrido en la Mac, sin teléfono (Builds/previa/); acepta nombres: previa banos,salon
#   pasos    una hoja por persona con su caminata y sus ademanes (Builds/previa/paso_*.jpg)
#   desfile  video de todos caminando, cada quien a su paso (Builds/previa/desfile.mp4)
#   puertas  abre todas las puertas en la Mac y avisa si alguna choca con un mueble o un muro
#   rendijas busca huecos por donde se vea para afuera de cada cuarto (acepta nombres: rendijas alberca,salon_1)
#   voces    convierte las grabaciones de Assets/Audio/Voces/fuente (cualquier formato del celular) para el juego
#   sonidos  corta las grabaciones de Assets/Audio/Cuerpo/fuente (tacones, pedos, clavados) en sonidos sueltos
#   test     corre las pruebas de Unity (EditMode)
#   build    compila el APK (agrega --dev para build de desarrollo)
#   install  instala el APK en el teléfono conectado por USB
#   run      abre la app en el teléfono
#   fps      muestra en vivo los fps que reporta el juego
#   shot     guarda una captura del teléfono en game/unity/Builds/captura.png
#   all      build + install + run
#   prueba   corre un recorrido automático en el teléfono y muestra su log:
#              nbp.sh prueba recorrido   (guarda una captura por parada en Builds/recorrido/)
#              nbp.sh prueba muebles | papel | cuerpo | embarrar | intendenta | asco | correcciones | dianoche | travesura | tv | objetos | alberca | apagadores | toalla | manos | taza
#                              vida | diarrea | dinero | guardado (con --es nbpSigue 1) | sentarse
#                              calidad | revision | revision2 | pozo | oscuridad | noche | natacion | alarma | cristal | hondo | credencial | rescate | travesuras | travesuras2 | escritorio | vomito | trapeador | rev_salon | rev_junta | rev_resto | rev_no | rev_culpa | rev_hojas | rev_guarda | rev_guarda2 (con --es nbpSigue 1) | actos | actos2 | actos3 | ropa | pantalla | pantalla0 | descubrir | catastrofe | juana | timbre | camaras | caseta | apertura | direccion
#            se le pueden pasar extras: nbp.sh prueba travesura --es nbpSens 2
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
  "$UNITY" -batchmode $([[ -n "${GRAFICOS:-}" ]] || echo -nographics) -projectPath "$HERE" -buildTarget Android "$@" -logFile "$log" || {
    echo "Unity falló. Últimas líneas de $log:"; grep -E "error CS|Exception|\[NBP\]" "$log" | tail -20; exit 1; }
  grep -E "\[NBP\]" "$log" || true
}

case "${1:-}" in
  setup)   unity setup -executeMethod Nbp.EditorTools.NbpSetup.ConfigureAll -quit ;;
  escena)  shift; GRAFICOS=1 unity escena -executeMethod Nbp.EditorTools.NbpKinder.Crear -nbpZonas "${1:-}" -quit ;;   # hornear la luz usa la GPU
  previa)  shift; GRAFICOS=1 unity previa -executeMethod Nbp.EditorTools.NbpDiagnostico.Previa -nbpVistas "${1:-}" -quit; echo "$HERE/Builds/previa" ;;
  pasos)   GRAFICOS=1 unity pasos -executeMethod Nbp.EditorTools.NbpDiagnostico.Pasos -quit; echo "$HERE/Builds/previa" ;;
  desfile) GRAFICOS=1 unity desfile -executeMethod Nbp.EditorTools.NbpDiagnostico.Desfile -quit
           ffmpeg -v error -y -framerate 30 -i "$HERE/Builds/previa/desfile/%03d.jpg" -c:v libx264 -pix_fmt yuv420p -crf 21 "$HERE/Builds/previa/desfile.mp4"; echo "$HERE/Builds/previa/desfile.mp4" ;;
  puertas) unity puertas -executeMethod Nbp.EditorTools.NbpDiagnostico.Puertas -quit ;;
  rendijas) shift; unity rendijas -executeMethod Nbp.EditorTools.NbpDiagnostico.Rendijas -nbpCuartos "${1:-}" -quit ;;
  voces)   v="$HERE/Assets/Audio/Voces"; shopt -s nullglob
           for f in "$v"/fuente/*; do
             [[ "$f" == *.meta ]] && continue
             n="$(basename "${f%.*}")"
             # quita el silencio de las orillas, empareja el volumen y deja un WAV mono que Unity comprime
             ffmpeg -v error -y -i "$f" -af "silenceremove=start_periods=1:start_threshold=-45dB,areverse,silenceremove=start_periods=1:start_threshold=-45dB,areverse,loudnorm=I=-16:TP=-1.5" -ac 1 -ar 44100 "$v/$n.wav"
             echo "voz lista: $n"
           done ;;
  sonidos) python3 "$HERE/sonidos.py" "$HERE/Assets/Audio/Cuerpo" ;;
  test)    rm -f "$LOGS/pruebas.xml"                         # si no compila, que no salga el resultado de la vez pasada
           "$UNITY" -batchmode -nographics -projectPath "$HERE" -runTests -testPlatform EditMode \
             -testResults "$LOGS/pruebas.xml" -logFile "$LOGS/pruebas.log" || true
           python3 - "$LOGS/pruebas.xml" <<'EOF'
import os, sys, xml.etree.ElementTree as ET
if not os.path.exists(sys.argv[1]): sys.exit('No corrieron: revisa los errores de compilación en Logs/pruebas.log')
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
  prueba)  shift; esc="${1:-recorrido}"; shift || true
           log="$LOGS/prueba-$esc.log"; caps="$HERE/Builds/recorrido"
           [[ "$esc" == recorrido ]] && rm -rf "$caps" && mkdir -p "$caps"
           "$ADB" shell input keyevent KEYCODE_WAKEUP; "$ADB" shell wm dismiss-keyguard   # pantalla prendida y sin bloqueo
           "$ADB" shell am force-stop "$APP"; "$ADB" logcat -c
           "$ADB" logcat -s Unity:I > "$log" & lc=$!
           trap 'kill $lc 2>/dev/null; "$ADB" shell am force-stop "$APP" 2>/dev/null' EXIT   # también si la prueba falla o se corta
           "$ADB" shell am start -n "$APP/com.unity3d.player.UnityPlayerGameActivity" --es nbpPrueba "$esc" "$@" >/dev/null
           tail -f "$log" | while true; do
             if ! IFS= read -r -t 120 l; then echo "El teléfono dejó de responder (¿se bloqueó la pantalla?)."; pkill -PIPE -P $$ -x tail; break; fi
             if [[ "$l" == *"at Nbp.PruebaAutomatica"* ]]; then echo "La prueba «$esc» se detuvo por un error (ver $log)."; pkill -PIPE -P $$ -x tail; break; fi
             [[ "$l" == *"[NBP]"* ]] || continue
             echo "${l#*Unity   : }"
             case "$l" in
               *"prueba: captura "*) n="${l##*captura }"; n="${n//[^A-Za-z0-9_]/}"; "$ADB" exec-out screencap -p > "$caps/$n.png" ;;
               # se cierra al acabar: si no, quien abra el juego sigue en la partida de prueba, con lo que esta haya movido
               *"prueba: termina"*) "$ADB" shell am force-stop "$APP"; pkill -PIPE -P $$ -x tail; break ;;
             esac
           done
           [[ "$esc" == recorrido ]] && echo "Capturas en $caps" || true ;;
  *)       sed -n '2,26p' "$0"; exit 1 ;;
esac
