"""Genera todos los modelos del juego, cada uno en un proceso de Blender limpio.

Uso (desde la raíz del repo):
  python3 game/blender/build_all.py
Variables opcionales:
  BLENDER=/ruta/a/Blender   (por defecto la app de macOS)
"""
import os
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "web", "public", "models"))
BLENDER = os.environ.get("BLENDER", "/Applications/Blender.app/Contents/MacOS/Blender")
SCRIPTS = ["exterior.py", "biblioteca.py", "bibliotecaria.py", "kinder.py"]

ok = True
for script in SCRIPTS:
    t = time.time()
    proc = subprocess.run([BLENDER, "--background", "--factory-startup", "--python-exit-code", "1",
                           "--python", os.path.join(HERE, script), "--", OUT],
                          capture_output=True, text=True)
    lines = [l for l in proc.stdout.splitlines() if l.startswith("[nbp]") or "Error" in l or "Traceback" in l]
    print(f"{script}: {'OK' if proc.returncode == 0 else 'FALLÓ'} ({time.time() - t:.1f}s)")
    for l in lines:
        print("   ", l)
    if proc.returncode != 0:
        ok = False
        print(proc.stdout[-3000:])
        print(proc.stderr[-3000:])
sys.exit(0 if ok else 1)
