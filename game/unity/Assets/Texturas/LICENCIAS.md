# Recursos de terceros

Todos son **CC0** (dominio público): se pueden usar, modificar y distribuir en la app sin pagar ni dar crédito. Aun así, aquí se registra de dónde viene cada uno.

| Recurso | Fuente | Uso en el juego |
|---|---|---|
| Wood049 | [ambientCG](https://ambientcg.com/view?id=Wood049) | Madera de estantes y muebles |
| Carpet016 | [ambientCG](https://ambientcg.com/view?id=Carpet016) | Alfombras (convertida a gris neutro para teñirla) |
| Fabric030 | [ambientCG](https://ambientcg.com/view?id=Fabric030) | Telas de cojines (convertida a gris neutro para teñirla) |
| Kloofendal 48d Partly Cloudy (Pure Sky) | [Poly Haven](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky) | Cielo y reflejos |
| Personas (cuerpo, piel, ojos, cejas, pestañas, cabello, ropa, zapatos) | [MakeHuman system assets](http://files.makehumancommunity.org/asset_packs/makehuman_system_assets/) generadas con [MPFB2](https://extensions.blender.org/add-ons/mpfb/) | Ivette, la intendenta y la mano de la maestra |
| Kalam (negrita) y Bahiana | [Google Fonts](https://github.com/google/fonts), licencia OFL (`Resources/Interfaz/*-OFL.txt`) | Letras de la pantalla: diálogos y avisos; títulos, botones y travesuras |
| «Toilet flush.flac» (ᐃᓄᒃᑎᑐᑦ, 2022) | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Toilet_flush.flac) | Descarga del inodoro (`Audio/Muebles/descarga_inodoro.wav`, recortada) |

Las texturas de desgaste (tabique, pintura, granito, azulejos, concreto, metal, pasto, follaje, calcas) y la tela del vestido se generan por código en `game/blender/texturas_kinder.py` y `personas.py`: no son de terceros.

El atlas de lomos (`Lomos/lomos_color.png`) se genera por código en `game/blender/texturas.py`.

MPFB2 (el complemento de Blender) es GPL-3, pero no se distribuye con la app: solo se usa para crear los modelos, que son CC0.
