#!/usr/bin/env python3
"""Corta las grabaciones del cuerpo en sonidos sueltos para el juego. Lo llama «nbp.sh sonidos».

Entrada: Assets/Audio/Cuerpo/fuente/* (cualquier formato). El nombre dice qué son (ver TIPOS y BUCLES): los de docs/juego-sonidos.md sirven
         tal como se bajan.
Salida:  Assets/Audio/Cuerpo/tacon_01.wav, pedo_01.wav, clavado_01.wav… (mono, volumen parejo, sin silencios)
"""
import array
import pathlib
import subprocess
import sys

F = 44100
# palabras del nombre, cuánto dura cada sonido (mínimo, máximo), silencio que separa uno de otro y cuántos se guardan
TIPOS = {
    "tacon": (("heel", "tacon", "tacón"), .05, .34, .10, 8), "pedo": (("fart", "pedo", "gastric"), .15, 2.6, .22, 12), "clavado": (("splash", "clavado"), .4, 2.8, .5, 3),
    "chorrito": (("pees", "urinating", "chorrito"), 1.0, 2.9, .6, 2), "pujido": (("pujido",), .4, 3.0, .5, 3), "cierre": (("zip", "cierre"), .15, 2.6, .5, 3),
    "puerta": (("door", "puerta"), .2, 1.6, .5, 4), "interruptor": (("switch", "interruptor"), .02, .5, .25, 4),
}
# los que suenan sin parar: se toma un tramo parejo y se cruza el final con el principio
BUCLES = {"regadera": (("shower", "regadera"), 12), "llave": (("faucet", "llave"), 8), "pajaros": (("birds", "pajaros"), 25), "grillos": (("cricket", "grillos"), 20),
          "alberca": (("pool", "alberca"), 25), "ninos": (("playground", "children", "ninos", "niños"), 25)}


def leer(ruta):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", str(ruta), "-ac", "1", "-ar", str(F), "-f", "s16le", "-"], capture_output=True, check=True)
    a = array.array("h")
    a.frombytes(r.stdout[:len(r.stdout) // 2 * 2])
    return a


def cortar(a, minimo, maximo, silencio):
    """Tramos con sonido: [(inicio, fin, pico)]. El umbral es relativo al pico de la grabación."""
    paso = F // 200
    env = [max(map(abs, a[i:i + paso]), default=0) for i in range(0, len(a), paso)]
    umbral = max(env, default=0) * .06
    tramos, ini, ultimo = [], None, 0
    for i, e in enumerate(env + [0] * int(silencio * 200 + 2)):
        if e > umbral:
            ini = i if ini is None else ini
            ultimo = i
        elif ini is not None and i - ultimo > silencio * 200:
            tramos.append((max(0, ini - 1) * paso, min(len(a), (ultimo + 4) * paso)))
            ini = None
    sal = []
    for x, y in tramos:
        y = min(y, x + int(maximo * F))
        if y - x >= minimo * F:
            sal.append((x, y, max(map(abs, a[x:y]))))
    return sal


def guardar(ruta, trozo, pico, orillas=True):
    n, k = len(trozo), .85 * 32767 / max(1, pico)
    cola = min(n // 4, int(.03 * F))
    datos = array.array("h", (int(v * k * (min(1, i / 40) * min(1, (n - i) / cola) if orillas else 1)) for i, v in enumerate(trozo)))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ac", "1", "-ar", str(F), "-i", "-", str(ruta)], input=datos.tobytes(), check=True)


def bucle(a, seg, cruce=1.0):
    """El tramo de `seg` segundos con el volumen más parejo, listo para repetirse sin que se note."""
    n, c = int(seg * F), int(cruce * F)
    if len(a) < n + c:
        n = len(a) - c
    if n <= c:
        return a
    paso = F // 4
    env = [sum(map(abs, a[i:i + paso:8])) for i in range(0, len(a) - paso, paso)]
    k = (n + c) // paso

    def disparejo(i):
        v = env[i:i + k]
        m = sum(v) / len(v)
        return sum(abs(x - m) for x in v) / (m * len(v) + 1)
    ini = min(range(0, max(1, len(env) - k)), key=disparejo) * paso
    t = a[ini:ini + n + c]
    for i in range(c):                                       # cruce de igual potencia
        u = i / c
        t[i] = max(-32768, min(32767, int(t[i] * u ** .5 + t[n + i] * (1 - u) ** .5)))
    return t[:n]


def main(base):
    base = pathlib.Path(base)
    archivos = [f for f in sorted((base / "fuente").glob("*")) if f.suffix != ".meta"] if (base / "fuente").exists() else []
    if not archivos:
        sys.exit(f"No hay grabaciones en {base / 'fuente'}")
    for tipo, (palabras, minimo, maximo, silencio, cuantos) in TIPOS.items():
        todos = [(a, *t) for f in archivos if any(p in f.name.lower() for p in palabras) for a in [leer(f)] for t in cortar(a, minimo, maximo, silencio)]
        if not todos:
            continue
        # los más parejos en volumen: ni los que casi no se oyen ni los encimados
        todos.sort(key=lambda t: -t[3])
        for viejo in base.glob(f"{tipo}_*.wav"):
            viejo.unlink()
        for k, (a, x, y, pico) in enumerate(todos[:cuantos], 1):
            guardar(base / f"{tipo}_{k:02d}.wav", a[x:y], pico)
        print(f"{tipo}: {min(cuantos, len(todos))} sonidos (de {len(todos)} encontrados)")
    for tipo, (palabras, seg) in BUCLES.items():
        suyos = [f for f in archivos if any(p in f.name.lower() for p in palabras)]
        if not suyos:
            continue
        t = bucle(leer(suyos[0]), seg)
        guardar(base / f"{tipo}_01.wav", t, max(map(abs, t)) * 1.2, orillas=False)
        print(f"{tipo}: {len(t) / F:.0f} s en bucle")


if __name__ == "__main__":
    main(sys.argv[1])
