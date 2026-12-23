#!/usr/bin/env python3
"""Iconos de la pantalla del juego y la portada del manual: se dibujan aquí (cuadrícula de 64, un solo trazo redondo) y ImageMagick los convierte a PNG blancos con
transparencia; Unity les pone el color. Salen en Assets/Resources/Interfaz. Uso: python3 game/unity/interfaz.py [--hoja salida.png]
"""
import os
import subprocess
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.join(AQUI, "Assets", "Resources", "Interfaz")
L = 'fill="#fff" fill-opacity="0" stroke="#fff" stroke-opacity="1" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"'        # línea
D = 'fill="#fff" fill-opacity="0" stroke="#fff" stroke-opacity="1" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round"'      # línea delgada
R = 'fill="#fff" stroke="#fff" stroke-width="2" stroke-linejoin="round"'                               # relleno
P = 'fill="#fff" stroke="none"'

ICONOS = {
    "campana": f'<path {L} d="M14 45 C18 41 18 35 18 28 C18 19 24 13 32 13 C40 13 46 19 46 28 C46 35 46 41 50 45 Z"/><path {L} d="M32 8 L32 12"/><path {L} d="M26 53 C28 57 36 57 38 53"/>',
    # medidores
    "comida": f'<path {L} d="M20 9 L20 55"/><path {L} d="M11 9 L11 21 C11 27 15 29 20 29 C25 29 29 27 29 21 L29 9"/><path {L} d="M47 55 L47 9 C39 13 37 23 38 36 L47 36"/>',
    "pipi": f'<path {R} d="M32 7 C41 20 49 29 49 40 C49 50 41 57 32 57 C23 57 15 50 15 40 C15 29 23 20 32 7 Z"/>',
    "popo": f'<path {R} d="M16 34 C22 27 34 28 38 35 C42 42 37 50 27 51 C16 52 9 43 16 34 Z"/><path {R} d="M37 17 C44 13 53 17 53 25 C53 32 46 35 40 32 C33 29 31 21 37 17 Z"/><circle {P} cx="50" cy="46" r="6.5"/><circle {P} cx="21" cy="19" r="4.5"/>',
    "tripas": f'<path {L} d="M12 40 L12 18 C12 10 22 10 22 18 L22 30 C22 38 32 38 32 30 L32 18 C32 10 42 10 42 18 L42 30 C42 38 52 38 52 30 L52 14"/><path {L} d="M12 40 C12 50 20 53 28 50 C36 47 42 47 47 54"/>',
    # barra de arriba
    "sol": f'<circle {R} cx="32" cy="32" r="11"/><path {L} d="M32 7 L32 12 M32 52 L32 57 M7 32 L12 32 M52 32 L57 32 M14.3 14.3 L17.9 17.9 M46.1 46.1 L49.7 49.7 M14.3 49.7 L17.9 46.1 M46.1 17.9 L49.7 14.3"/>',
    "luna": f'<path {R} d="M50 39 C38 43 25 34 25 21 C25 16 26 12 29 9 C17 11 9 21 9 33 C9 46 19 56 32 56 C42 56 49 49 50 39 Z"/>',
    "moneda": f'<circle {L} cx="32" cy="32" r="23"/><path {L} d="M39 25 C37 20 25 20 25 26 C25 33 39 31 39 38 C39 44 27 44 25 39 M32 16 L32 20 M32 44 L32 48"/>',
    "camara": f'<path {L} d="M9 19 L40 12 L45 30 L14 37 Z"/><path {L} d="M45 21 L55 23"/><path {L} d="M25 36 L25 50 L10 50"/><circle {P} cx="35" cy="22" r="3.6"/>',
    # botones
    "mano": f'<path {L} d="M19 36 L19 18 C19 13 26 13 26 18 L26 31 L26 12 C26 7 33 7 33 12 L33 30 L33 15 C33 10 40 10 40 15 L40 32 L40 21 C40 16 47 16 47 21 L47 40 C47 50 41 56 32 56 C24 56 20 53 16 46 L10 36 C7 31 13 28 16 32 L19 36"/>',
    "soltar": f'<path {L} d="M32 9 L32 37 M20 26 L32 38 L44 26"/><path {L} d="M11 43 L11 53 L53 53 L53 43"/>',
    "lanzar": f'<path {L} d="M10 50 C16 28 32 17 52 18"/><path {L} d="M40 8 L53 18 L42 30"/><circle {P} cx="11" cy="51" r="6"/>',
    "puerta": f'<path {L} d="M16 55 L16 9 L43 9 L43 55 M8 55 L56 55"/><circle {P} cx="35" cy="33" r="4"/>',
    "palanca": f'<path {L} d="M12 12 L12 34 M12 20 L40 20 C46 20 50 24 50 29"/><path {L} d="M50 40 L50 55 M42 48 L50 56 L58 48"/>',
    "taza": f'<path {L} d="M13 9 L27 9 L27 30 M13 9 L13 30"/><path {L} d="M11 31 L54 31 C54 42 46 47 39 47 L39 56 L22 56 L22 46 C15 43 11 38 11 31 Z"/>',
    "sentarse": f'<path {L} d="M18 8 L18 36 L45 36 L45 56 M18 36 L18 56 M18 47 L45 47"/>',
    "levantarse": f'<path {L} d="M32 41 L32 9 M20 21 L32 9 L44 21"/><path {L} d="M12 55 L52 55"/>',
    "limpiar": f'<path {R} d="M27 9 C29 23 33 27 47 29 C33 31 29 35 27 49 C25 35 21 31 7 29 C21 27 25 23 27 9 Z"/><path {R} d="M49 38 C50 45 51 46 58 47 C51 48 50 49 49 56 C48 49 47 48 40 47 C47 46 48 45 49 38 Z"/>',
    "agua": f'<path {L} d="M9 21 L36 21 C46 21 50 26 50 35 M24 21 L24 11 M15 11 L33 11 M9 34 L30 34 C35 34 37 35 37 37"/><path {R} d="M44 43 C48 48 50 50 50 53 C50 57 47 59 44 59 C41 59 38 57 38 53 C38 50 40 48 44 43 Z"/>',
    "papel": f'<ellipse {L} cx="24" cy="18" rx="14" ry="9"/><path {L} d="M10 18 L10 43 C10 49 16 52 24 52 C28 52 31 51 33 50 M38 18 L38 42 L54 54 L54 30 L38 18"/><ellipse {P} cx="24" cy="18" rx="4.6" ry="3"/>',
    "comprar": f'<path {L} d="M14 22 L50 22 L54 55 L10 55 Z"/><path {L} d="M23 30 L23 17 C23 6 41 6 41 17 L41 30"/>',
    "comer": f'<path {L} d="M9 29 C9 16 20 10 32 10 C44 10 55 16 55 29 Z"/><path {L} d="M9 39 C14 45 18 34 24 39 C29 45 34 34 40 39 C45 45 50 34 55 39"/><path {L} d="M12 49 C13 54 17 55 22 55 L42 55 C47 55 51 54 52 49"/>',
    "correr": f'<circle {P} cx="42" cy="11" r="6.4"/><path {L} d="M18 25 L29 19 L38 25 L31 38 L41 45 L38 57 M31 38 L25 48 L11 48 M38 25 L44 32 L54 30"/>',
    "ropa": f'<path {L} d="M23 10 L9 19 L15 31 L20 28 L20 54 L44 54 L44 28 L49 31 L55 19 L41 10 C39 17 25 17 23 10 Z"/>',
    "clave": f'<circle {L} cx="21" cy="42" r="12"/><path {L} d="M30 33 L53 10 M43 20 L51 28"/>',
    "hablar": f'<path {L} d="M9 12 L55 12 L55 43 L31 43 L19 55 L19 43 L9 43 Z"/><circle {P} cx="20" cy="28" r="3.6"/><circle {P} cx="32" cy="28" r="3.6"/><circle {P} cx="44" cy="28" r="3.6"/>',
    "usar": f'<path {L} d="M25 39 L25 16 C25 10 33 10 33 16 L33 31 C44 32 51 34 51 42 C51 50 46 57 37 57 C30 57 26 54 22 48 L15 39 C13 34 19 32 22 36 L25 39"/><path {D} d="M15 20 C14 9 23 4 30 4 C38 5 43 10 43 18"/>',
    "energia": f'<path {R} d="M37 6 L13 36 L29 36 L25 58 L51 26 L35 26 Z"/>',
    "tele": f'<path {L} d="M8 13 L56 13 L56 46 L8 46 Z M22 56 L42 56"/><path {R} d="M27 22 L40 29.500 L27 37 Z"/>',
    "cerrar": f'<path {L} d="M15 15 L49 49 M49 15 L15 49"/>',
    "nadar": f'<circle {P} cx="47" cy="21" r="6.4"/><path {L} d="M9 36 L24 27 L18 18 L31 14 M24 27 L38 36"/><path {L} d="M7 49 C14 43 18 55 25 49 C32 43 36 55 43 49 C49 44 52 49 57 49"/>',
    # travesuras
    "travesura": f'<path {L} d="M13 22 L10 7 L23 14 C29 12 35 12 41 14 L54 7 L51 22 C57 37 48 56 32 56 C16 56 7 37 13 22 Z"/><path {L} d="M20 27 L27 31 M44 27 L37 31"/><path {L} d="M20 41 C27 49 39 48 45 38"/>',
    "pedo": f'<path {L} d="M22 45 C10 46 7 31 18 28 C17 15 34 11 39 21 C50 17 58 30 50 38 C49 45 42 46 38 44 C34 49 26 49 22 45 Z"/><path {D} d="M14 56 L18 53 M27 58 L29 54 M41 57 L40 53"/>',
    "toalla": f'<path {L} d="M32 7 C40 7 43 13 43 21 L43 43 C43 51 40 57 32 57 C24 57 21 51 21 43 L21 21 C21 13 24 7 32 7 Z"/><path {L} d="M21 25 L10 28 L10 37 L21 40 M43 25 L54 28 L54 37 L43 40"/><path {D} d="M32 18 L32 46"/>',
    # notificaciones
    "alerta": f'<path {L} d="M32 9 L57 53 L7 53 Z M32 25 L32 37"/><circle {P} cx="32" cy="45.500" r="3.2"/>',
    "medalla": f'<path {L} d="M20 7 L28 24 M44 7 L36 24"/><circle {L} cx="32" cy="40" r="17"/><path {R} d="M32 31 L34.600 37 L41 37.500 L36 41.500 L37.600 48 L32 44.500 L26.400 48 L28 41.500 L23 37.500 L29.400 37 Z"/>',
    "grupo": f'<circle {L} cx="22" cy="20" r="9"/><path {L} d="M6 54 C6 42 13 37 22 37 C31 37 38 42 38 54"/><path {L} d="M42 12 C52 12 52 28 42 28 M47 38 C55 40 58 45 58 54"/>',
    "listo": f'<path {L} d="M12 34 L26 48 L53 16"/>',
    "sobre": f'<path {L} d="M8 15 L56 15 L56 49 L8 49 Z M9 17 L32 36 L55 17"/>',
    "secreto": f'<path {L} d="M6 32 C15 18 24 14 32 14 C40 14 49 18 58 32 C49 46 40 50 32 50 C24 50 15 46 6 32 Z"/><circle {R} cx="32" cy="32" r="7.500"/>',
}


def manual():
    """El Manual de la Cochina Mayor: libreta de espiral, manchada, con su etiqueta de cuaderno escolar y adentro de una bolsa amarrada."""
    import random
    a = random.Random(9)
    fuente = os.path.join(SALIDA, "Ranchers-Regular.ttf")
    mancha = lambda x, y, r, c, o: "<path fill='%s' fill-opacity='%s' d='M%s Z'/>" % (c, o, " L".join(f"{x + r * q * (1 + .20 * a.uniform(-1, 1)):.1f} {y + r * w * (1 + .20 * a.uniform(-1, 1)):.1f}" for q, w in
                                                                                 ((__import__("math").cos(t / 22 * 6.2832), __import__("math").sin(t / 22 * 6.2832)) for t in range(22))))
    libreta = ["<rect x='118' y='118' width='424' height='580' rx='14' fill='#3b2a1a'/>"]                     # contraportada
    for k in range(4):                                                                                         # las hojas, chuecas y amarillas
        libreta.append(f"<rect x='{122 + k * 3}' y='{112 - k * 2}' width='412' height='576' rx='8' fill='{['#d9c9a0', '#e6d8b2', '#d2bf90', '#eadfbd'][k]}'/>")
    libreta.append("<rect x='112' y='96' width='420' height='580' rx='14' fill='#5f7037'/><rect x='112' y='96' width='420' height='120' rx='14' fill='#74883f'/><rect x='112' y='170' width='420' height='60' fill='#697b3b'/>")
    libreta.append("<rect x='520' y='100' width='12' height='572' rx='6' fill='#4a582a'/><rect x='112' y='664' width='420' height='12' rx='6' fill='#46532a'/>")
    for x, y, r, c, o in ((455, 560, 78, "#4a2f14", .85), (455, 560, 52, "#3a230d", .8), (196, 610, 46, "#4a2f14", .75), (490, 180, 34, "#7a5a1c", .6), (330, 640, 26, "#3a230d", .7), (200, 190, 30, "#8a7a22", .55), (400, 500, 14, "#3a230d", .8), (520, 480, 12, "#3a230d", .8), (360, 545, 9, "#3a230d", .8)):
        libreta.append(mancha(x, y, r, c, o))
    libreta.append("<circle cx='420' cy='190' r='44' fill='#3a230d' fill-opacity='0' stroke='#3a230d' stroke-width='7' stroke-opacity='.45'/>")       # el aro de una taza de café
    libreta.append("<rect x='172' y='268' width='306' height='196' rx='10' fill='#f3e9cf'/><rect x='184' y='280' width='282' height='172' rx='6' fill='#f3e9cf' stroke='#b3202a' stroke-width='5'/>")
    for k in range(15):                                                                                        # espiral
        y = 124 + k * 37
        libreta.append(f"<circle cx='140' cy='{y}' r='7' fill='#20160c'/><path d='M140 {y} C104 {y - 20} 84 {y + 4} 108 {y + 12}' fill='#fff' fill-opacity='0' stroke='#c9ced6' stroke-width='6' stroke-linecap='round'/>")
    bolsa = ("<path d='M60 250 C48 160 120 96 262 78 L300 20 L340 20 L372 78 C520 96 600 170 590 260 C606 420 604 600 580 716 C470 760 170 760 70 716 C44 600 46 420 60 250 Z' fill='#cfe3ea' fill-opacity='.20' stroke='#eaf6fa' stroke-width='5' stroke-opacity='.75'/>"
             "<path d='M262 78 C300 60 340 60 372 78 C340 92 300 92 262 78 Z' fill='#dceef4' fill-opacity='.65'/><path d='M300 22 C262 -4 236 8 250 34 C264 54 296 56 312 60 M336 22 C376 -6 402 8 390 34 C376 54 340 56 322 60' fill='#dceef4' fill-opacity='.45' stroke='#f4fbfd' stroke-width='4' stroke-opacity='.8'/>")
    for d, w, o in (("M96 300 C84 420 88 560 108 680", 14, .50), ("M124 260 C116 300 112 350 112 390", 7, .45), ("M556 240 C572 330 572 430 562 520", 10, .42), ("M282 96 C230 130 180 150 150 200", 6, .40), ("M352 96 C410 130 460 150 500 210", 6, .40), ("M200 716 C300 736 420 734 500 712", 8, .35)):
        bolsa += f"<path d='{d}' fill='#fff' fill-opacity='0' stroke='#ffffff' stroke-width='{w}' stroke-opacity='{o}' stroke-linecap='round'/>"
    caja = lambda c: f'<svg xmlns="http://www.w3.org/2000/svg" width="650" height="780" viewBox="0 0 650 780">{c}</svg>'
    tmp = os.path.join(SALIDA, "_libreta.png")
    subprocess.run(["magick", "-background", "none", "svg:-", "-font", fuente, "-gravity", "North", "-fill", "#7a1820", "-pointsize", "44", "-annotate", "+0+292", "MANUAL", "-fill", "#2b2118", "-pointsize", "27", "-annotate", "+0+342", "de la",
                    "-fill", "#7a1820", "-pointsize", "46", "-annotate", "+0+368", "Cochina Mayor", "-fill", "#5a4a34", "-pointsize", "20", "-annotate", "+0+422", "Grupo 3° B  ·  1987", "-gravity", "Center", "-distort", "SRT", "0.90 -6", tmp], input=caja("".join(libreta)).encode(), check=True)
    subprocess.run(["magick", tmp, "(", "-background", "none", "svg:-", ")", "-composite", "-define", "png:exclude-chunks=date,time", f"PNG32:{SALIDA}/manual.png"], input=caja(bolsa).encode(), check=True)
    os.remove(tmp)


def main():
    os.makedirs(SALIDA, exist_ok=True)
    for n, c in ICONOS.items():
        svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="768" height="768" viewBox="0 0 64 64">{c}</svg>'
        # todo blanco: solo cuenta la transparencia
        subprocess.run(["magick", "-background", "none", "svg:-", "-filter", "Lanczos", "-resize", "192x192", "-channel", "RGB", "-evaluate", "set", "100%", "+channel",
                        "-define", "png:exclude-chunks=date,time", f"PNG32:{SALIDA}/{n}.png"], input=svg.encode(), check=True)
    manual()
    print(f"{len(ICONOS)} iconos y el manual en {SALIDA}")
    if "--hoja" in sys.argv:
        fuente = os.path.join(SALIDA, "Ranchers-Regular.ttf")
        subprocess.run(["magick", "montage", "-font", fuente, *[f"{SALIDA}/{n}.png" for n in ICONOS], "-background", "#1b1e2e", "-geometry", "110x110+18+14", "-tile", "9x", sys.argv[sys.argv.index("--hoja") + 1]], check=True)


if __name__ == "__main__":
    main()
