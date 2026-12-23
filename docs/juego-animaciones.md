# Juego · Animaciones

Hoy todos se mueven **por código** ([`Marcha.cs`](../game/unity/Assets/Scripts/Personajes/Marcha.cs)): caminar, correr, girar, respirar, platicar con las manos y los ademanes. No hace falta descargar nada para que funcione, y cada quien tiene su paso.

Las animaciones **grabadas de una persona real** se ven mejor en lo que tiene mucho detalle: bailar, trapear, sentarse, asustarse. Esas las puede bajar el usuario, y se combinan con lo que ya hay.

## De dónde sacarlas

**Mixamo** (mixamo.com, de Adobe). Es gratis con una cuenta de Adobe. Los personajes del juego ya tienen un esqueleto compatible, así que no hay que subirlos ahí.

1. Entra, pestaña **Animations**, y busca por el nombre de la tabla.
2. Si aparece la casilla **In Place**, márcala: el juego es el que mueve al personaje.
3. **Download** con: formato **FBX for Unity**, **Without Skin**, **30** cuadros por segundo, sin reducción de cuadros.
4. Guárdalo con el nombre de la primera columna en `game/unity/Assets/Animaciones/fuente/`.

Se pueden usar en el juego, pero no se deben repartir los archivos sueltos: el repositorio se queda privado.

## Lista, en orden de importancia

| Guardar como | Buscar en Mixamo | Para qué |
|---|---|---|
| `trapear` | *Mopping* o *Sweeping* | La intendenta |
| `limpiar_pared` | *Washing window* o *Wiping* | La intendenta |
| `sentarse`, `pararse` | *Stand to sit*, *Sit to stand* | Directora, Diana, niños |
| `susto` | *Scared* o *Surprised* | Al descubrir una travesura |
| `asco` | *Disgust* o *Covering nose* | Todas |
| `enojada` | *Angry gesture* | La dueña de la bolsa, la directora |
| `regano` | *Scolding* o *Pointing* | La directora |
| `risa` | *Laughing* | Maestras y niños |
| `llorar` | *Crying* | Miranda y su maquillaje |
| `vomitar` | *Vomiting* | Intoxicación en cadena |
| `retortijon` | *Stomach pain* | Diarrea |
| `buscar` | *Looking around* | Buscar culpable, la vigilanta |
| `agacharse` | *Crouch walk* | Infiltrarse |
| `borracha` | *Drunk walk* | La cantina |
| `bailar` | *Dancing* (la que más te guste) | Fiestas del pueblo |
| `nino_brinca` | *Jumping* o *Happy* | Recreo |
| `nino_berrinche` | *Tantrum* | Niños |

Con las primeras seis ya se nota el cambio. No hacen falta todas de una vez.
