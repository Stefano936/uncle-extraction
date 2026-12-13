# Sesión 25 · arquitectura del bar, luz y cuerpos de la tripulación

Rama `claude/s25-estetica`, desde `main` `a753067`. Pedido de Stefano: hacer «lo mejor posible en cuanto a estética y ambientación del lugar, diseño de personajes». Usó *Meltdown Crew* como referencia de nivel de calidad, no de estilo. No se copió nada: el diseño sigue siendo propio (bar montevideano de madrugada, tripulación de amigos del tío).

## Diagnóstico

1. **Los compañeros eran manos flotantes.** El prefab del jugador tenía cápsula, cámara y manos, pero no cuerpo. En cooperativo, a los otros jugadores solo se les veían dos manos en el aire. Era la mayor falta de diseño de personajes.
2. **El salón era una caja.** Tenía techo casi negro, paredes lisas de un solo plano, nada a la vista que contara cómo está construido el lugar y poco rebote de luz: todo lo que no tocaba un foco quedaba en negro plástico.

## Tripulación (`Scripts/Gameplay/CrewAvatar.cs`, `ToonMesh.cs`)

Hay cuatro personajes propios, uno por jugador según `OwnerClientId % 4`. Se distinguen por la silueta, sin depender solo del color:

| Aspecto | Cabeza | Torso | Silueta |
| --- | --- | --- | --- |
| **Gorra** | Gorra roja con visera | Campera azul abierta sobre remera crema | Base |
| **Rodete** | Rodete y anteojos redondos | Campera mostaza abierta sobre remera verde petróleo | Más bajo y angosto |
| **Barba** | Gorro de lana, barba y bigote | Buzo bordó con franjas | Más ancho y alto |
| **Rulos** | Rulos y auriculares al cuello | Campera verde abierta sobre remera mostaza | Intermedio |

- **Mallas:** todas son procedurales (lofts, elipsoides, miembros, tubos), con normales soldadas y caras hacia afuera; hay una prueba que lo verifica. La tela usa el mismo material con trama que la manga propia. No se importó ningún modelo de terceros.
- **Animación:** sale de lo que ya se replica y no agrega datos de red. Toma la velocidad de la posición, y el agachado, la caída, el esfuerzo y la mirada (`Yaw`/`Pitch`) del motor y las manos. Hay ciclo de paso con IK de dos huesos en piernas y brazos. Los brazos van a la mano real cuando agarra; suelta, cuelga y acompaña el paso. También hay pose de trastabillar, caída de espaldas, parpadeo, cejas y boca que se abre con el esfuerzo.
- **Jugador propio:** no ve su cuerpo (primera persona), pero proyecta su sombra (`ShadowsOnly`, solo los volúmenes grandes).
- **Solo visual:** sin colisionadores ni cuerpos rígidos; física, agarres y red no cambian. `-ueNoCrew` lo apaga y `-ueCrewLook 0..3` fuerza un aspecto.
- **Corrección en `PlayerMotor`:** en un cliente, el giro de los demás jugadores quedaba fijo en el del aparecer. Ahora el espejo toma el giro del transform replicado.

Primera versión contra la corregida en `capturas/sesion25/tripulacion_primera_vs_corregida.jpg`:
- Los brazos quedaban en jarra; ahora cuelgan con el codo atrás.
- La entrepierna colgaba como un pañal; se subió.
- Los ojos salían de perfil; ahora están hundidos en la cara.
- La remera salmón y el pantalón marrón de Rulos se leían como piel desnuda; ahora lleva remera mostaza y jean gris oscuro.

## Arquitectura y luz (`Editor/BarShell.cs`)

Se arma desde `BarDressing.Apply`, o sobre la escena guardada desde el menú *Uncle Extraction › Actualizar arquitectura y luz del bar* (sin regenerar ni cambiar el orden de los cuerpos físicos).

- **Techo:** chapa estampada (textura y normal propias) con vigas cada 3 m, ménsulas y losa.
- **Paredes:**
  - Friso de tablas verdes gastadas hasta 1 m, con zócalo, guardasillas, montantes y cornisa.
  - Pilastras que ritman los cuatro muros.
  - Manchas de humedad y mugre arriba (calcomanías transparentes).
- **Instalaciones a la vista:** conducto galvanizado con rejillas por la pared derecha, caños de cobre con llave roja detrás de la barra, cajas, tablero, enchufes y caños eléctricos.
- **Muebles:** banco corrido de cuero rojo contra la pared izquierda y torre de canillas de cerveza sobre la barra.
- **Luz:**
  - Ambiente de tres tonos (rebote cálido del piso y las paredes, frío arriba) y niebla 0,014.
  - Seis apliques de bronce con luz puntual, sin sombras.
  - `PostFX_Bar`: exposición +0,5, contraste 12, saturación 6, y sombras, medios y altos con un leve tono frío en sombras y cálido en altos.
- **Texturas:** generadas por `tools/art/make_shell_textures_s25.py` (semilla 25) en `Art/Materials/Textures/S25/`.

Ajustes en `BarAmbience`: los globos bajan 20 cm para no tocar el conducto, y la botella caída se corre fuera del banco.

**Colisión nueva:** solo `Banquette_Collision`, una caja estática contra la pared izquierda (z 0,35–5,75), lejos de la puerta, las rutas y la zona. Todo lo demás es visual.

Capturas antes/después (izquierda S24, derecha S25), en `capturas/sesion25/antes_despues_*.jpg`:
- salón
- barra
- techo
- karaoke
- fondo del menú

## Camioneta y menú (segunda tanda)

- **Caja de carga** (`BarShell.VanCargo`): era una caja de madera lisa, justo donde termina cada ronda. Ahora es una camioneta de fletes usada:
  - forro de terciado abajo;
  - rieles de amarre con ranuras a dos alturas;
  - arcos en el techo;
  - mantas de mudanza colgadas (azul y verde);
  - tres cinchas naranjas con criquet;
  - matafuego en su soporte y planilla con broche en el tabique;
  - burletes en la boca.

  Todo va pegado a paredes y techo, sin colisiones ni sombras; piso, zona, rampa y hojas no cambian. Antes/después en `capturas/sesion25/antes_despues_camioneta.jpg`.
- **Fondo del menú** (`Art/UI/Backgrounds/bar_night.png`): se volvió a renderizar con el bar nuevo. Muestra la tripulación entrando detrás del tío, que mira para otro lado, en la vista de la sesión 21: el tío a la derecha bajo SALIDA y los botones a la izquierda. Ver `capturas/sesion25/menu_nuevo.jpg`.
- **Globos:** `UpdateScene` ahora reaplica también la ambientación, en el mismo lugar de la jerarquía y con las mismas semillas. Así entran los globos (30 cm por debajo del conducto) y la botella movida, que antes no llegaban a la escena guardada.

## Mangas propias (tercera tanda)

- En primera persona, cada jugador ve las mangas y la piel de su personaje: campera azul (Gorra), mostaza (Rodete), buzo bordó (Barba) y campera verde (Rulos). Antes, los brazos eran azul marino para todos. El puño (`Cuff`), que da el aviso del agarre, no cambia. Ver `capturas/sesion25/mangas_primera_persona.jpg`.
- El nombre del compañero baja de 2,05 a 1,98 m: con el cuerpo visible, queda justo sobre la cabeza y no flotando.
- Revisado desde un cliente con ventana mientras el anfitrión arrastra al tío: el compañero aparece de espaldas tirando del tío, con gorra y campera.

## Camioneta por fuera (cuarta tanda)

`BarShell.VanBody`: desde la vereda era una caja crema con una franja. Ahora es la camioneta de fletes de un amigo:
- rotulado pintado a mano en los dos costados («FLETES» bajo la franja y «MUDANZAS · ACARREOS» arriba), legible desde cada lado;
- juntas y manija en la puerta de la cabina, y espejos laterales;
- luces de gálibo ámbar abajo y tres rojas en el dintel trasero;
- guardabarros detrás de las ruedas traseras;
- patentes «TIO 0405» adelante y atrás (la hora del reloj del bar);
- tierra que sube desde las ruedas.

Todo va por fuera de la caja, lejos de la boca trasera y de las hojas, sin colisiones ni sombras. Ver `capturas/sesion25/antes_despues_vereda.jpg`, `camioneta_costados.jpg` y `camioneta_frente.jpg`.

## Luz, sombras y reflejos (quinta tanda)

Diagnóstico: en el salón solo daban sombra los dos focos de la barra y el farol, así que la gente y el tío flotaban sobre el piso. No había sondas de reflexión: botellas, barra, piso y chapa reflejaban el cielo de la noche. El MSAA era 2x y el SSAO usaba calidad media.

- **Sombras** (`BarShell.Shadows`). Ahora dan sombra suave:
  - la luz de presentación del tío;
  - el relleno del salón;
  - las cuatro colgantes de las mesas;
  - el otro foco de la barra y el cenital del karaoke;
  - la luz de la caja de la camioneta.

  Una puntual con sombra ocupa seis caras del atlas. Con siete puntuales costaba ~1 ms de GPU en la RTX (medido con `-ueGfx pointshadows=0`). Por eso las colgantes pasaron a ser focos hacia abajo de 150°: una cara cada uno, y con pantalla la luz ya no subía. Siguen puntuales el relleno del salón y la luz de la caja de la camioneta, porque como foco no llegaba a las paredes de la caja. El relleno de la puerta no da sombra. En calidad Baja siguen apagadas, como antes (`GraphicsQuality`).
- **Reflejos** (`BarShell.Reflections`). Hay tres sondas en tiempo real que se dibujan una sola vez al cargar:
  - el salón, con proyección de caja;
  - la vereda;
  - la caja de la camioneta.

  `CamTour` registra que se dibujaron (256, 128 y 128).
- **Imagen.**
  - MSAA 4x en Alta.
  - SSAO con 12 muestras (calidad alta) y bloom de alta calidad, sin parpadeo en los neones.
  - Dithering en la cámara, para que no se escalonen los degradados oscuros.
  - FSR 1 para escalar la imagen en calidad Baja (75 %), en lugar del bilineal.
- **Cuadra de enfrente** (`BarShell.StreetBlock`, sobre el modelo `route_street` de la sesión 21). Agrega:
  - nombres pintados en los carteles de los locales;
  - la cruz verde encendida de la farmacia de turno, con su luz;
  - la luz del kiosco sobre la vereda;
  - tanques de agua y antenas en las azoteas;
  - cables que cruzan la calle.
- **Diagnóstico de rendimiento:** `-ueGfx "msaa=2;pointshadows=0;spotshadows=0;ssao=0"` apaga piezas para medir su costo con `perf_bench.ps1 -Extra`.
- **Costo** (1080p, sin VSync):

  | Equipo y calidad | Antes | Después |
  | --- | --- | --- |
  | RTX 3070 Ti, Alta | ~319 fps | ~200 fps |
  | Iris Xe, Alta | 52,6 fps | 36,3 fps |
  | Iris Xe, Baja (su calidad por defecto) | 151 fps | 124 fps |

  Por pieza, en la RTX: las sombras puntuales costaban ~1 ms (por eso pasaron a focos), el SSAO alto ~1 ms, y el MSAA 4x y las sombras de los focos casi nada.
- **Menú:** el fondo `bar_night.png` se volvió a capturar con la luz nueva.

## Sonido del bar (sexta tanda)

- **Rocola** (`JukeboxSynth`): un tema propio, sin grabaciones ni melodías de terceros. Es una cumbia lenta en la menor, de 16 compases y ~42 s, en bucle sin costura:
  - bajo de cumbia (fundamental y quinta), con armónicos fuertes para que se oiga en parlantes chicos;
  - piano eléctrico a contratiempo, con un colchón suave;
  - güiro, bombo y aro;
  - acordeón en la segunda mitad.

  Pasa por un «parlante viejo»: paso alto ~150 Hz, paso bajo ~4,5 kHz, saturación y alguna púa de disco. Suena en 3D desde el aparato, con caída logarítmica entre 3,5 y 30 m.
- **Ambiente** (`SfxSynth` «ambience»): 16 s sin bajón en la vuelta. Seis voces de ruido en la banda de la voz, cada una con su ritmo de sílabas y sus pausas, pasadas por un paso bajo (~1,6 kHz) para que suenen como gente del otro lado del salón. Encima van un fondo grave y vasos sueltos.
- **Pared:** con la cámara en la vereda o en la camioneta, la rocola y el murmullo bajan y se apagan con un filtro de 700–900 Hz.
- **Para escuchar sin abrir el juego:** `AudioPreview` escribe `rocola.wav` y `ambiente_bar.wav` en `.local-setup/audio`.

## Verificación

Resumen en `PROGRESS.md` (sesión 25):
- EditMode 84/85 y PlayMode 341/348, sin fallas.
- Bot solo sin gráficos: 4/4 PASS.
- Red en dos procesos (localhost): PASS. Cada proceso arma el cuerpo visible del otro.

Bot con ventana, `ui_audit` y `perf_bench`: no se pudieron correr con la pantalla apagada.

## Pendiente visual conocido

- **Motas en la piel lisa:** el SSAO pasó a 12 muestras (quinta tanda). En la captura de cerca de la tripulación ya no se distinguen.
- **Tío:** no se tocó. El PR #28 (Mateo) cambia su modelo y materiales.
