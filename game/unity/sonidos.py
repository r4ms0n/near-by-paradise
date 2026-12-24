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
# (palabras del nombre), cuánto dura cada sonido (mínimo, máximo), silencio que separa uno de otro y cuántos se guardan.
# El nombre del tipo siempre cuenta como palabra: «timbre.mp3» o «bomba_arranca 2.wav» entran solos. Si un archivo coincide con varios, gana el más largo.
TIPOS = {
    "tacon": (("heel", "tacón"), .05, .34, .10, 8), "tacon_azulejo": ((), .05, .34, .10, 8), "tacon_madera": ((), .05, .34, .10, 8), "descalza": (("barefoot",), .05, .34, .10, 8),
    "paso_pasto": (("grass",), .05, .5, .10, 8), "paso_arena": (("sand", "gravel"), .05, .5, .10, 8), "paso_agua": ((), .05, .5, .10, 8),
    "pedo": (("fart", "gastric"), .15, 2.6, .22, 12), "clavado": (("splash",), .4, 2.8, .5, 3), "chorrito": (("pees", "urinating"), 1.0, 2.9, .6, 2), "pujido": ((), .4, 3.0, .5, 3),
    "diarrea": (("diarrhea",), .6, 4.6, .8, 3), "catastrofe": ((), 1.0, 6.4, 1.5, 2), "tripas": (("stomach",), .4, 2.4, .4, 4), "masticar": (("chew", "eating"), .2, 1.2, .3, 4), "tragar": (("swallow", "gulp"), .1, .9, .3, 3),
    "cierre": (("zip",), .15, 2.6, .5, 3), "toalla": ((), .3, 1.8, .6, 2), "tela": (("cloth",), .3, 1.6, .6, 2), "perfume": (("spray",), .1, .8, .3, 3),
    "puerta": (("door",), .2, 1.6, .5, 4), "puerta_abre": (("puerta_abriendo", "door-open"), .2, 1.6, .5, 4), "puerta_cierra": (("puerta_cerrando", "door-clos"), .2, 1.6, .5, 4), "casillero": (("locker",), .1, 1.4, .5, 4), "candado": (("padlock",), .1, 1.2, .5, 2), "toquidos": (("knock",), .3, 2.0, 1.2, 3), "interruptor": (("switch",), .02, .5, .25, 4),
    "timbre": (("school-bell", "chime"), .5, 6.0, 2.5, 1), "bomba_arranca": ((), .4, 3.0, 1.5, 1), "caldera_prende": (("ignition",), .08, 2.5, 1.0, 2), "caldera_silbato": (("whistle",), .5, 3.0, 1.0, 1),
    "vapor": (("steam",), .4, 2.6, .8, 2), "chispa": (("spark",), .1, 1.4, .4, 3), "golpe_metal": (("metal-hit",), .1, 1.4, .4, 3), "valvula": (("squeak",), .3, 1.8, .6, 3), "filtro": (("gurgl",), 1.0, 4.0, 1.5, 2),
    "palanca": ((), .1, .8, .4, 3), "pozo_golpes": ((), .3, 4.0, 1.0, 3), "pozo_burbujas": ((), .5, 5.0, 1.0, 3), "pozo_raspa": ((), .4, 4.0, 1.0, 2), "papel_jala": (("toilet-paper",), .1, .8, .3, 4), "papel_rasga": (("paper-tear", "rip"), .1, .7, .3, 4), "chapuzon": (("plop",), .1, .8, .3, 3),
    "caja": (("cash-register",), .2, 1.6, .8, 2), "dvd": (("cd-player",), .3, 1.6, .8, 1), "tecla": (("beep",), .03, .3, .2, 1), "clave_mal": (("error",), .1, .9, .5, 1),
}
# los que suenan sin parar: se toma un tramo parejo y se cruza el final con el principio
BUCLES = {
    "regadera": (("shower",), 12), "llave": (("faucet",), 8), "pajaros": (("birds",), 25), "grillos": (("cricket",), 20), "alberca": (("indoor-pool", "swimming-pool"), 25), "bano": (("dripping",), 20),
    "salon": ((), 20), "oficina": (("office",), 25), "biblioteca": (("library",), 25), "ninos": (("playground", "children", "niños"), 25), "clase": (("classroom",), 25), "maestras": ((), 25),
    "ninos_bano": ((), 20), "alberca_ninos": ((), 25), "emergencia_alberca": (("siren", "alarm"), 3), "bomba": (("water-pump",), 10), "caldera": (("boiler", "furnace"), 12), "transformador": (("transformer", "electric-hum"), 8), "extractor": (("exhaust-fan",), 8), "radio": ((), 60), "pozo_canto": ((), 12), "pozo_tuberia": ((), 6),
}

# pasos sobre algo que cruje: entre uno y otro nunca hay silencio, así que se cortan por el golpe
CRUJEN = {"paso_pasto", "paso_arena"}
# archivos que traen dos sonidos: qué es cada tramo (segundos)
JUNTOS = {"masticar, tragar": (("masticar", 0, 1.9), ("tragar", 1.95, 3)), "tecla_clave_mal": (("clave_mal", 0, .60), ("tecla", .36, .60))}
# cuartos casi en silencio: con el mismo volumen que los demás solo se oiría el soplido de la grabación
CALLADOS = {"salon", "biblioteca", "oficina"}


def tipo_de(nombre):
    """A qué sonido corresponde un archivo: la palabra más larga que traiga su nombre."""
    n = nombre.lower().replace(" ", "_")
    hay = [(len(p), t) for d in (TIPOS, BUCLES) for t, v in d.items() for p in (t, *v[0]) if p in n]
    return max(hay)[1] if hay else None


def leer(ruta):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", str(ruta), "-ac", "1", "-ar", str(F), "-f", "s16le", "-"], capture_output=True, check=True)
    a = array.array("h")
    a.frombytes(r.stdout[:len(r.stdout) // 2 * 2])
    # algunos archivos traen un clic en el primer instante: sin quitarlo, todo lo demás parece silencio
    n = int(.012 * F)
    if len(a) > 5 * n and max(map(abs, a[:n // 3])) > 2 * max(map(abs, a[n:5 * n])):
        for i in range(n):
            a[i] = 0
    return a


def golpes(a, maximo):
    """Pasos encimados: cada uno va de un valle al siguiente, alrededor de su golpe."""
    paso = F // 100
    env = [sum(map(abs, a[i:i + paso * 6:4])) for i in range(0, len(a) - paso * 6, paso)]
    media, sal = sum(env) / len(env), []
    picos = [i for i in range(5, len(env) - 5) if env[i] > media * 1.35 and env[i] == max(env[max(0, i - 22):i + 23])]
    for i in picos:
        ini = min(range(max(0, i - 18), i + 1), key=lambda k: env[k])
        fin = min(range(i, min(len(env), i + int(maximo * 100))), key=lambda k: env[k])
        if fin - ini >= 14:
            x, y = ini * paso, fin * paso
            sal.append((x, y, max(map(abs, a[x:y]))))
    return sal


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


def rms(a):
    return (sum(v * v for v in a[::7]) / max(1, len(a[::7]))) ** .5


def guardar_bucle(ruta, t, tipo):
    """Los que suenan sin parar se emparejan por cómo se oyen, no por su pico: un grito suelto dejaba todo lo demás casi mudo."""
    pico, meta = max(1, max(map(abs, t))), 32767 * 10 ** ((-27 if tipo in CALLADOS else -21) / 20)
    k = min(meta / max(1, rms(t)), .85 * 32767 / pico * 10 ** (9 / 20))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ac", "1", "-ar", str(F), "-i", "-", "-af", f"volume={k:.3f}:precision=float,alimiter=limit=0.85:level=false:attack=3:release=60", str(ruta)], input=t.tobytes(), check=True)


def unir(tomas, cruce=1.0):
    """Varias tomas cortas del mismo lugar, una tras otra y fundidas."""
    s, c = tomas[0], int(cruce * F)
    for b in tomas[1:]:
        k = rms(s) / max(1, rms(b))
        b = array.array("h", (max(-32768, min(32767, int(v * k))) for v in b))
        for i in range(c):
            u = i / c
            s[len(s) - c + i] = max(-32768, min(32767, int(s[len(s) - c + i] * (1 - u) ** .5 + b[i] * u ** .5)))
        s.extend(b[c:])
    return s


def bucle(a, seg, cruce=1.0):
    """El tramo de `seg` segundos con el volumen más parejo, listo para repetirse sin que se note."""
    n, c = int(seg * F), int(min(cruce, len(a) / F / 4) * F)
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
    tomas = {}                                               # tipo -> [(archivo, sonido)]
    for f in archivos:
        a = leer(f)
        if f.stem in JUNTOS:
            for t, x, y in JUNTOS[f.stem]:
                tomas.setdefault(t, []).append((f, a[int(x * F):int(y * F)]))
        elif t := tipo_de(f.stem):
            tomas.setdefault(t, []).append((f, a))
        else:
            print(f"no sé qué es: {f.name} (ponle el nombre de la lista de docs/juego-sonidos.md)")
    for tipo, (_, minimo, maximo, silencio, cuantos) in TIPOS.items():
        todos = [(a, *t) for _, a in tomas.get(tipo, ()) for t in (golpes(a, maximo) if tipo in CRUJEN else cortar(a, minimo, maximo, silencio))]
        if not todos:
            if tipo in tomas:
                print(f"{tipo}: el archivo está, pero no encontré ningún sonido adentro")
            continue
        # los más parejos en volumen: ni los que casi no se oyen ni los encimados
        todos.sort(key=lambda t: -t[3])
        for viejo in base.glob(f"{tipo}_[0-9]*.wav"):
            viejo.unlink()
        for k, (a, x, y, pico) in enumerate(todos[:cuantos], 1):
            guardar(base / f"{tipo}_{k:02d}.wav", a[x:y], pico)
        print(f"{tipo}: {min(cuantos, len(todos))} sonidos (de {len(todos)} encontrados)")
    for tipo, (_, seg) in BUCLES.items():
        suyas = [a for _, a in tomas.get(tipo, ())]
        if not suyas:
            continue
        largas = [a for a in suyas if len(a) >= (seg + 1) * F]
        t = bucle(max(largas, key=lambda a: rms(a) / max(1, max(map(abs, a)))) if largas else unir(suyas), seg)       # la más pareja; si ninguna alcanza, todas juntas
        guardar_bucle(base / f"{tipo}_01.wav", t, tipo)
        print(f"{tipo}: {len(t) / F:.1f} s en bucle{' (corto: se va a notar la repetición)' if len(t) < seg * F * .5 else ''}")
    faltan = [t for t in (*TIPOS, *BUCLES) if t not in tomas and not list(base.glob(f"{t}_[0-9]*.wav")) and not (t == "puerta" and "puerta_abre" in tomas)]
    if faltan:
        print("Faltan (suenan con lo generado por código):", ", ".join(faltan))


if __name__ == "__main__":
    main(sys.argv[1])
