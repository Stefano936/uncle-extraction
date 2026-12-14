# Estado del proyecto

## Punto de continuación · sesión 25 (noche del 2026-12-13)

- **`main`:** `98baf9b`, con las PR #63 a #110 fusionadas; la PR de esta rama es la siguiente. Cada una tiene su sección abajo, con pruebas y capturas.
- **Build de referencia:** sigue siendo `Builds/UncleExtraction` (0.17.0, `66b7e1c`). Las builds `Builds/UncleExtraction_S25*` son de verificación de cada rama y no la reemplazan. Antes de nombrar una, mirar `Builds/`: `S25E` y `S25G` se reusaron por error.
- **Método de cada arreglo:**
  1. Prueba PlayMode que falle con el código anterior (se comprueba volviendo a poner el archivo de `main`).
  2. Build desde el commit, para que `VERSION.txt` salga limpio.
  3. Capturas según lo que cambie:
     - interfaz: `ui_audit.ps1` en es_UY (15 variantes) y en (`-Quick`);
     - manos: `-ueGrabTour`;
     - escena y personajes: `-ueCamTour`.
  4. Mirar las capturas, no solo los resultados: la auditoría no ve texto que se sale de su botón, tamaños desparejos ni texto grande que quedó chico.
  5. Rama, PR, una consulta de CI y fusión.
- **Capa de render «Tio»** (bit 1, en `ProjectSettings/TagManager`): la usa la luz de relleno del tío para alumbrar solo a él. URP descarta las capas sin nombre: si se borra, la luz alumbra todo como antes y avisa en el log.
- **Ayudantes nuevos:**
  - `Ui.OneLine`, `Ui.FitOneLineSize`, `Ui.SameSize`, `Ui.SetSize` y `Ui.WidthAt`;
  - botones y columnas que crecen con `Ui.K`;
  - `PlayerHands.GripSurface` y `VisibleSurface`: la mano visible se apoya en la superficie de los colliders o, fuera de ellos, en la de la malla.
- **Candidatos siguientes:**
  - `MenuNavigationTests.Gamepad_TogglesCaptureView_AndRestoresResultsFocus`: la espera ahora va en dos tramos y anota los tiempos; si vuelve a fallar, el mensaje dice en qué tramo.
  - Los brazos propios ya no reciben la luz de relleno del tío. Ahora los alumbra solo el bar y se ven más oscuros (jean azul marino, manos tostadas). Si molesta en las zonas con poca luz, probar una luz suave propia de los brazos, en su propia capa de render y a distancia fija de la cámara.
  - `-ueQuitOnEnd` cierra el juego solo después de que arrancó el autopiloto. Si `-ueAutopilotDelay` es más largo que `-ueRoundTime`, la ronda termina y el proceso queda abierto: en una captura sola, usar una espera más corta que la ronda o cortarlo con `timeout`. No se cambió porque esa misma condición evita que cierre en la sala.
  - **El tío se engancha a veces en el umbral de la puerta del bar** (visto con el autopiloto: en 2 de 26 rondas, varias veces seguidas en la misma ronda; con la regla nueva el bot lo suelta y lo toma de otro lado y la ronda se gana). Mirar si a una persona le pasa igual en la prueba con jugadores; si molesta, revisar el marco y la hoja de la puerta, no al bot.
  - **El farol de la vereda y la mayoría de la escenografía de la calle se atraviesan.** Al probar una cápsula en la columna fallaron las dos variantes de cabeza en la abertura de `StuckRecoveryTests` (ver la sección del farol). Ese armado ya prueba varias distancias a la pared (PR #109); antes de darle colisión a la escenografía, correr `StuckRecoveryTests` completo.
  - **Cromado pixelado de cerca:** la torre de canillas (y todo `RS_Chrome`, suavidad 0,85, metálico) refleja la sonda del salón (256, HDR, caja) en un mip de 64 a 128 px, y con las botellas detrás se ve un grano en bandas. Probar bajar la suavidad del cromado a 0,75 o una sonda de 512, con banco de rendimiento.
  - **Regenerar escenas cambia el orden de creación de los objetos,** y con él cómo se resuelven los solapes iniciales de la física. Toda PR que regenere escenas corre `StuckRecoveryTests` además del grupo de siempre.
- **Primer arranque: más de 20 s sin ventana (causa medida; arreglo BLOCKED, ver la sección del primer arranque abajo).** Compilar con IL2CPP lo resuelve, pero necesita las herramientas de C++ de Visual Studio (licencia de Microsoft): es decisión de Stefano.
- **`net_smoke.ps1 -Build <carpeta>`** prueba una build de verificación (`UncleExtraction_S25*`) sin tocar la de referencia. El chequeo previo revisa esa build, y la de desarrollo solo si algún escenario la usa.
- **Sigue BLOCKED:** Relay e internet (sin proyecto de Unity Cloud), Steam, prueba en otra PC y grupos.

## Sesión 25 · una sola torre de canillas por lugar, con forma; el cenicero fuera de su base · rama `claude/s25-canilla`

- **Defectos:**
  - `bar_counter.fbx` tenía dos torres cromadas. La de x +0,45 de la barra (mundo x 4,95) quedaba encima de la torre de bronce en T de `BarShell.Taps` (5,05): dos torres y dos rejillas en el mismo lugar, visibles desde arriba.
  - La otra, frente al cantinero (mundo x 3,8), era una columna de 16 lados con tapa en cono, picos rectos de 8 lados hacia los clientes y manijas que eran cajas.
  - El servilletero de la barra era una caja cromada con un bloque blanco.
  - El cenicero de la barra (`BarAmbience`, en 3,75, 8,92) estaba metido en la base de esa torre.
- **Arreglos (`build_bar_s21.py`, función `tap_tower`):**
  - Se sacó la torre que se superponía con la de bronce.
  - La que queda tiene base, columna y cúpula torneadas (28 lados) y un travesaño con dos cuerpos de válvula.
  - Picos en cuello de cisne hacia el cantinero, como los de la de bronce.
  - Manijas torneadas de 15 cm, negra y bordó, y rejilla de goteo con ranuras bajo los picos.
  - El servilletero es una base y dos placas con las servilletas paradas, como el de la caja.
  - El cenicero pasa a (3,6, 8,70), del lado del cliente. Se regeneraron las escenas.
  - `--preview` agrega dos vistas de cerca de la torre (`tap_cliente`, `tap_cantinero`).
- **Visto y no cambiado:** el cromado de cerca muestra un grano en bandas (reflejo de la sonda; ver candidatos). La torre vieja tenía el mismo.
- **Captura:** `docs/capturas/sesion25/canilla.jpg` (arriba antes, al medio después, abajo la torre de los dos lados).

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| La barra desde arriba, la torre de cerca, la de bronce y la torre del lado del cantinero y del cliente | `S25QU` (antes), `S25QV` (`3e0c54e`) | Revisadas: una torre por lugar, picos sobre la rejilla, manijas a la vista, el cenicero libre |
| EditMode | `3e0c54e` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `SoloAttemptTests`, `RouteDressingTests`, `StuckRecoveryTests` y `BarmanTests` | `3e0c54e` (escenas regeneradas) | NOT_RUN: la tanda se cortó antes de terminar y la rama se fusionó a pedido de Stefano |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QV` | NOT_RUN: ídem |

- **Primero en la próxima sesión:** correr en `main` el PlayMode de la tabla (con `StuckRecoveryTests` y `BarmanTests`, porque las escenas se regeneraron) y el autopiloto de arrastre. El cambio es visual (el modelo de la barra se monta sin colisiones y el cenicero es decoración), pero no está verificado en juego más allá de las capturas.

## Sesión 25 · tío: la camisa abre en V limpia, sin solapas sueltas en la espalda ni cuña sobre el puño · rama `claude/s25-tio-pecho`

- **Defectos (en `build_uncle_s21.py`):**
  - La camiseta crema asomaba por un rectángulo de 30 cm elegido cara por cara (|x| < 0,15, de z 0,98 a 1,38). Tenía bordes escalonados de 3 a 4 cm, la parte de arriba en serrucho y tapetas verticales que no seguían ese borde.
  - En la espalda y los hombros había solapas cruzadas sueltas. El esqueleto del modificador Piel cerraba un lazo (cuello, trapecio, hombro, pecho) y ese modificador no admite lazos: generaba superficies que se cruzaban.
  - El anillo del cuello de la camisa estaba abierto atrás (caras 5 a 10, +Y), aunque el comentario decía adelante.
  - La piel del cuello era una caja |x| < 0,14 desde z 1,43, que tomaba la parte de arriba del trapecio: una franja de piel de hombro a hombro.
- **Arreglos:**
  - **V:** va del cuello abierto (x ±0,09 en z 1,41) hasta el primer botón (z 1,14) y sube hasta el cuello. Se corta en la malla con `bisect_plane`, así que el borde es una línea recta. Lleva dos botones debajo.
  - **Solapas descartadas:** se probaron tiras de 3 cm a lo largo de la V. Se despegaban o se hundían en el pliegue entre pecho y panza, y en la punta asomaban dos lengüetas. El corte limpio se lee mejor.
  - **Trapecio:** ya no se une al hombro, así que el esqueleto no cierra lazos.
  - **Cuello de la camisa:** abierto adelante (caras 21 a 26, −Y).
  - **Piel del cuello:** radial, por dentro del anillo del cuello, que tapa el borde.
  - **Borde de la manga:** se corta en la malla con `bisect_plane`, perpendicular al hueso al 55 % (el centro del puño). Antes, con el corte por centro de cara, una cara de piel pasaba el borde de arriba del puño en la parte de atrás del brazo (la cuña clara que quedaba pendiente de la PR #109). Ahora la piel empieza justo en t 0,55 y el puño cubre ±0,042.
  - **Caras ordenadas por material:** Unity ordena las submallas por la primera cara de cada material, y las escenas guardan los materiales del tío por índice. Sacar piezas cambió ese orden, y sin regenerar las escenas los brazos salían con el material de la bermuda y la V con el de la piel. Con las caras ordenadas, las submallas siguen siempre el orden de los materiales; además se regeneraron las escenas.
- **Comprobación en Blender:** vistas de cerca del cuello con un color distinto por material (frente, espalda y costado), y el cuerpo entero desde cuatro lados. Pesos: `check_weights.py` da 4588 vértices de manos y brazos, 0 fuera del brazo y 0 sin peso.
- **Pendiente para otra pasada:** un pliegue chico en la espalda, junto a un hombro (mucho menor que las solapas de antes).
- **Captura:** `docs/capturas/sesion25/tio_pecho.jpg` (arriba antes, abajo después).

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| El tío de frente, de tres cuartos, de espaldas y de lejos tras la barra | `S25QR` (antes), `S25QT` (`e884715`), `S25QU` (`22f09db`) | Revisadas: V recta con dos botones, sin solapas cruzadas ni franja de piel; materiales en su lugar (`S25QS`, sin regenerar escenas, tenía los brazos amarillos); en `S25QU`, sin la cuña sobre el puño |
| EditMode | `e884715` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `SoloAttemptTests`, `RouteDressingTests` y `StuckRecoveryTests` | `e884715` (escenas regeneradas) | PASS: 225/236, 0 fallas, 11 omitidas; la prueba de la cabeza en la abertura arma en el lugar original y el bot cierra en 3,6 s y 5,1 s |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QU` (`22f09db`; `VERSION.txt` marca cambios sin commitear: eran solo `PROGRESS.md` y la captura de `docs/`) | PASS: 14/14 Success, 19,7 a 57,8 s, 0 excepciones; 10 avisos de «trabado», que el bot resuelve |

## Sesión 25 · tío: la manga y el ruedo con borde limpio · rama `claude/s25-tio-manga`

- **Defecto:** bajo el puño de la manga se veía una cruz roja de bordes escalonados sobre el brazo desnudo. En `build_uncle_s21.py` cada cara del cuerpo elegía camisa o piel según su centro, con cortes fijos en x (0,55) y z (1,20). El brazo está inclinado, así que el borde de la manga salía escalonado cara por cara y quedaban cuatro caras de camisa sueltas sobre la piel.
- **Manga:** ahora se corta perpendicular al hueso del brazo, al 55 % de su largo, justo donde va el puño, que tapa el borde.
- **Ruedo:** el corte entre camisa y bermuda pasa de 0,965 (justo bajo el ruedo, donde asomaba una cara de bermuda) al centro del cinturón (0,935), que tapa el escalón.
- **Comprobación en Blender:**
  - Caras de camisa por debajo del puño: 0 (antes 4); caras de bermuda por encima del ruedo: 0 (antes 1). Toda la camisa del brazo queda dentro de la banda del puño (t ≤ 0,59).
  - Pesos sin cambios (`check_weights.py`: 4584 vértices de manos y brazos, 0 fuera del brazo, 0 sin peso).
  - Se regeneraron `art_source/uncle_s21/` y `Kit3D/uncle_s21.fbx`, que conserva su GUID; no hace falta regenerar escenas.
- **También en esta rama:** el armado de una prueba de la camioneta que estaba rota en `main` (ver la nota bajo la tabla).
- **Pendiente para otra pasada:**
  - Una cuña clara en el borde del puño.
  - El borde escalonado y unas astillas rojas entre la camisa abierta y la camiseta crema, junto al cuello (mismo tipo de corte por centro de cara). Hecho en `claude/s25-tio-pecho`.
- **Captura:** `docs/capturas/sesion25/tio_manga.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| El tío de espaldas, de costado y de frente | `S25QQ` (antes), `S25QR` (`bfc00ce`) | Revisadas: sin la cruz roja ni el escalón; la manga termina en el puño |
| EditMode | `bfc00ce` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests` y `StuckRecoveryTests` | `bfc00ce` | FAIL 223/236: fallan los 2 casos de `Bot_UncleInVanWithHeadOut_TucksHimIn_AndCloses`; también fallan en `main` (ver abajo) |
| `StuckRecoveryTests` con el armado corregido | `ca0a228`, escenas de `main` | PASS: 19/26, 0 fallas, 7 omitidas; arma a 0,2 m del lugar original y el bot lo mete y cierra en 3,6 s y 5,1 s |
| `StuckRecoveryTests` con el armado corregido, con otra regeneración de escenas (no versionada) | `ca0a228` | PASS: 19/26, 0 fallas; arma en el lugar original |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QR` | PASS: 14/14 Success, 17,6 a 40,4 s, 0 excepciones |

- **Prueba de la camioneta rota desde la PR #106:** `Bot_UncleInVanWithHeadOut_TucksHimIn_AndCloses` falla en `main` desde la fusión de #106. Bisección por fusiones: #105 PASS, #106 FAIL; dentro de #106, el timbre y el balde PASS y la tapa de la barra FAIL.
  - Lo que falla es el armado, no lo que se prueba. La prueba teletransporta al tío acostado con la pelvis a 0,66 m del eje, y `TeleportTo` deja los brazos abiertos (pose de reposo del rig): la mano izquierda arranca dentro de `Van_Side_L` (cara interna en x −1,15). Con las escenas de #106 el antebrazo quedaba dentro de la pared (`van.stuck`, registrado con una línea de depuración temporal: «Part_forearm.L atraviesa Van_Side_L»).
  - Regenerar las escenas de `main` sin cambiar nada lo hace pasar otra vez. Depende del orden en que la escena regenerada crea los objetos, no del contenido de #106.
  - El armado ahora también prueba 0,1, 0,2 y 0,3 m hacia el eje; la cabeza sigue en la franja de la hoja izquierda (x −1,15 a 0). Las condiciones del armado y la comprobación del bot no cambian.
  - Lección: `StuckRecoveryTests` va en el grupo de pruebas de cada PR que regenere escenas (no corría desde #101).

## Sesión 25 · botellas del estante de la barra con forma · rama `claude/s25-botellas-estante`

- **Perfiles:** las botellas de los tres estantes de vidrio detrás del cantinero (`build_bar_s21.py`, dentro de `bar_counter`) tenían perfiles de 6 puntos con el hombro en cono recto y 12 lados; de cerca se veían facetadas. Ahora tienen el hombro redondeado, el pico con labio y 20 lados.
- **Etiquetas:** cada etiqueta sigue el corrimiento en profundidad de su botella. Antes quedaban todas en z 0,98 y algunas flotaban afuera del vidrio. Además quedan dentro del tramo recto del cuerpo.
- **Captura:** `docs/capturas/sesion25/botellas_estante.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Estante de frente, de cerca y de costado; la barra desde el salón | `S25QP` (antes), `S25QQ` (`31f5c95`) | Revisadas: hombros redondos, labio, etiquetas pegadas a cada botella |
| EditMode | `31f5c95` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests` y `FloorWearTests` | `31f5c95` | PASS: 207/211, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QQ` | PASS: 14/14 Success, 17,7 a 92,6 s, 0 excepciones; la ronda larga es el atasco conocido junto a la puerta de entrada (ver lámparas colgantes) |

## Sesión 25 · lámparas colgantes con pantalla esmaltada · rama `claude/s25-lamparas`

- **Pantallas:** las cuatro colgantes de las mesas eran un cilindro verde plano con una esfera colgando debajo. Ahora tienen una pantalla de chapa (malla de revolución: verde por fuera con el borde enrollado y esmalte crema por dentro), portalámparas, florón en el techo y la lamparita metida adentro. Las luces, sus nombres y sus posiciones no cambian.
- **Esmalte que brilla un poco:** desde la sesión 25 la luz de cada colgante es un foco hacia abajo (`BarShell.Shadows`), así da sombra con una sola cara del atlas. Ese foco no alcanza el interior de la pantalla, que queda por encima, y desde abajo se veía negro. El esmalte tiene una emisión cálida suave, como si lo iluminara la lamparita.
- **`BarAmbience.Lathe` y `MeshObj`** pasan a `internal` para usarlos desde `BarDressing`.
- **Captura:** `docs/capturas/sesion25/lamparas_colgantes.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Colgantes de cerca, desde abajo y a lo lejos | `S25QN` (antes), `S25QO` (interior negro), `S25QP` (`2b66a43`) | Revisadas: pantalla con forma, interior claro y la lamparita adentro |
| EditMode | `2b66a43` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests` y `FloorWearTests` | `2b66a43` | PASS: 207/211, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QP` | PASS: 14/14 Success, 20,7 a 111,6 s, 0 excepciones (ver la nota de abajo) |
| Segunda serie de arrastre | `S25QP` | PASS: 14/14 Success, 16,7 a 105,9 s, 0 excepciones |
| Series de control con la build anterior | `S25QL` (`035f93c`, sin timbre, tapa ni lámparas) | PASS ×3: 14/14 cada una; 16,7 a 41,9 s, 18,2 a **223,9** s y 19,1 a 67,1 s, 0 excepciones |
| Banco de vistas fijas 1280×720 alto, ×2 | `S25QL` frente a `S25QP` | Igual: ≈354 fps con sincronía vertical (p95 2,78 ms) y ≈500 sin ella, en las dos |

- **Nota sobre las rondas largas:** tres series seguidas tras el timbre y la tapa (`S25QN`, `S25QP` ×2) tuvieron una ronda de 84 a 112 s, contra un máximo de 34 a 60 s en las series anteriores de la sesión. Antes de fusionar se buscó la causa:
  - La escena tiene los mismos colisionadores y cuerpos antes y después (49 cajas, 5 esferas, 11 cápsulas, 17 cuerpos).
  - El único cambio de código en tiempo de juego es el dibujo del timbre, sin colisión.
  - El rendimiento es igual, y ningún código de juego busca adornos por nombre ni por renderizador.
  - Con la build anterior (`S25QL`) aparecieron rondas de 224 y 67 s.
  - En todos los casos el atasco es el mismo: el tío cae a 40 cm de la puerta de entrada, por dentro (0; −1,5; la pared y la puerta batiente están en z −2,0). Sigue sacudiendo desde el piso, y el autopiloto no logra pasarlo con la puerta a −54° o −29°.
  - Conclusión: es variación del recorrido, que ya existía, y no una regresión. La puerta como punto de atasco queda anotada para revisarla en una prueba con personas; no se ajusta el juego para el autopiloto.

## Sesión 25 · timbre y balde de hielo con forma; la tapa de la barra a su altura · rama `claude/s25-balde-timbre`

- **Timbre de la barra (`BarProps.BuildBell`):** era una esfera aplastada sobre un disco. Ahora tiene base de madera torneada, cúpula de bronce con el labio abierto y botón sobre su varilla. El botón va dentro de la cúpula y se sacude con ella. Las mallas se arman una vez por sesión (la campana se rearma en cada ronda) y no tienen colisión.
- **Balde de hielo:** era un cilindro de cromo oscuro con dos tubos encima. Ahora es de acero cepillado con el borde enrollado, tiene agua del hielo derretido, 14 cubitos de vidrio y dos botellas con el perfil de la de mesa, metidas en diagonal.
- **Tapa de la barra a 1,08 m:** el modelo (`build_bar_s21.py`) terminaba a 1,065. En cambio, su colisionador y todo lo modelado encima (canillas, rejillas de goteo, el cajón de la caja «y 1,08 .. 1,16», la bandeja de vasos y el servilletero) estaban a 1,08, así que flotaban 1,5 cm. El decorado de encima estaba a 1,085 y la base del timbre empezaba en `BellPos` (1,13), 5 cm en el aire.
  - Ahora la tapa termina a 1,08 (`BarProps.CounterTopY`) y el decorado, las canillas del casco y el timbre se apoyan en ella.
  - `BellPos` sigue siendo el punto de mira y de sonido. No se movió ningún colisionador.
- **Captura:** `docs/capturas/sesion25/balde_timbre_tapa.jpg` (antes y ahora: balde y timbre, timbre al ras de la tapa, caja registradora al ras).

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Balde, timbre y la tapa al ras (timbre, maní, vasos, caja, canillas) | `S25QL` y `S25QM` (antes), `S25QN` (`1f2a17a`) | Revisadas: todo apoyado en la tapa, sin luz por debajo |
| EditMode | `1f2a17a` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests`, `FloorWearTests` y `BarmanTests` | `1f2a17a` | PASS: 209/213, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QN` | PASS: 14/14 Success, 20,9 a 84,0 s, 0 excepciones. La de 84 s es la más larga de la sesión; ningún colisionador, cuerpo ni dato de red cambió en esta rama, así que se toma como variación del recorrido |

## Sesión 25 · botellas y vasos tirados con forma; la tarima con su papel picado · rama `claude/s25-botellas-tiradas`

- **Botellas y vasos:** las botellas tiradas (dos en el piso y una caída en una mesa) y los vasos rojos de fiesta (dos en el piso y uno parado en la tarima) eran cilindros sin cuello ni boca. Ahora usan el perfil de la botella de mesa y uno nuevo de vaso de plástico (cónico, pared fina con labio).
- **`BarAmbience.Lying`:** acuesta una malla de revolución de costado, centrada donde estaba el cilindro. Si es cónica la inclina el medio ángulo del cono, así apoya a lo largo de un costado sin hundirse ni quedar en el aire.
- **Papel picado de la tarima:** la condición decía `p.x > -6.0f` en vez de `-8.9f`. Solo una franja de 10 cm subía a la tarima (x −8,9 a −5,9, z desde 7,4, tapa a 0,245) y el resto quedaba enterrado dentro de ella, a la altura del piso. Ahora se ve el papel picado sobre la tarima.
- **Botella junto a la tarima:** estaba en (−6,2; 8,0), dentro de la huella de la tarima y a la altura del piso, o sea enterrada (el cilindro de antes también). Ahora está acostada sobre la tarima.
- **Captura:** `docs/capturas/sesion25/botellas_tarima.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Vasos y botellas del piso, la mesa y la tarima | `S25QJ` (antes), `S25QK`, `S25QL` (`035f93c`) | Revisadas: con cuello y boca, apoyados de costado; la tarima con papel picado y la botella encima |
| EditMode | `035f93c` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests` y `FloorWearTests` | `035f93c` | PASS: 207/211, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QL` | PASS: 14/14 Success, 20,0 a 42,3 s, 0 excepciones |

## Sesión 25 · vajilla con forma: maní, vasos, ceniceros, botellas y servilletero · rama `claude/s25-vajilla`

La vajilla de la barra y de las mesas estaba hecha con primitivas: el cuenco de maní eran dos esferas aplastadas y parecía un botón de concurso, los vasos eran tubos macizos opacos, los ceniceros discos, las botellas dos cilindros apilados y el servilletero un bloque. Ahora tienen forma:

- **`BarAmbience.Lathe`:** genera mallas de revolución a partir de un perfil (radio, altura). El perfil va del eje abajo hacia afuera, sube por la pared y baja por adentro, así cada cara mira hacia donde se la ve; un punto repetido deja una arista viva, y la costura promedia las normales.
- **Cuenco y maní:** cuenco esmaltado con pie y borde. Adentro, un montón de 70 maníes (`PeanutHeap`, elipsoides con giro y tamaño al azar, dentro de la pared interior) sobre una cama en forma de domo para que no se vea el fondo.
- **Vasos y cerveza:** vasos cónicos con pared, fondo grueso y la cerveza adentro (malla aparte por nivel de llenado). Incluye los 4 boca abajo de la barra. `Glass_Clear`, que usan solo estos vasos, pasó a vidrio transparente que conserva el reflejo, sin sombra: la cerveza se ve a través de la pared.
- **Ceniceros:** de chapa con labio; dos tienen un cigarrillo apoyado en el borde, con el filtro afuera.
- **Botellas de mesa:** de una pieza con hombro, cuello y pico, del mismo alto y con el mismo nombre (`RouteDressingTests` sigue contando 5).
- **Servilletero:** base y dos placas, con las servilletas paradas que asoman.
- **Alcance:** mismos nombres y lugares; solo presentación, sin colisión.

Problemas encontrados en el camino:

- **Maníes negros** en la primera build (`S25QF`): el orden de los triángulos de los elipsoides estaba invertido, así que se veían las caras de adentro. Corregido en `0bd7803`.
- **Fallo de la build:** «Unable to rename state file `Library/Bee/TundraBuildState.state`»: el `.state.map` viejo existía y bloqueaba el cambio de nombre, y Unity lo informó como error de scripts. Se borró ese archivo de caché y la build pasó.
- **Carpeta sobrante:** la build fallida dejó `Assets/Resources/PerformanceTest*.json` (el paquete de pruebas de rendimiento la crea antes de la build y la borra al terminar). Al limpiarla se borró por error `Assets/Resources.meta`, que está versionado desde una sesión anterior; se restauró desde git y se rehízo la build con el árbol limpio (`S25QH`).
- **Captura:** `docs/capturas/sesion25/vajilla.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Cuenco, vasos, mesas y cenicero de cerca | `S25QE` (antes), `S25QF`, `S25QH`, `S25QI`, `S25QJ` (`86e3640`) | Revisadas: maní con color y lleno, vasos transparentes con cerveza, botellas con cuello, cigarrillo en el borde |
| EditMode | `86e3640` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests`, `BarmanTests` y `FloorWearTests` | `86e3640` | PASS: 209/213, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QJ` | PASS: 14/14 Success, 19,6 a 52,4 s, 0 excepciones |

## Sesión 25 · la caja registradora tiene visor de verdad · rama `claude/s25-caja-registradora`

La caja registradora de la barra era una caja negra con un rectángulo magenta liso: el mismo material que la tira de luz de la tarima, como la pantalla de un celular. Además tenía una chapa de acero del lado del cliente. Ahora es una registradora de plástico beige de las de antes:

- **Cajón:** abajo, con junta y cerradura del lado del barman.
- **Teclado:** inclinado 12° hacia el barman, con teclas crema y la columna roja (total, efectivo) a su derecha.
- **Visor:** mira al salón, vidrio oscuro con «12.50» en dígitos verdes de siete segmentos, como un tubo fluorescente.

Detalles:

- **Modelo:** `build_bar_s21.py` (funciones `till` y `digits`). La huella es la misma de antes (x ±0,18, z 0,05 a 0,35 en el marco de la barra).
- **`--only`:** el script acepta `--only bar_counter,...`. Se reexportaron solo `bar_counter.fbx` y `bar_s21.blend`.
- **Materiales:** `RouteS21Setup` crea `RS_TillBody`, `RS_TillGlass` y `RS_TillDigit` y agrega sus reasignaciones a todas las FBX, como con los otros `RS_*` (de ahí los cambios en los `.fbx.meta`). También reescribió el alfa del color de emisión de las 4 botellas `RS_Bottle*` con el valor que genera (0,35 → 0,12); URP no usa ese alfa.
- **Cuenco de maníes:** quedaba metido en el frente de la caja nueva. Se corrió 15 cm hacia el cliente (`BarAmbience`, z 8,87 → 8,72).
- **Primera build (`S25QD`):** la coma salía después del último dígito («1250.») y la columna roja quedaba a la izquierda del barman. Corregido en `3fefd2e`.
- **Captura:** `docs/capturas/sesion25/caja_registradora.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Vistas de control de Blender | `876635a` | Cuerpo beige y «1250» legible |
| Caja desde el cliente, de cerca, desde el barman y la barra de lejos | `S25QC` (antes), `S25QD`, `S25QE` (`3fefd2e`) | Revisadas: «12.50» legible, teclado hacia el barman, cuenco fuera de la caja |
| `RouteS21Setup`: materiales sin asignar | `3fefd2e` | 0 en las 12 FBX |
| EditMode | `3fefd2e` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests`, `BarmanTests` y `FloorWearTests` | `3fefd2e` | PASS: 209/213, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QE` | PASS: 14/14 Success, 19,5 a 60,2 s, 0 excepciones |

## Sesión 25 · el piso del salón tiene historia · rama `claude/s25-piso-gastado`

El piso de baldosas se veía igual de pared a pared. Ahora tiene el desgaste de un bar con años:

- **Paso gastado:** en la entrada, en el camino de la puerta a la barra (por donde se saca al tío), frente a la barra, alrededor de tres mesas y frente a la rockola.
- **Marcas de taco y de patas arrastradas:** bajo las sillas y las banquetas de la barra, y en el camino de la puerta.
- **Cerveza seca:** bajo dos banquetas, las mesas, la rockola y el banco, con el borde más oscuro y gotas alrededor. Hay dos vasos volcados, uno junto a la banqueta del tío.

Detalles:

- **Atlas:** `s25_floorwear` (2×2, color y alfa), generado por `tools/art/make_shell_textures_s25.py`. Va al final del script: el generador comparte la semilla, así que las otras texturas no cambian (verificado: `git status` solo mostró la nueva).
- **Geometría:** `BarShell.FloorWear` arma un solo lote transparente (`shell_floor_wear`, una llamada de dibujo) con los lugares en `BarShell.FloorWearSpots`. Las capas van en orden: paso, marcas, manchas. Los quads están a 6,5 mm, entre el tope de la baldosa (4 mm) y el papel picado (12 mm). Sin colisión ni sombra, con el atlas en `Clamp`.
- **Primera pasada:** casi no se veía con la luz cálida y tenue, y las marcas parecían pelos. Se oscurecieron el paso y la cerveza, y las marcas quedaron cortas y anchas.
- **Prueba:** `FloorWearTests` exige el lote sin colisión ni sombra, transparente y sin repetir, con al menos 25 quads, todos dentro del salón y entre la baldosa y el papel picado.
- **Captura:** `docs/capturas/sesion25/piso_gastado.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Vistas del piso: centro, puerta, barra, mesas, de cerca junto al tío | `S25QA` (antes), `S25QB` (primera pasada), `S25QC` (`110ac5d`) | Revisadas: se lee el paso hacia la barra, la cerveza junto a las banquetas y la rockola, el vaso volcado a los pies del tío |
| EditMode | `110ac5d` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests`, `FloorWearTests` y `PuddleTests` | `110ac5d` | PASS: 208/212, 0 fallas, 4 omitidas; `FloorWearTests` pasa |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QC` | PASS: 14/14 Success, 17,6 a 43,7 s, 0 excepciones |

## Sesión 25 · la camioneta tiene parabrisas y sin juntas en el aire · rama `claude/s25-parabrisas`

La camioneta que se ve es `route_van`, el modelo de `build_route_s21.py` que monta `RouteDressing`; la caja de `BarDressing` queda oculta. Al mirarla de cerca aparecieron dos fallas.

- **Parabrisas:** el vidrio se corría por la normal de la cara inclinada con −0,012. Esa normal, `(0, d.z, −d.y)`, apunta hacia afuera, así que el vidrio quedaba 1,2 cm adentro de la cabina maciza y no se veía. De frente, la camioneta no tenía parabrisas, solo chapa crema, y los limpiaparabrisas también estaban enterrados. Ahora el vidrio apoya sobre la cara (+0,008) y los limpiaparabrisas van encima (+0,026).
- **Junta delantera de la puerta de la cabina (modelo):** subía hasta 2,2 m en z −13,5, donde el parabrisas baja el techo a unos 2,0 m. Ahora llega a 1,9.
- **Juntas, manija y espejo en el aire:** `BarShell.VanBody` (de esta sesión) ponía juntas de puerta (z −12,55 y −14,42, hasta 2,05 m), una manija y un espejo en z −14,38, pensados para la caja de frente recto de `BarDressing`. Con `route_van` las juntas formaban un marco negro en el aire sobre el capot, y había dos espejos y dos manijas. Esas piezas pasaron a lotes propios (`shell_van_cab_rubber`, `_iron`, `_mirror`) y `RouteDressing` las oculta cuando monta `route_van`. El lote `shell_mirror` era solo ese espejo y se borró.
- **Prueba:** `RouteDressingTests` exige los 3 lotes `shell_van_cab_*` ocultos. Sin la llamada que los oculta, FALLA: «shell_van_cab_rubber es de la carroceria recta y debe ocultarse con route_van».
- **Script:** `build_route_s21.py` acepta `--only route_van,...` para exportar solo lo que cambió. Esta vez se reexportaron `route_van.fbx` y `route_s21.blend`; las otras FBX no cambiaron.
- **Captura:** `docs/capturas/sesion25/camioneta_parabrisas.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Vistas de control de Blender (`--preview`) | `d9400e0` | Parabrisas visible, junta dentro de la carrocería |
| Frente, cabina de costado y desde arriba | `S25PZ` (`d9400e0`), `S25QA` (`db6698f`); antes con `S25PY` | Revisadas: parabrisas, un espejo, una manija, sin marco en el aire |
| `RouteDressingTests` sin `HideBoxVanCab` | `db6698f` con la llamada quitada | FAIL, como se esperaba (prueba negativa) |
| EditMode | `db6698f` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests` y `StuckRecoveryTests` | `db6698f` | PASS: 225/236, 0 fallas, 11 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25QA` | PASS: 14/14 Success, 21,0 a 34,2 s, 0 excepciones |

## Sesión 25 · pelo de la tripulación y del barman · rama `claude/s25-pelo`

De cerca, el barman parecía llevar un casco: el pelo engominado (`Hair.Slick`) bajaba hasta las cejas, era mate y tenía el borde dentado sobre la frente, con una raya de luz por el medio. Los cuatro aspectos de la tripulación comparten el mismo casquete (`CrewAvatar.HairCap`), debajo de la gorra, el gorro, el rodete y los rulos.

- **Borde dentado:** el casquete era de 40×12 y su primer anillo quedaba 4 mm adentro del cráneo. El borde visible era el corte contra el cráneo facetado (32×24). Ahora es de 96×16 y el borde se apoya 1,2 mm sobre la piel; el grosor sube en tres filas.
- **Raya de luz en la frente:** `Shell` cierra la vuelta con columnas duplicadas en q = 0, justo en el medio de la frente, y `RecalculateNormals` no las une. Con `wrap: true` se promedian las normales de la costura. La barba no da la vuelta y no cambia.
- **Peinado del barman:** la línea del pelo subió de 0,30 a 0,48 y deja ver las cejas. La raya al costado se marca más (0,05 → 0,1) y el material brilla (suavidad 0,62; la tripulación sigue en 0,28). Cada avatar crea sus propios materiales, así que no se mezclan.
- Todo es de tiempo de ejecución (`Scripts/Gameplay/CrewAvatar.cs`): no hubo que regenerar escenas.
- **Captura:** `docs/capturas/sesion25/pelo_barman.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Barman de frente y de costado; caras de gorra y rulos con `-ueCrewShow` | `S25PY` (`f47b212`) contra `S25PX` | Revisadas; borde limpio, sin raya en la frente, cejas a la vista |
| EditMode | `f47b212` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: grupo de siempre, `RouteDressingTests`, `BarmanTests` y `CrewAvatarTests` | `f47b212` | PASS: 212/216, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25PY` | PASS: 14/14 Success, 15,3 a 40,7 s, 0 excepciones |

## Sesión 25 · afiches y papeles viejos: borde gastado, el de tango lejos de la pilastra, títulos dentro de la lámina · rama `claude/s25-papeles-viejos`

- **Borde gastado de `Aged`:** usaba `Mathf.SmoothStep(0f, 0.12f, edge)`, que interpola entre 0 y 0,12 y no es el `smoothstep` de los shaders. Los papeles salían oscurecidos parejo (×0,78–0,79), sin borde gastado. Con `Ss` el centro conserva el color y el último 12 % se oscurece. Se ve en los afiches de adentro, los cuatro pegados afuera y el recorte de diario.
- **Afiche de tango:** su marco (z 5,6; 60 cm de ancho) terminaba justo contra la pilastra de z = 6 y su aplique. Pasó a z 5,4, en `BarDressing` (marco) y `BarAmbience` (lámina, título y luz de cuadro). Ahora deja 20 cm, igual que el de la final contra la pilastra de z = 3.
- **Títulos de los afiches:** «CERVECERÍA» y «GRAN FINAL» pasaban un 3 % el ancho de la lámina y montaban el marco. Bajaron de 0,0075 a 0,0068.
- **Captura:** `docs/capturas/sesion25/afiches.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Afiches de frente, muro izquierdo, afiches de la calle y recorte | `S25AG` (`06a8e2a`), `S25PW` (`410d5ea`), `S25PX` (`2aa313a`); antes con `S25VA` | Revisados; títulos dentro de la lámina y afiche separado de la pilastra |
| EditMode | `2aa313a` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: menú, interfaz, flujo, sesión 17, entrada real, guía, avisos, autopiloto en solitario y `RouteDressingTests` | `2aa313a` | PASS: 206/210, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25PX` | PASS: 14/14 Success, 18,8 a 49,0 s, 0 excepciones |

## Sesión 25 · las ventanas del frente muestran la calle · rama `claude/s25-ventanas`

Desde adentro, las dos ventanas del frente (a 4,8 m de cada lado de la puerta) eran un vidrio azul oscuro liso bajo las persianas. Desde la puerta y desde el salón parecían dos paneles apagados.

- **Vista nueva:** textura `amb_window_street` (512×192) con la calle de noche, desenfocada por el vidrio:
  - cielo añil con el resplandor cálido de la ciudad;
  - la cuadra de enfrente, con alturas distintas, ventanas encendidas (cálidas, alguna azulada de tele, alguna con la cortina a medio correr);
  - persianas de local bajadas y un cartel verde cada tres edificios;
  - vereda, cordón, calle con línea amarilla y el charco de sodio del farol.
- **Una mitad por ventana:** cada una muestra su mitad (`Amb_Window_Night_L` y `_R`) y no se repiten. El vidrio sigue con brillo 0,95 y la emisión es tenue (0,55), para que se vea como algo que está afuera y no como una pantalla. `Amb_Window_Night` quedó sin uso y se borró.
- **Ayudante `Ss`:** es el `smoothstep` de los shaders. `Mathf.SmoothStep(a, b, t)` interpola entre a y b. Con él, la primera versión de la textura salió sin ventanas: las máscaras nunca llegaban a 1.
- **Captura:** `docs/capturas/sesion25/ventanas_calle.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Textura generada, ampliada | `b7883ec` | Revisada a ojo: orientación correcta (calle abajo, edificios arriba) |
| Vistas de las dos ventanas, el frente y la puerta desde adentro | `S25VA` (`b7883ec`) | Revisadas; antes y después con `S25FM` |
| EditMode | `b7883ec` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode: menú, interfaz, flujo, sesión 17, entrada real, guía, avisos, autopiloto en solitario y `RouteDressingTests` | `b7883ec` | PASS: 206/210, 0 fallas, 4 omitidas |
| Autopiloto de arrastre `-ueRepeat 13` | `S25VA` | PASS: 14/14 Success, 20,2 a 52,7 s, 0 excepciones |
| Recorrido de cámara de 16 vistas | `S25FM` (`main` con el farol) | 0 excepciones, revisado |

## Sesión 25 · farol de la vereda con forma de farol · rama `claude/s25-farol`

El farol de sodio de la vereda (`BarDressing.Street`), entre la puerta del bar y la camioneta, era un cilindro liso clavado en la vereda con un brazo de caja. Desde abajo, el difusor plano cortaba la carcasa y se veía una placa blanca con un hueco oscuro.

- **Columna:** dos tramos (14 y 10 cm), con collarín, base con tapa y zapata de hormigón, y tapa de registro.
- **Brazo:** sube y se curva hacia la calle en un cuarto de vuelta, en tramos con uniones redondeadas.
- **Luminaria:** carcasa ovalada con el difusor encendido asomando por debajo. La luz (`Street_Light`, sodio, 13, 12 m, 105°, con sombra) bajó con el difusor 20 cm más arriba que antes; el charco de luz casi no cambia.
- **Sin colisión, como antes.** Se probó una cápsula estática de 10 cm en la columna, que hoy se atraviesa. Con ella fallan las dos variantes de `StuckRecoveryTests.Bot_UncleInVanWithHeadOut_TucksHimIn_AndCloses`: el armado no logra que la cabeza asome (motivo `van.stuck`, cabeza en (−0,52; 0,45; −9,21)). Falló igual en dos tandas en `0b423f0`. Sin la cápsula pasa, y en `main` también. El farol está a 4,8 m de la camioneta y `ExtractionZone` no lo encuentra en su búsqueda de superposición. Lo que cambia es el orden de contactos de PhysX al sumar un cuerpo estático, y ese armado depende de una ventana de pocos centímetros. Un cambio visual no debe tocar la física, así que la cápsula se sacó (`48399a4`).
- **Captura:** `docs/capturas/sesion25/farol.jpg`.

Rendimiento de las fotos del tío y el perchero (PR #95 y #96), banco de vistas fijas `perf_bench.ps1 -Modes novsync`, 1920×1080, alta, dos pasadas:

| GPU | `S25BT` (antes) | `S25FV` (después) |
| --- | --- | --- |
| RTX 3070 Ti | 372,7 / 351,7 fps (CPU 1,44 / 1,43 ms; GPU 2,44 / 2,65 ms) | 357,7 / 344,4 fps (CPU 1,51 / 1,49 ms; GPU 2,56 / 2,69 ms) |
| Iris Xe (`-Device 1`) | 64,2 / 65,4 fps | 64,9 / 65,1 fps |

En la RTX cuesta unas décimas de milisegundo; en la Iris Xe no se nota.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Vistas del farol: entero, base y luminaria | `S25FL` (`0b423f0`) | Revisadas a ojo; la forma no cambia en `48399a4` |
| PlayMode con la cápsula: menú, interfaz, flujo, sesión 17, entrada real, guía, avisos, autopiloto en solitario, `RouteDressingTests` y `StuckRecoveryTests` | `0b423f0` | FAIL: 222/236, 3 fallas, 11 omitidas. Fallaron las dos de cabeza en la abertura y `SoloAttempt_Drag_Normal_Succeeds`; esta última pasó al repetir |
| `StuckRecoveryTests` + `SoloAttemptTests` | `bfcc349` (`main`) | PASS: 39/50, 0 fallas, 11 omitidas |
| `StuckRecoveryTests` + `SoloAttemptTests`, repetición con la cápsula | `0b423f0` | FAIL: 37/50, 2 fallas (cabeza en la abertura) |
| `StuckRecoveryTests` sin la cápsula | `0b423f0` con la cápsula desactivada | PASS: 19/26, 0 fallas, 7 omitidas |
| EditMode | `48399a4` | PASS: 109/110, 0 fallas, 1 omitida (la de siempre) |
| PlayMode, mismo grupo | `48399a4` | 224/236, 11 omitidas, 1 falla: `SoloAttemptTests.Bot_CartPlan_UncleAtTheDoor_StillUsesTheStrap(-1.2f)` en PhysicsLab, escena sin el farol. Ya estaba registrada como intermitente (sesión 24: 6/6 PASS sola). Las dos variantes de cabeza en la abertura dieron PASS |
| `SoloAttemptTests` repetida dos veces | `48399a4` | PASS: 20/24 y 20/24, 0 fallas, 4 omitidas; las 6 variantes de `StillUsesTheStrap` pasaron las dos veces |
| Autopiloto de arrastre `-ueRepeat 13` | `S25FM` (`48399a4`; `VERSION.txt` marca cambios sin commitear: solo este `PROGRESS.md`) | PASS: 14/14 Success, 19,3 a 43,3 s, 0 excepciones |
| Autopiloto de arrastre con la cápsula | `S25FL` (`0b423f0`) | 14/14 Success, 16,8 a 95,0 s, 0 excepciones; no reemplaza las pruebas de arriba |

## Sesión 25 · fotos del tío en la pared del fondo · rama `claude/s25-fotos-tio`

En el recorrido de cámara, la pared del fondo entre la rockola y la pilastra de la barra estaba lisa: unos 3 m de revoque bajo el reloj, a la vista desde casi todo el salón. Ahora tiene una pared de fotos que cuenta quién es el tío (`BarAmbience`, `Photo_Wall`):

- **Cinco cuadros:**
  - retrato de estudio de joven, con bigote de manubrio, en sepia;
  - el equipo del barrio con la copa, con la chapa «CAMPEONES 1984» y una lámpara de cuadro encima;
  - de pesca, con un pescado casi tan grande como él;
  - en el karaoke con el gorrito, foto con flash;
  - un recorte de diario.
- **Marcos:** de nogal, negro, roble y laca roja. Algunos llevan paspartú, y la copia va hundida bajo el canto. Dos cuadros están apenas torcidos.
- **Texturas:** se generan como el resto (`amb_photo_*`, de 192 a 320 px), con tono de copia vieja: sepia, color lavado, viñeta, grano y borde blanco.
- **Luz:** un foco cálido sin sombra (`Photo_Wash`) sobre el equipo. La lámpara de cuadro es de bronce oscuro con la boca encendida; la de bronce pulido se quemaba bajo el foco.
- **Detalle técnico:** la cara frontal del cubo primitivo (−z) muestra la textura girada media vuelta, así que la copia va girada 180°. Las primeras capturas salieron cabeza abajo.
- **Sin colisiones nuevas:** las piezas no llevan collider y no hay nada sobre el piso.
- **Captura:** `docs/capturas/sesion25/fotos_tio.jpg`.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| Vistas del muro, de cerca y desde el salón | `S25FV` (`7350891`) | Revisadas a ojo: fotos derechas, lámpara sin quemarse, la chapa se lee |
| EditMode / PlayMode (menú, interfaz, flujo, sesión 17, entrada real, guía, avisos, autopiloto en solitario, `RouteDressingTests`) | `7350891` | 109/110 (1 salteada, la de siempre) / 206/210 (4 salteadas), 0 fallas |
| Autopiloto de arrastre `-ueRepeat 13` (14 rondas) | `S25FV` | 14/14 Success (18,2 a 40,0 s), 0 excepciones |

## Sesión 25 · perchero con ropa de verdad, el estante y las botellas que no se veían, y el MSAA 4x que se perdía al regenerar · rama `claude/s25-perchero`

En el recorrido de cámara (`-ueCamTour` sobre `S25BT`), el perchero de la esquina de la entrada era lo más tosco del bar: dos óvalos como sacos, un cilindro como paraguas y patas de caja. Ahora (`BarAmbience`, generado como el resto del salón):

- **Ropa colgada:** `Garment()` arma una prenda con secciones de superelipse desde el cuello hacia abajo:
  - el cuello va hacia atrás, contra el gancho;
  - los hombros caen, porque cuelga sin percha;
  - tiene pliegues verticales que se abren hacia el ruedo, y el ruedo ondula con ellos;
  - opcionalmente, un pliegue en la abertura del frente.
- **Prendas:**
  - un sobretodo largo de tweed en espiga (textura `amb_tweed`), con cuello, mangas que nacen bajo el hombro y terminan en puño cerrado, botones y tapas de bolsillo;
  - un piloto verde encerado, más corto, con cinturón y hebilla;
  - una bufanda tejida a rayas (`amb_scarf`), doblada sobre el gancho del lado de la pared.
- **Perchero:** palo torneado con pomo, tres patas curvas y seis ganchos de bronce en J. El sombrero tiene cinta y está apenas ladeado. El paragüero es de loza, con un paraguas cerrado de mango curvo, y quedó entre los dos ruedos sin cruzarlos.
- **Colisión:** la caja estática se agrandó para incluir el paragüero (0,78 × 1,8 × 0,6 m). Está en la esquina, lejos de la puerta y de las rutas de arrastre.
- **MSAA:** `UrpSetup` ponía 2x, mientras el asset de URP tenía 4x puesto a mano desde `7d07479`. Regenerar la escena lo devolvía a 2x sin avisar. Ahora `UrpSetup` pone 4x, y regenerar ya no cambia el asset.
- **Estante alto y botellas de las mesas, que no se veían:** el recorrido mostró que los trofeos y las botellas viejas sobre la puerta de salida flotaban sin estante.
  - La causa: `RouteDressing.ApplyBar` oculta en ejecución lo que reemplaza el modelo de la barra de la sesión 21, y buscaba los nombres `Shelf`, `Bottle`, `Neck` y `BackBar_Panel` en todo el entorno. Así también ocultaba las dos tablas del estante alto y las cinco botellas de las mesas, de las que quedaban solo los picos sueltos.
  - El arreglo: esos nombres se buscan solo dentro de `Bar_Identity`, donde están la contrabarra vieja, sus estantes y sus botellas, que siguen ocultas. Suelta se busca solo la baranda (`Anchor_Rail`).
  - `RouteDressingTests` lo comprueba: las 7 piezas de la ambientación se ven y las de `Bar_Identity` quedan ocultas.
- **Capturas:**
  - `docs/capturas/sesion25/perchero.jpg`: el perchero antes y ahora en la misma vista del recorrido, y de cerca.
  - `docs/capturas/sesion25/estante_salida.jpg`: el estante sobre la salida antes y ahora, y una mesa con sus botellas.

| Verificación | Build / commit | Resultado |
| --- | --- | --- |
| EditMode | `b9bd8c2` | 109/110 (1 salteada, la de siempre), 0 fallas |
| PlayMode: menú, interfaz, flujo, sesión 17, entrada real, guía, avisos de ataque y autopiloto en solitario (3 escenas) | `b9bd8c2` | 205/209 (4 salteadas), 0 fallas |
| `RouteDressingTests` con el arreglo / con el filtro viejo | `b40c0ab` | PASS / FAIL («… debe verse») |
| Recorrido de cámara, 16 vistas, y vistas de detalle del perchero, el estante y las mesas | `S25PU` | Revisadas a ojo: sin cambios en el resto del bar, 0 excepciones |
| Autopiloto de arrastre `-ueRepeat 13` (14 rondas; la escena se regeneró) | `S25PU` | 14/14 Success (18,5 a 34,8 s), 0 excepciones |

## Sesión 25 · el primer arranque tarda más de 20 s sin ventana: es Windows Defender revisando cada DLL de Mono · rama `claude/s25-primer-arranque`

Solo documentación: el arreglo queda BLOCKED.

- **Síntoma:** la primera vez que se abre una build desde una carpeta nueva, durante 22 s no aparece ninguna ventana; después el juego abre normal. Del segundo arranque en adelante tarda 3,6 s. Un jugador vería que no pasa nada y volvería a hacer doble clic. Le pasaría en el primer arranque después de instalar o actualizar.
  - Explica las dos trabas raras de antes (`S25CE` y `S25AI`): también eran primeros arranques de builds nuevas.
- **Dónde se va el tiempo:** en el registro, «Loaded All Assemblies, in 20.381 seconds» en el primer arranque y 0,12 s en el segundo. Es la carga de las DLL de Mono.
- **Por qué:** el antivirus (Windows Defender, el único instalado) revisa cada archivo ejecutable la primera vez que se abre desde un lugar nuevo, y después lo recuerda. Pasa también fuera de OneDrive (OneDrive no está corriendo).
  - Leer todos los archivos antes de arrancar tardó 182 s, y después el arranque fue inmediato.
  - El costo es por DLL, no por byte (lectura por primera vez, copia recién hecha):

| Archivos | Cantidad | Tamaño | Tiempo |
| --- | --- | --- | --- |
| DLL administradas (Mono) | 171 | 35 MB | 25,8 s |
| Datos (`.assets`, `.resS`) | 2 | 44 MB | 0,0 s |
| DLL nativas | 5 | 49 MB | 0,7 s |

| Arranque de `S25BT` (cuatro copias nuevas, cada una dos veces) | Captura pedida a los 4 s, hecha a los |
| --- | --- |
| Primero de cada copia | 27,8 / 29,1 / 29,1 / 28,1 s |
| Segundo de cada copia | 7,6 / 7,6 / 7,7 / 7,6 s |

- **Arreglo, BLOCKED:** compilar la build de jugadores con IL2CPP. El código queda en una sola DLL nativa (`GameAssembly.dll`) y no se incluye la carpeta de Mono. Necesita las herramientas de C++ de Visual Studio, con la carga de trabajo «Desarrollo para el escritorio con C++». Instalarlas implica aceptar la licencia de Microsoft: lo decide Stefano. El módulo IL2CPP de Unity ya está instalado, y `BuildTools` acepta `-ueBackend IL2CPP`.
- **Alternativas descartadas por ahora:**
  - Recortar código con Mono (`managedStrippingLevel`): saca pocas DLL (los ~80 módulos de UnityEngine se recortan solo con IL2CPP) y arriesga romper lo que se usa por reflexión (NGO, Unity Services, Newtonsoft).
  - Firmar los binarios: requiere un certificado pago.
- **Para medirlo de nuevo:** copiar la build a una carpeta nueva y arrancarla con `-ueShotMenu`. La captura pedida a los 4 s sale a los ~28 s en el primer arranque y a los ~7,6 s en el segundo.

## Sesión 25 · el autopiloto de arrastre ya no se queda quieto en la camioneta ni en la puerta del bar · rama `claude/s25-bot-camioneta`

Son dos trabas del bot de pruebas, no del juego. El juego no cambia: solo `LabAutopilot`.

- **En la camioneta, buscando un hombro para acomodar al tío:**
  - Pasaba en `GuideLifecycleTests.WinningByDragging...` (1 de 4 corridas) y en `SoloAttemptTests_Articulated.SoloAttempt_Drag_Normal_Succeeds`: el tío adentro, el bot quieto sin agarrar hasta el final de la ronda.
  - La línea de diagnóstico nueva lo mostró: hombro a 1,05 m en el plano, justo donde deja de caminar, y 1,53 m en total; el alcance es 1,4 m. Alternaba entre caminar y frenar, y cada frame fuera de alcance reiniciaba la cuenta de «no alcanza». Tampoco se agachaba: lo decidía por la altura del punto respecto de la calle (menos de 0,7 m), y el piso de la camioneta está más alto.
  - Ahora la cuenta se reinicia solo si se acerca de verdad (0,1 m más que lo mejor hasta ahora): si en 2,5 s no se acerca ni agarra, lo descarta y rodea.
  - Se agacha según la altura respecto de sus pies; en la calle da lo mismo que antes.
  - Preventivo, sin caso observado: si dos puntos quedan casi iguales (los dos hombros), se queda con el que ya tenía (0,25 de margen), para que el elegido no cambie de un frame a otro.
- **En el umbral de la puerta del bar** (con la build de `main`, 12 de 13 rondas seguidas; la otra se perdió por tiempo):
  - El tío quedó enganchado en el umbral y el bot lo sostenía del tobillo y el cinturón a 1,9 m, esperando que el agarre lo trajera: más allá de 1,8 m no camina y deja que el resorte lo traiga.
  - No lo traía, y se quedó ahí hasta el final.
  - Ahora, si lo tiene estirado (a más de 1,6 m) y en 4 s no avanzó 0,3 m en el recorrido, lo suelta y lo toma de otro lado. Los puntos que tenía quedan descartados 6 s, así el tirón cambia de ángulo.
- **Diagnóstico:** la línea «QUIETO 15 s» ahora dice qué punto busca, a qué distancia (total y en el plano), si lo está acomodando y el motivo de la camioneta.

| Comprobación | Resultado |
| --- | --- |
| Pruebas con el bot: `StuckRecoveryTests` (bar y laboratorio), `GuideLifecycleTests`, `ReplayFeatureTests`, `SoloAttemptTests` (tres escenas), `Session17PlayTests` | PASS 49/49 (11 omitidas, las mismas de siempre); los nueve intentos solos ganan. En la primera corrida, con solo la regla del umbral, `SoloAttemptTests_Articulated` Drag/Normal se quedó quieto en la camioneta hasta el final: la línea nueva de diagnóstico mostró por qué, y eso llevó a los otros dos cambios |
| Resto del PlayMode estándar (`MenuNavigationTests`, `UiTests`, `GameFlowTests`, `RealInputTests`, `AttackSignalTests`) | PASS 178/178 |
| 13 rondas seguidas solo con el autopiloto de arrastre (`-ueRepeat 12 -ueRoundTime 150`), build de `main` (`S25CG`) | 12 ganadas y 1 perdida por tiempo (tío enganchado en el umbral del bar) |
| Lo mismo con `Builds/UncleExtraction_S25BT` (`a644331`) | 13 de 13 ganadas, de 19,8 a 87,4 s. La de 87,4 s tuvo el tío enganchado en el umbral: el bot lo soltó y lo volvió a tomar dos veces y ganó. No prueba que no vuelva a trabarse: son rondas con azar |
| Red, interfaz y rendimiento | NOT_RUN: solo cambia el bot de pruebas |

## Sesión 25 · errores de conexión: «no se pudo conectar» y «no se pudo abrir la sala» · rama `claude/s25-error-conexion`

- **Unirse por IP a una dirección donde no hay partida:**
  - Antes quedaba «Conectando...» un minuto (los 60 intentos de UTP, uno por segundo) y después decía «El anfitrión salió», con la pista de volver a empezar otra partida.
  - Ahora el invitado prueba 15 veces (en red local la conexión tarda milisegundos; por Relay, menos de un segundo).
  - Como nunca llegó a entrar, vuelve al menú con «NO SE PUDO CONECTAR» y qué revisar: la IP y el puerto del anfitrión, que tenga la sala abierta y que su firewall deje pasar el juego.
  - Por internet el mismo caso dice que la conexión tardó demasiado: no hay dirección que revisar.
  - El rechazo del anfitrión (sala llena, otra versión, ronda empezada) llega antes de entrar y se mantiene.
- **Abrir una sala en un puerto ocupado (otra partida abierta en la misma PC):**
  - Antes el anfitrión pasaba a jugar solo sin decirlo. «No se pudo iniciar Host» salía solo en el HUD de depuración, y sus amigos no podían entrar sin que supiera por qué.
  - Ahora vuelve al menú con «NO SE PUDO ABRIR LA SALA» y qué hacer: cerrar la otra partida o elegir otro puerto. Como ya hacían los fallos por internet.
- **Código:**
  - `NetSession.ConnectedOnce`: el anfitrión admitió al invitado en este intento.
  - `DisconnectKey(motivo, conectado, internet)`: conserva las claves del anfitrión; sin haber entrado, `error.connect_failed` en red local y `error.timeout` por internet.
  - `StartFailed` cubre los fallos de arranque en red local.
  - Textos nuevos `error.connect_failed(_detail)` y `error.host_port(_detail)`.
  - La auditoría de interfaz suma `menu_error_connect`, el error con el detalle más largo. En sus capturas, el detalle dejaba una palabra sola en una tercera línea («juego.» al 100 %, «through.» en 21:9 al 150 %); los dos textos se acortaron y entran en dos líneas.
- **Ojo para la próxima prueba en dos PC:** el invitado ahora se rinde a los 15 s. Si en una red real la conexión tarda más (Wi-Fi saturada, firewall que pregunta), subir `NetSession.ConnectAttempts`.

| Comprobación | Resultado |
| --- | --- |
| `AdmissionTests` (EditMode): sin haber entrado, `error.connect_failed` en red local y `error.timeout` por internet; los rechazos del anfitrión se conservan; las claves nuevas existen | PASS 9/9 |
| `UiTests.Joining_WhereNobodyAnswers_SaysItCouldNotConnect` (PlayMode, puerto sin nadie) | PASS: vuelve a los 15,5 s; dice «No se pudo conectar» mientras vuelve y en el menú, con el detalle |
| `UiTests.Hosting_OnAPortInUse_SaysSoInsteadOfPlayingSolo` (otro socket ocupa el puerto) | PASS: menú con «No se pudo abrir la sala» y modo individual. Las dos declaran exactamente los errores que registran UTP y NGO en ese caso |
| Las mismas con el comportamiento anterior | FAIL, como corresponde: «THE HOST LEFT»; no vuelve al menú; con los 60 intentos de UTP, a los 25 s sigue conectando |
| EditMode completo / PlayMode estándar + `RelayLateResponseTests` | PASS 109/110 (1 omitido que ya se omitía) / 92/92 |
| Build `Builds/UncleExtraction_S25CF` (`7364667`), un proceso: invitado a un puerto sin nadie; dos anfitriones en el mismo puerto (es_UY y en) | PASS: se rinde a los 16 s, «NO SE PUDO CONECTAR · Volviendo al menú...», menú con el detalle; el segundo anfitrión vuelve al menú con «NO SE PUDO ABRIR LA SALA». 0 excepciones. [Antes y ahora](docs/capturas/sesion25/error_conexion.jpg) |
| La build de `main` (`S25BB`) con el mismo invitado | «Conectando...» hasta los 60 s; después «EL ANFITRIÓN SALIÓ» y «La partida terminó» |
| Auditoría de interfaz: `S25CF` en es_UY; `S25CG` (`0ed7d8f`, texto en inglés acortado) en en | PASS 15/15 y 6/6, 0 problemas, con la captura nueva `menu_error_connect` |
| `net_smoke -Build UncleExtraction_S25CG`: `coop`, `hostleave`, `hostkill`, `latejoin`, `compat`, `clientdrop`, `party3`, `party4`, `guesttoggle`, `grace`, `cycle`, `repeat` | PASS 12/12. El invitado que estaba adentro sigue viendo `error.host_left`; el rechazado, `error.already_started` |
| LAN en dos PC e internet | NOT_RUN / BLOCKED: una sola PC; Relay sin proyecto de Unity Cloud |

## Sesión 25 · el aviso de que se desconectó un compañero se ve en el HUD · rama `claude/s25-aviso-grupo`

Sobre `main` `a0f1107` (PR #90 fusionada).

- **Antes:** cuando se desconecta un compañero, el anfitrión avisa a todos (`RoundDirector.Notice`): «Se desconectó un jugador: sus agarres se soltaron. +45 s de reloj ya; el tío se ajusta al grupo en 10 s.», y a los 10 s «El tío ahora resiste como contra N jugador(es).».
  - Ese aviso iba a la línea de estado de `NetSession`, que en partida solo muestra el HUD de depuración. En la build normal nadie se enteraba de que se había ido un compañero ni de los segundos que se sumaban al reloj.
  - De 4 a 3 jugadores, o en Relajado (sin reloj), el texto decía «+0 s de reloj ya». Y «jugador(es)».
- **Ahora:**
  - `GameHud` toma los avisos `round.*` de la línea de estado y los muestra 8 s en una caja con el ícono de desconexión del kit, arriba a la derecha, en espejo con la caja del objetivo. A la izquierda están el objetivo y la guía de primeros pasos; al centro, el reloj y el aviso de ataque.
  - Primero fue debajo del objetivo, donde el HUD detallado pone el aviso de ataque. La auditoría pasó, pero en su captura de 21:9 con texto al 150 % la esquina del aviso tapaba unos 25 px de la guía: la auditoría busca textos encimados, no cajas.
  - El ancho es el de la caja del objetivo, sin llegar al reloj en pantallas angostas con texto grande; el alto sigue al texto, a la letra entera.
  - El aviso de ataque tiene prioridad: mientras se ve, el del grupo espera y su tiempo no corre. El subtítulo, cuando sube para no tapar la cara del tío, queda debajo de los dos.
  - La línea de depuración del autopiloto, que va en esa esquina, baja mientras se ve el aviso.
  - Textos nuevos: `round.player_left_notime` (sin segundos de más) y `round.party_adjusted_one`; `round.party_adjusted` dice «jugadores».
  - La auditoría de interfaz suma la captura `hud_team_notice`.

| Comprobación | Resultado |
| --- | --- |
| `UiTests.Hud_TeamNotice_TellsThePlayerSomeoneLeft`: los 4 textos, HUD contextual y detallado, es_UY y en, texto al 100 % y al 150 % | PASS: entero, a la letra entera, sin ocupar el lugar del objetivo, la guía ni el reloj (aunque estén ocultos) ni tocar el subtítulo; un ataque lo tapa y su tiempo no corre (siguió 8,0 s después de un ataque de 1,3 s) |
| La misma sin tomar el aviso de la línea de estado | FAIL, como corresponde: «el aviso se ve en el HUD» |
| `UiTests.Hud_IconsStayClearOfTheirText` | PASS con 6 cajas con ícono (la nueva incluida) |
| EditMode completo | PASS 108/109 (1 omitido que ya se omitía) |
| PlayMode estándar + `AttackSignalTests` | PASS 183/183 con la posición final. En una corrida anterior, 181/183: el ícono nuevo sin contar (corregido) y el autopiloto trabado en la camioneta (ver candidatos); repetida dos veces, PASS |
| Auditoría de interfaz, build `Builds/UncleExtraction_S25AH` (`5a3c46a`) | PASS 15/15 en es_UY y 6/6 en en, 0 problemas, con la captura nueva `hud_team_notice` |
| Build final `Builds/UncleExtraction_S25AI` (`756dea8`), tres procesos: uno sale a los 14 s de ronda | PASS: el anfitrión y el invitado que se queda ven «...+20 s de reloj ya...» y, 10 s después, «El tío ahora resiste como contra 2 jugadores.». 0 excepciones. [Antes y ahora](docs/capturas/sesion25/aviso_grupo.jpg) |
| `net_smoke -Build UncleExtraction_S25AI`: `grace`, `graceend`, `party3`, `coop`, `clientdrop` | PASS 5/5; de 2 a 1 jugador sale `round.party_adjusted_one` |
| Bots y rendimiento | NOT_RUN: cambia el HUD, no la física ni la red |

## Sesión 25 · el invitado que pierde al anfitrión, o al que rechaza, ve por qué mientras vuelve al menú · rama `claude/s25-invitado-sale`

Sobre `main` `c372ec5` (PR #89 fusionada).

- **Antes:** al perder al anfitrión, el invitado vuelve al menú a los 2 s. Para entonces NGO ya sacó al jugador propio y la ronda dejó de informar el final, así que el parte desaparecía. Durante esos 2 s se veía la cámara general de la escena (la camioneta desde afuera), sin ningún texto, y después el menú.
- **Ahora:**
  - `NetSession.BeginReturnToMenu` marca la vuelta (`ReturningToMenu`). Es lo que hace el invitado al perder al anfitrión, y las pruebas lo pueden llamar sin dos procesos.
  - `GameFlowUI` muestra, en el mismo panel que «Conectando...» y sobre el velo, «EL ANFITRIÓN SALIÓ · Volviendo al menú...». El botón «VOLVER AL MENÚ» evita la espera.
  - Después, el menú abre su diálogo como antes.
  - Texto nuevo: `net.returning_menu` (en, es_UY).
- **El invitado rechazado** (la partida ya empezó, está llena, otra versión) vuelve al menú por el mismo camino. Las capturas con la build `S25IS` mostraron dos defectos del aviso nuevo, corregidos antes de fusionar:
  - Decía «EL ANFITRIÓN SALIÓ». Ahora `NetSession.ReturnReason` toma la clave de error vigente que `OnClientDisconnect` dejó en la línea de estado (o `error.host_left`), y el aviso dice el mismo motivo que muestra después el menú.
  - El botón decía «CANCELAR»: el rechazo llega con el panel de «Conectando...» abierto y solo se cambiaba el rótulo al abrir el panel. Ahora el aviso le pone al botón la clave `button.back_menu` mientras dura.
- **`net_smoke.ps1`:** `clientdrop` tenía la misma espera fija que `hostkill`: 16 s y una mirada a las muestras. Salió NOT_RUN con esta build porque la sacudida había soltado al invitado justo en la última muestra. Ahora espera hasta 40 s una muestra con agarres y corta al invitado en ese momento.

| Comprobación | Resultado |
| --- | --- |
| `UiTests.GuestLosingTheHost_SeesWhyWhileReturningToTheMenu` | PASS: con el parte en pantalla, el aviso lo reemplaza, dice el motivo y que vuelve, tiene el botón y el cursor libre; a los 2 s llega al menú con el diálogo |
| La misma sin mostrar el aviso | FAIL, como corresponde: «aviso de que vuelve al menu» |
| `UiTests.GuestTurnedAway_SeesTheHostsReasonWhileReturning`, con el panel de «Conectando...» abierto como en el caso real | PASS: «Esa partida ya empezó...», «VOLVER AL MENÚ», y el menú muestra el mismo motivo |
| La misma con el texto fijo / con el rótulo cambiado solo al abrir el panel | FAIL, como corresponde: «THE HOST LEFT» / «CANCEL» |
| EditMode completo | PASS 108/109 (1 omitido que ya se omitía) |
| PlayMode estándar | PASS 80/80 con las dos correcciones |
| Build `Builds/UncleExtraction_S25IS` (`842c1ab`): `net_smoke` amplio, 17 escenarios (`coop`, `repeat`, `lose`, `race`, `hostleave`, `clientdrop`, `loaddrop`, `closedrop`, `party3`, `party4`, `latejoin`, `guesttoggle`, `marks`, `grace`, `graceend`, `cycle`, `compat`) | PASS 17/17 |
| `clientdrop` | Con la espera fija: NOT_RUN (`agarraba=False`). Con la espera nueva: PASS 3/3, sin agarres huérfanos |
| Build final `Builds/UncleExtraction_S25BB` (`9f461c9`), dos procesos: el anfitrión cierra (ronda de 18 s) / el invitado entra con la ronda empezada | PASS: «EL ANFITRIÓN SALIÓ» / «Esa partida ya empezó...», los dos con «VOLVER AL MENÚ»; después, el menú con el mismo motivo. 0 excepciones. [Antes y ahora](docs/capturas/sesion25/invitado_vuelve_menu.jpg) |
| `net_smoke -Build UncleExtraction_S25BB`: `hostleave`, `hostkill`, `latejoin`, `compat`, `coop` | PASS 5/5 |
| Auditoría de interfaz, bots y rendimiento | NOT_RUN: el panel es el de «Conectando...», que ya cubre la auditoría, y solo aparece al perder al anfitrión o al ser rechazado |

## Sesión 25 · al cerrarse el anfitrión, el invitado ve «El anfitrión salió» y no el diagnóstico de NGO · rama `claude/s25-motivo-desconexion`

Sobre `main` `521ac57` (PR #88 fusionada).

- **Visto en:** una partida cooperativa en localhost con ronda corta (`-ueRoundTime 18`). El invitado se queda hasta que el anfitrión cierra.
- **Antes:** el invitado volvía al menú con una línea roja al pie, en inglés y técnica: «[Disconnect Event][Client-1][TransportClientId-4294967296][ClosedByRemote] Connection was closed by remote endpoint.». Si el anfitrión se cae de golpe, dice «...[ProtocolTimeout] Connection closed due to timed out.».
  - El invitado tomaba cualquier motivo de desconexión como una clave nuestra: las que manda el anfitrión al rechazar a alguien (`error.full`, `error.version`, `error.already_started`).
  - Cuando el anfitrión simplemente cierra, NGO llena ese motivo con su propio diagnóstico. El texto no empieza con `error.`, así que no abría el diálogo de error del menú y caía, tal cual, en la línea de estado.
- **Ahora:**
  - `NetSession.DisconnectKey` conserva las claves del anfitrión y convierte cualquier otro motivo en `error.host_left`. El menú abre su diálogo: «EL ANFITRIÓN SALIÓ · La partida terminó. Podés volver al menú y empezar otra.».
  - El diagnóstico de NGO queda en el registro, en su propia línea («[Net] motivo del transporte: ...»), que es lo que busca el escenario `hostleave`.
- **`net_smoke.ps1`:**
  - `-Build` elige la build, como en `ui_audit.ps1`. Antes probaba siempre la de referencia (0.17.0, `66b7e1c`), y el chequeo previo la rechazaba por vieja aunque se quisiera probar otra.
  - `hostkill` esperaba 18 s fijos y buscaba una muestra con agarres, pero el anfitrión informa agarres cada 5 s y se lo mataba antes de la tercera muestra. Cuando la sacudida soltaba al invitado justo en una muestra, el escenario quedaba NOT_RUN aunque agarrara antes y después: pasó cuatro veces seguidas con `S25MD` y una pasó con `S25AQ`, por el momento de la sacudida, no por el cambio.
  - Ahora espera hasta 40 s una muestra con agarres y mata al anfitrión en ese momento. La condición no se afloja: el invitado está agarrando de verdad al perder al anfitrión, cuando antes alcanzaba con haber agarrado en algún momento.

| Comprobación | Resultado |
| --- | --- |
| `AdmissionTests.DisconnectReason_FromTheTransport_BecomesHostLeft` y `DisconnectReason_FromTheHost_IsKept` | PASS. El texto exacto de NGO, vacío y nulo dan `error.host_left`; las tres claves del anfitrión se conservan |
| EditMode completo | PASS 108/109; 1 omitido que ya se omitía (`RelayProviderTests...WithoutLinkedProject...`, no aplica en esta configuración) |
| PlayMode estándar | PASS 78/78 |
| Build `Builds/UncleExtraction_S25MD` (`15932ef`), dos procesos con ronda de 18 s: el invitado vuelve al menú | PASS: diálogo «EL ANFITRIÓN SALIÓ». [Antes y ahora](docs/capturas/sesion25/motivo_desconexion.jpg) |
| `net_smoke -Build UncleExtraction_S25MD`: `hostleave` ×3, `hostkill` ×2 con la espera nueva, `latejoin` y `coop` | PASS los 7. `hostkill`: detecta en 10,0–10,1 s, vuelve al menú, 0 excepciones. `latejoin`: el invitado recibe `error.already_started` |
| `hostkill` con la espera vieja de 18 s | NOT_RUN 4/4 con `S25MD`, PASS 1/1 con `S25AQ`: dependía de si la sacudida caía en la muestra |
| Interfaz, bots y rendimiento | NOT_RUN: el diálogo ya existía y su prueba (`MenuNavigationTests`) pasa |

## Sesión 25 · el aviso de ataque sale solo a quien el ataque puede alcanzar · rama `claude/s25-aviso-quien`

Sobre `main` `7bddd3b` (PR #87 fusionada).

- **Visto en:** las mismas capturas cooperativas. El cliente estaba quieto, lejos del anfitrión que llevaba al tío, y le apareció «VA A SACUDIRSE · Hacete a un lado o soltalo».
- **Antes:** el aviso de ataque salía para todos los jugadores, estuvieran donde estuvieran. En el HUD contextual, además, mientras dura la preparación se esconden la retícula, el objetivo y la ayuda de interacción. Al que abría la camioneta o buscaba el vaso señuelo le pasaba en cada ataque dirigido a otro.
- **Ahora** (`GameHud.AttackReaches`), el aviso sale a quien:
  - agarra al tío;
  - en un golpe, está a menos del alcance del golpe más el radio de la cápsula (0,32 m) y un margen de 2 m, medio segundo caminando. Se mide en el piso desde la pelvis, como el impacto. Queda en 3,52 m para el manotazo, 3,67 m para el empujón y 3,77 m para la patada;
  - en la sacudida y en el forcejeo en el carrito, está a menos de 3,77 m, como en la patada. La sacudida solo golpea a quien lo agarra, pero quien está cerca puede agarrarlo en plena preparación.
- La decisión se toma una vez por preparación, así que el aviso no parpadea si alguien entra o sale del radio.
- En individual no cambia nada: el tío solo prepara un golpe con el jugador cerca o agarrándolo.
- Para comparar: `-ueOldAttackWarning` vuelve a avisar a todos.
- **Herramientas:**
  - La auditoría de interfaz pone al jugador a 2,8 m antes de forzar la patada que captura: dentro del margen y fuera del golpe (1,77 m), para que no lo tire antes de las capturas siguientes. Antes la forzaba desde el punto de aparición, a 5,5 m.
  - `-ueForceAttack` avisa en el HUD solo si el jugador está cerca: sumar `-ueFaceUncle`.
- **Descartado en el camino:** la primera versión avisaba la sacudida solo a quien lo agarraba. `AttackSignalTests.Attack_WindupAndStrike_AreReadable(Shake)` falló: espera el aviso con el jugador a 1,1 m sin agarrarlo. La prueba tenía razón, porque ese jugador está por agarrarlo. Se cambió la regla, no la prueba.

| Comprobación | Resultado |
| --- | --- |
| `UiTests.Hud_AttackWarning_OnlyForPlayersItCanReach` | PASS: patada a 4,5 m sin aviso y con la retícula; a 2,8 m con aviso, que sigue si se aleja a 6 m; sacudida a 4,5 m sin aviso, a 0,9 m con aviso |
| La misma con `-ueOldAttackWarning` | FAIL, como corresponde: a 4,5 m sale «KICK INCOMING» y se esconde la retícula |
| PlayMode: estándar y `AttackSignalTests` | PASS 180/180 |
| Build `Builds/UncleExtraction_S25AQ` (`6f60095`) contra `S25LD`, patada forzada con el jugador en su punto de aparición (a 5,7 m) | PASS: antes «VA A PATEAR» y sin objetivo; ahora sin aviso y con el objetivo. La patada no alcanza en ninguna de las dos. [Antes y ahora](docs/capturas/sesion25/aviso_ataque_alcance.jpg) |
| Auditoría de interfaz con `S25AQ`: es_UY (15 variantes) y en (`-Quick`, 6) | PASS 21/21. En la captura del aviso, el tío queda de frente, a 2,8 m |
| Dos procesos en localhost con `S25AQ` (anfitrión con autopiloto, cliente quieto) | PASS: éxito en 25,7 s, 0 excepciones. Tres sacudidas. En el cuadro de los 8 s el cliente ve el aviso; en el de los 6 s, el anfitrión y el tío le pasaban al lado. Los cuadros no se pueden atar a una preparación, así que la evidencia es la prueba |
| Bots, red y rendimiento | NOT_RUN: cambia solo qué muestra el HUD de cada jugador, con datos que ya se replicaban |

## Sesión 25 · el detalle del objetivo en dos líneas ya no se monta sobre el título · rama `claude/s25-objetivo-dos-lineas`

Sobre `main` `31d2f63` (PR #86 fusionada).

- **Visto en:** capturas de una partida cooperativa en localhost (anfitrión con autopiloto y un cliente que mira). Al final de la ronda, la caja del objetivo decía «El tío está adentro. Cerrá la camioneta desde afuera.».
- **Antes:** la caja del objetivo tenía alto fijo y el detalle se escribía desde el borde de abajo hacia arriba. Con dos líneas, la primera se montaba sobre el título «SACALO DEL BAR»: quedaba a 0,8 px.
  - Pasa con el texto de cierre en es_UY y con el desafío del karaoke en los dos idiomas. Con texto al 150 %, también con el de cierre en inglés.
- **Ahora:**
  - `GameHud.ShowObjectiveDetail` mide las líneas del detalle a la letra entera y agranda la caja hacia abajo lo que ocupan las de más. El aire con el título queda igual que con una línea: 21,6 px al 100 % y 39,1 px al 150 %.
  - En el HUD detallado, el aviso de ataque va debajo de la caja, así que baja con ella. En el contextual, el aviso va al centro y no cambia.
  - Con el detalle corto («Subilo a la camioneta.») la caja tiene el mismo tamaño que antes.
- **Prueba nueva:** `UiTests.Hud_ObjectiveDetail_OnTwoLines_StaysClearOfTheTitle`.
  - Recorre es_UY y en, con texto al 100 % y al 150 %, en el HUD detallado.
  - Muestra el texto de cierre, el del karaoke y el corto.
  - Mide las líneas que dibuja el generador de texto. Comprueba que el detalle tiene al menos 2 px de aire con el título, termina dentro de la caja y no se achica. También que el aviso de ataque queda al menos 8 px debajo de la caja.

| Comprobación | Resultado |
| --- | --- |
| `Hud_ObjectiveDetail_OnTwoLines_StaysClearOfTheTitle` | PASS en las 12 combinaciones: dos líneas con 21,6 px de aire (39,1 px al 150 %), caja de 117 px (178 px al 150 %), letra entera |
| La misma sin agrandar la caja | FAIL, como corresponde: «hud.goal_close» en es_UY se monta sobre el título (0,8 px) |
| PlayMode: estándar y `AttackSignalTests` | PASS 179/179 |
| Build `Builds/UncleExtraction_S25OB` (`d833ed9`), captura con `-ueChallenge Karaoke` contra `S25LD` | PASS. [Antes y ahora](docs/capturas/sesion25/objetivo_dos_lineas.jpg) |
| Auditoría de interfaz con `S25OB`: es_UY (15 variantes) y en (`-Quick`, 6) | PASS 21/21, 0 problemas. Revisadas a ojo las del aviso de ataque y del HUD detallado con texto grande |
| Dos procesos en localhost con `S25OB` (anfitrión con autopiloto, cliente que mira) | PASS: éxito en 29,3 s y 47,1 s, 0 excepciones en los dos. No coincidió ninguna captura con el texto de cierre, porque el final cambia de una partida a otra; ese texto lo cubre la prueba |
| Bots, red y rendimiento | NOT_RUN: cambia solo el tamaño de una caja del HUD |

## Sesión 25 · la luz de relleno del tío ya no quema los brazos propios ni sus piernas · rama `claude/s25-luz-brazos`

Sobre `main` `ceaee89` (PR #85 fusionada).

- **Antes:** `CharacterFill` pone una luz puntual a 1,1 m del pecho del tío hacia la cámara, 0,45 m más arriba, para que la cara se lea en la penumbra. Como la luz cae con el cuadrado de la distancia, lo que quedaba cerca salía blanco quemado en las capturas en movimiento:
  - con el jugador cerca o la mano estirada, la manga, el puño y el antebrazo propios (antebrazo en 255, 255, 249 al lado de dedos en 220, 201, 171);
  - arrastrado de los tobillos, con el tío en el piso y las piernas hacia la cámara, sus muslos y zapatos.
- **Probado y descartado:** girar la luz alrededor del tío o subirla para alejarla de los brazos. Se alejaba, pero la cara del tío quedaba más oscura vista desde la cámara: los brazos van justo entre la cámara y él.
- **Ahora:**
  - La luz alumbra solo al tío, con una capa de render propia: «Tio», bit 1. Se activaron las capas de render en el asset de URP. `CharacterFill` le suma esa capa cada 0,5 s a todo lo que cuelga de su cuerpo, porque las piezas de la cabeza y el gorro aparecen después. La capa de siempre queda, así que las demás luces lo tratan igual.
  - Como ya no alumbra nada más, la luz puede moverse. Si alguna parte del tío recibiría más luz que a 0,75 m con la intensidad de la escena, sube de a 15 cm, hasta 1,5 m, a 3 m/s y salteando lugares que tapa una pared. Su intensidad y alcance crecen con la distancia, así que el pecho recibe lo mismo. Lo que siga cerca (mientras sube, o con techo) se compensa atenuándola.
  - De pie, con la luz en su lugar, la cara queda a unos 0,8 m: no cambia nada.
  - Para comparar: `-ueOldFillLayers` vuelve a alumbrar todo y `-ueOldFillNear` deja la luz quieta.
- **Pruebas nuevas en `HandGripTests`:**
  - `FillLight_LightsTheUncle_ButNotTheOwnArms` agarra el cinturón, el antebrazo y el hombro. Renderiza la vista sin posprocesado tres veces: con la luz, sin ella y con los brazos de un magenta plano sin luz, que marca sus píxeles. Sacar los brazos no sirve para marcarlos, porque el sombreado de contacto del tío también cambia alrededor de la mano. En los brazos la luz no puede cambiar nada (media hasta 2/255); en la imagen tiene que sumar.
  - `FillLight_DoesNotBurnTheUncle_LyingWithLegsTowardTheCamera` mide con los vértices de todas las mallas del tío, gorro y pompón incluidos, no con los colliders que usa la luz. Lo más cercano no puede pasar del 130 % del tope de 0,75 m, y el pecho tiene que recibir al menos el 80 % de lo previsto.
  - La asamblea de pruebas ahora referencia URP, para apagar el posprocesado en esas tomas.

| Comprobación | Resultado |
| --- | --- |
| `FillLight_LightsTheUncle_ButNotTheOwnArms` | PASS: brazos 0,000 en los tres agarres; la imagen suma +0,053, +0,033 y +0,026 de media (hasta +0,51) |
| La misma con `-ueOldFillLayers` | FAIL, como corresponde: los brazos cambian +0,116 de media al agarrar el cinturón |
| `FillLight_DoesNotBurnTheUncle_LyingWithLegsTowardTheCamera` | PASS. De pie: no sube, el pompón a 0,74 m (1,03 del tope), pecho 1,00. En el piso: sube 0,60 m, el cuerpo a 1,02 m (0,89 del tope), pecho 1,00 |
| La misma con `-ueOldFillNear` | FAIL, como corresponde: en el piso, el cuerpo a 0,44 m (2,95 del tope) |
| PlayMode: estándar, `HandGripTests`, `Session20HeadTests`, `PhysicsLabPlayTests` y la luz detrás de las puertas cerradas de la camioneta | PASS 149/149 |
| Build `Builds/UncleExtraction_S25LD` (`25c816d`), ronda completa del autopiloto con capturas | PASS: éxito en 32,2 s, 0 excepciones. En el cuadro del tío en el piso, los píxeles quemados bajan de 10 814 a 2 564 (medias blancas). [Antes y ahora](docs/capturas/sesion25/luz_relleno.jpg) |
| Banco sin vsync, `S25AR` (sin capas de render) contra `S25LD`, dos vueltas | GPU automática, calidad alta: 404 / 385 → 369 / 352 fps, GPU 2,26 / 2,37 → 2,48 / 2,63 ms. Iris Xe, calidad baja (la de por defecto en integradas): 230 / 230 → 216 / 216 fps, GPU 3,63 → 3,91 ms (la segunda lectura de GPU de `S25LD` salió inválida). Iris Xe, calidad alta: 69–71 → 64–67 fps, GPU 13,4–13,7 → 14,2–14,8 ms, p95 16,7–17,4 → 18,4–19,4 ms |
| Auditoría de interfaz, bots y red | NOT_RUN: no cambia interfaz, física ni red |

- **Costo aceptado:** las capas de render suman unos 0,25–0,3 ms de GPU con la calidad por defecto de cada placa, porque cada píxel compara capas por cada luz. Quedan 216 fps en la Iris Xe en baja. En la Iris Xe en alta (no es la de por defecto), el p95 pasa de 60 Hz. Si hiciera falta recuperarlo, la alternativa es un segundo asset de URP sin capas para Baja, con la luz de relleno como antes.

## Sesión 25 · la línea del autopiloto ya no tapa el reloj · rama `claude/s25-autopiloto-reloj`

Sobre `main` `8cc4adb` (PR #84 fusionada).

- **Antes:** el panel de depuración escribía «AUTOPILOTO (modo): estado» centrado a 40 px del borde de arriba, justo encima del reloj de la ronda. En todas las capturas del autopiloto el reloj quedaba ilegible.
- **Ahora:** la línea va arriba a la derecha, debajo de la línea de rol del panel técnico, en una zona que el HUD del juego no usa.
- Solo afecta al panel de depuración. Quien juega no lo ve.

| Comprobación | Resultado |
| --- | --- |
| Compilación de Runtime y Editor | PASS |
| Build `Builds/UncleExtraction_S25AR` (`f52b90e`), ronda del autopiloto con captura a los 4 s | PASS: el reloj «0:04» se lee y la línea del autopiloto queda a la derecha. [Antes y ahora](docs/capturas/sesion25/autopiloto_reloj.jpg) |
| PlayMode, auditoría, bots, red y rendimiento | NOT_RUN: cambia solo la posición de una línea del panel de depuración |

## Sesión 25 · las pruebas que fuerzan el fin por tiempo esperan en dos tramos · rama `claude/s25-prueba-resultados`

Sobre `main` `6af7a6d` (PR #83 fusionada).

- **Antes:** `MenuNavigationTests.Gamepad_TogglesCaptureView_AndRestoresResultsFocus` falló una vez y pasó al repetirla.
  - La prueba adelanta el reloj de la ronda a 0,2 s del límite y esperaba el parte hasta 3 s.
  - En la corrida fallida la ronda sí terminó (el log tiene «[Round] TIMEOUT» y el parte), pero el parte todavía no estaba en pantalla cuando se agotó la espera. La prueba entera duró 3,16 s.
- **Ahora:** las dos pruebas que hacen esto usan `TimeOutAndWaitForResults`.
  - Espera hasta 5 s que la ronda termine por tiempo y después hasta 3 s que aparezca el parte, que normalmente sale 0,4 s más tarde.
  - Cada tramo tiene su mensaje de falla y anota los dos tiempos.
  - Lo que comprueban las pruebas (la vista para captura y el foco) no cambia.
- **Causa:** no se reprodujo. En las corridas normales la ronda termina a 0,26–0,64 s y el parte sale 0,40 s después. Se descartó que la prueba tomara un `GameFlowUI` de otra escena: hay uno solo, en la escena del juego. Si vuelve a fallar, el mensaje dice en qué tramo y el log trae los tiempos.

| Comprobación | Resultado |
| --- | --- |
| `MenuNavigationTests`, dos corridas seguidas | PASS 10/10 y 10/10. Fin por tiempo a 0,64 y 0,27 s, y a 0,63 y 0,26 s; el parte, 0,40 s después en todos los casos |
| Resto de PlayMode, auditoría, bots, red y rendimiento | NOT_RUN: el cambio es solo de la espera dentro de dos pruebas |

## Sesión 25 · placa oscura detrás de la marca cooperativa y de los nombres · rama `claude/s25-placa-marca`

Sobre `main` `bb68d5c` (PR #82 fusionada).

- **Antes:** la marca cooperativa («Jugador 1: TÍO 6 m») y los nombres de los compañeros eran texto de color con un contorno fino, sin fondo. Sobre el neón ámbar de la barra («CERVEZA HELADA») y los estantes iluminados, el texto ámbar de la marca se perdía ([antes y ahora](docs/capturas/sesion25/placa_marca.jpg)).
- **Ahora:**
  - Cada rótulo lleva detrás una placa oscura translúcida (`CoopMarkers.PlateColor`, alfa 0,68) con el sprite redondeado del riel.
  - La placa toma el ancho del texto cada vez que el texto cambia; la distancia lo cambia a cada metro.
- **Prueba:** `RealInputTests.Mark_MiddleClickOnUncle_ShowsOneMarkerThatExpires` ahora también exige que la placa exista, se dibuje detrás del texto, sea oscura y cubra el ancho del texto.
  - Con los marcadores anteriores falla: «la marca lleva una placa detras del texto. Expected: not null».
  - Los nombres de los compañeros llevan la misma placa, pero no tienen prueba: aparecen solo con un segundo jugador.
- **Rama:** se abrió como `claude/s25-vidrio-camioneta`, para revisar las ventanas de la camioneta. Ese candidato se descartó antes de cambiar nada: ya hay sondas de reflexión en la calle, y un vidrio oscuro de noche no es un defecto. La rama se renombró antes de la PR.

| Comprobación | Resultado |
| --- | --- |
| PlayMode conjunto habitual | PASS 76/76 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25PM`, commit `af9f565`) | PASS 15/15, 0 problemas. Revisado a ojo en la marca al 100 y al 150 %: el rótulo se lee sobre el neón y los estantes |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas |
| Nombres de compañeros con placa en una partida de dos | NOT_RUN: necesita dos procesos; el código es el mismo que el de la marca |
| Bots, red y rendimiento | NOT_RUN: el cambio es un fondo de los rótulos en pantalla |

## Sesión 25 · la mano que agarra el cinturón se apoya en la camisa · rama `claude/s25-mano-cinturon`

Sobre `main` `adc73e7` (PR #81 fusionada).

- **Antes:** el punto del cinturón no queda dentro de ningún collider del tío, porque su malla visible es más ancha que los colliders. `GripSurface` (PR #77) solo saca la mano de los colliders, así que la mano que agarraba el cinturón quedaba hundida en la panza, tapada por la camisa ([antes y ahora](docs/capturas/sesion25/mano_cinturon.jpg)). El cinturón es el agarre principal del tío y esto se ve todo el tiempo.
- **Ahora:**
  - Si el punto agarrado no está dentro de ningún collider, la mano busca una sola vez por agarre la primera superficie visible del dueño del punto en la línea hombro → punto (`PlayerHands.VisibleSurface`).
    - Solo mide renderers cuya caja contiene el punto.
    - En un cuerpo con piel, mide la malla horneada en ese momento.
  - Ese parche se guarda como plano en el espacio del punto, para que acompañe al tío. En cada cuadro la mano se apoya en él, a una palma de distancia, igual que con los colliders.
  - La malla del tío S21 se importa legible (`Kit3DImporter` y el `.meta`); sin eso, en la build no hay vértices que medir. Son 14 248 vértices y se miden una vez por agarre, no por cuadro.
  - Es solo presentación: el agarre, el alcance y la física siguen en el punto del anfitrión.
- **Prueba nueva:** `HandGripTests.GrabbingTheBelt_RestsTheHandOnTheShirt_NotInsideTheBelly`.
  - Es una comprobación independiente: un collider temporal con la misma malla horneada. El rayo de la mano al cinturón tiene que cruzar la camisa a menos de 12 cm.
  - Ahora la cruza a 0,032 m.
  - Con las manos anteriores falla: el rayo no la cruza, porque la mano estaba adentro, a 0,013 m del punto.

| Comprobación | Resultado |
| --- | --- |
| PlayMode conjunto habitual, `HandGripTests` y `PhysicsLabPlayTests` | PASS 143/143 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Recorrido de agarres (`-ueGrabTour`) en `UncleExtraction_S25MC` (commit `dc3ae81`) contra el de la PR #78 | 8/8 Ok, 0 excepciones, 0 avisos de malla no legible. Por imagen: cinturón 18,8 % de píxeles cambiados, hombro 12,8 %, antebrazo y tobillo cerca de 4 % (el vaivén del tío entre corridas, misma pose a ojo); carrito, manija, silla y vaso 0 %. A ojo: la mano del cinturón se ve delante de la panza, con los dedos enganchados hacia abajo; la del hombro, entera sobre la camisa |
| Auditoría de interfaz, bots, red y rendimiento | NOT_RUN: el cambio es la posición de la mano visible y una medición por agarre. Rendimiento sin medir aparte; la medición recorre los triángulos de la malla una vez por agarre |

## Sesión 25 · en la sala, el modo y las filas de jugadores no se parten con texto grande · rama `claude/s25-sala-textos`

Sobre `main` `33334b8` (PR #80 fusionada).

- **Antes:** con el texto al 150 %, en la sala ([antes y ahora](docs/capturas/sesion25/sala_textos.jpg)):
  - la línea del modo («Modo: Alcohol / Fiestero · Se resiste a irse. Coordínense para sacarlo.») se partía en cualquier palabra, y la segunda línea («sacarlo.») quedaba sobre el borde de la lista de jugadores;
  - la fila de cada jugador («Jugador 1 (VOS) — Anfitrión») se partía y dejaba «Anfitrión» suelto, con el estado en una tercera línea.
- **Primer intento, descartado antes de la PR:** se achicaban el modo y la lista hasta que entraran. Pasaba la auditoría (15/15 y 6/6), pero en las capturas en español al 150 % quedaban casi del tamaño normal, y el texto grande dejaba de servir.
- **Ahora:**
  - Con texto grande el panel también se ensancha (100 unidades más al 150 %), y todo lo extra va a la lista de jugadores.
  - Cada jugador ocupa dos líneas: el nombre y «(VOS)», y debajo el rol y el estado. La letra de la lista baja solo si una fila no entra, con el ayudante nuevo `Ui.FitLinesSize`.
  - El modo va en una línea si entra achicándose como mucho un 15 % (`LobbyView.MinShare`). Si no, va en dos líneas con sentido, primero la variante y después la consigna, en un lugar reservado que termina antes de la lista.
  - Al 100 % no se achica nada; solo cambia el orden de la fila, que ahora es igual en todos los tamaños.
- **Prueba nueva:** `UiTests.Lobby_ModeLineAndCrewRows_DoNotWrap`, en es_UY y en, al 100 y al 150 %.
  - El modo solo se corta entre variante y consigna, y termina antes de la lista.
  - La lista tiene exactamente dos líneas por jugador.
  - Ninguno de los dos se achica más del 15 %, y la lista no se achica al 100 %.
  - Con la sala anterior falla: «es_UY 1,5: «Modo: …» en una linea. Expected: 1 But was: 2».
- **Método:** la comprobación rápida de compilación (`cc.sh` de la sesión) se leía con `tail -2`, que oculta los errores de Runtime porque salen antes de las dos líneas «listo». Un nombre repetido lo frenó Unity al correr la prueba. Ahora se filtra con `grep -E "error|listo"`.

| Comprobación | Resultado |
| --- | --- |
| PlayMode conjunto habitual | PASS 76/76 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25SM`, commit `445fd8a`) | PASS 15/15, 0 problemas. Revisado a ojo en la sala al 100, 125 y 150 %, en 16:9, 4:3 y 21:9 y con código de sala. El modo queda en una línea, algo más chico; la lista conserva el tamaño grande |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas |
| Bots, red y rendimiento | NOT_RUN: el cambio es la disposición de textos de la sala |

## Sesión 25 · el aviso de ataque con margen parejo arriba y abajo · rama `claude/s25-tarjeta-ataque`

Sobre `main` `99857d8` (PR #79 fusionada).

- **Antes:** en el aviso de ataque, la línea de abajo («[prepara una patada]») quedaba a 8 unidades del borde inferior y el título a 14 del superior. Con texto grande, la línea casi tocaba el borde ([antes y ahora](docs/capturas/sesion25/tarjeta_ataque.jpg)).
- **Ahora:**
  - Los dos márgenes son `GameHud.AttackPad` = 14.
  - La tarjeta crece 6 unidades y sus tres franjas conservan su alto.
  - El alto de la tarjeta se calcula en un solo lugar, `GameHud.AttackH`. Estaba repetido en la construcción y en el cálculo de dónde termina la tarjeta.
- **Prueba nueva:** `UiTests.Hud_AttackCard_HasEvenPaddingTopAndBottom`, al 100 y al 150 %.
  - Los márgenes de arriba y abajo deben ser iguales.
  - Cada franja debe seguir entrando entera.
  - Con la tarjeta anterior falla: «1: margen de arriba 14 y de abajo 8».

| Comprobación | Resultado |
| --- | --- |
| PlayMode conjunto habitual y `AttackSignalTests` | PASS 177/177 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25TA`, commit `be1dbbc`) | PASS 15/15, 0 problemas. Revisado a ojo al 100 y al 150 %, en 16:9 y 4:3: la línea de abajo queda con el mismo aire que el título |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas |
| Bots, red y rendimiento | NOT_RUN: el cambio es el alto y los márgenes de una tarjeta del HUD |

## Sesión 25 · la herradura canosa del tío tiene mechones · rama `claude/s25-pelo-tio`

Sobre `main` `7b2711f` (PR #78 fusionada).

- **Antes:** la herradura de pelo canoso alrededor de la pelada era lisa, de un gris parejo y con el borde de abajo recto. Vista desde atrás, en la barra, se leía como una venda alrededor de la cabeza ([antes y ahora](docs/capturas/sesion25/pelo_tio.jpg)).
- **Ahora:**
  - La malla de la capa tiene coordenadas: de oreja a oreja por la nuca, y de la raíz a la punta.
  - Material propio, `Uncle_GreyStrands`, con una textura de mechones generada en el juego:
    - franjas de 2 a 4 píxeles de distinto brillo;
    - raíz más oscura contra la nuca;
    - puntas que se cortan a distintas alturas.

    El gris de base sube un 10 % para que el tono general no cambie. El nombre evita el prefijo `Uncle_Hair`, porque `Mat()` y `UncleFace` buscan por prefijo.
  - El borde de abajo cae en puntas irregulares sobre la nuca, sin puntas en las sienes. La capa pasa de 36 a 72 columnas para que las puntas no se pierdan entre muestras.
  - Las patillas y los mechones sueltos siguen con el gris liso.
  - Es solo presentación: no agrega colliders, cuerpos ni puntos de agarre.
- **Prueba nueva:** `Session20HeadTests.HairShell_HasStrands_AndARaggedLowerEdge`.
  - La capa tiene textura y coordenadas, y las patillas siguen lisas.
  - El borde de abajo sobre la nuca tiene al menos 3 mínimos locales; tiene 3 en 35 puntos.
  - Con la cabeza anterior falla: «la capa de pelo tiene mechones. Expected: not null».
- **Visto a ojo:** de cerca, la diferencia grande la hacen los mechones. Las puntas del borde se notan poco desde el ángulo de la vista fija.

| Comprobación | Resultado |
| --- | --- |
| PlayMode conjunto habitual y `Session20HeadTests` | PASS 77/77 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Recorrido de cámara (`-ueCamTour`) en `UncleExtraction_S25VD` (antes) y `UncleExtraction_S25PE` (ahora, commit `b4d2f7a`) | 20 vistas, 0 excepciones. Revisado a ojo en «tío» y en el fondo del menú: la herradura se ve peinada, sin parecer una venda; de frente no cambia |
| Auditoría de interfaz, bots, red y rendimiento | NOT_RUN: el cambio es un material y una malla de la cabeza, creados una vez al armarla |

## Sesión 25 · el vaso señuelo se endereza mientras se lo lleva · rama `claude/s25-vaso-derecho`

Sobre `main` `d19e38d` (PR #77 fusionada).

- **Antes:** el agarre es un resorte en el centro del vaso, sin par de giro, así que el vaso se llevaba con la orientación que tenía. Si se había caído, quedaba a lo largo del brazo, con la mano entrando por el fondo ([antes y ahora](docs/capturas/sesion25/vaso_derecho.jpg)).
- **Ahora:** mientras alguien lo sostiene, un par suave lo endereza, como se lleva un vaso.
  - Aceleración angular 60 · seno de la inclinación, con amortiguación 10; no depende de la masa ni de la forma.
  - Solo en el anfitrión: los invitados reciben la rotación por `NetworkTransform`.
  - Al soltarlo sigue la física normal. No cambian las fuerzas de agarre, el alcance ni las reglas del señuelo.
  - Apoyado en la mesa, la mesa no lo deja girar; se endereza al levantarlo.
- **Prueba nueva:** `HandGripTests.HeldGlass_StandsUpright`. Un vaso acostado, agarrado y levantado debe quedar a menos de 15° de la vertical, y llega a 0°. Sin el par se queda en 90°.

| Comprobación | Resultado |
| --- | --- |
| PlayMode conjunto habitual, `HandGripTests` y `PhysicsLabPlayTests` (incluye `Decoy_ReleasesAnchor_DistractsAndHasCooldown`) | PASS 140/140 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Recorrido de agarres en `UncleExtraction_S25MS` (antes) y `UncleExtraction_S25VD` (ahora, commit `c1bfc05`) | 8/8 `Ok`, 0 excepciones. Revisado a ojo: el vaso se ve de pie, con la espuma arriba, y la mano lo toma por el costado |
| Red en dos procesos y bots | NOT_RUN: el par se aplica en el anfitrión sobre un objeto que ya sincroniza su rotación, y los escenarios de red no usan el vaso |

## Sesión 25 · la mano visible se apoya en la superficie de lo que agarra · rama `claude/s25-manos-superficie`

Sobre `main` `7d52ba7` (PR #76 fusionada).

- **Antes:** el punto de agarre de la silla, del vaso señuelo y de los brazos y piernas del tío está dentro de su collider, y la mano visible quedaba adentro. La silla la tapaba entera, los dedos salían por el otro lado del vaso y en el antebrazo solo se veía el puño ([antes y ahora](docs/capturas/sesion25/manos_superficie.jpg)).
- **Ahora:**
  - Si el punto queda dentro de un collider de al menos 7 cm de espesor, la mano se apoya en la superficie de ese collider del lado del hombro: sigue el rayo hombro → punto, corrida hacia atrás lo que mide la palma hasta los dedos (4 cm).
  - Los colliders más finos quedan como estaban, y la mano rodea el asa o toma la manija:
    - el asa del carrito (5 cm);
    - la hoja de la puerta (6 cm), que contiene el punto de la manija en el medio. La primera versión usaba todos los colliders del objeto y dejaba la mano de la manija detrás del canto de la puerta; las capturas lo mostraron.
  - Es solo presentación: el agarre, el alcance y la física siguen en el punto del anfitrión.
- **Sigue pendiente, el vaso:** el agarre es un resorte en el punto, sin par de giro, así que el vaso conserva su orientación. En el recorrido se agarra caído, a lo largo del brazo, y la mano se apoya en su fondo con los dedos adentro. Que el vaso se enderece mientras se lo lleva es un cambio de física del anfitrión y va aparte.
- **Prueba nueva:** `HandGripTests.Grabbing_RestsTheHandOnTheSurface_NotInsideTheObject`.
  - En la silla, el vaso y el antebrazo, la mano debe quedar afuera del collider que contiene el punto y a menos de 15 cm de su superficie. Quedó a 5, 21 y 16 mm.
  - En la manija debe seguir en el punto.
  - Con la colocación anterior falla: «chair: la mano visible no queda dentro de Chair_Light. Expected > 0,001, but was 0».

| Comprobación | Resultado |
| --- | --- |
| PlayMode `MenuNavigationTests`, `UiTests`, `GameFlowTests`, `Session17PlayTests`, `RealInputTests`, `GuideLifecycleTests`, `HandGripTests` | PASS 78/78 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Recorrido de agarres (`-ueGrabTour`) en `UncleExtraction_S25E` (antes, `main` con el HUD) y `UncleExtraction_S25MS` (ahora, commit `d307793`) | 8/8 puntos `Ok` en ambas, 0 excepciones. Revisado a ojo: la mano se ve en la silla, el antebrazo y el tobillo; la manija y el asa quedan como estaban. Dos corridas de la build anterior dieron capturas idénticas, así que las diferencias son del cambio |
| Auditoría de interfaz, bots, red y rendimiento | NOT_RUN: el cambio es la posición de la mano visible |

Nota: la carpeta `Builds/UncleExtraction_S25G`, citada en la sección de gráficos de esta sesión, se sobrescribió con builds de prueba de esta rama. Sus resultados quedan como registro, pero esa build ya no es la que se midió.

## Sesión 25 · HUD: el rótulo de energía y su ayuda con un solo tamaño · rama `claude/s25-energia-hud`

Sobre `main` `9ddbaa7` (PR #75 fusionada).

- **Antes:** en la caja de energía del HUD detallado, «ENERGÍA» iba en una columna fija de unas 100 unidades y el ajuste automático lo dejaba en su mínimo. La ayuda de al lado («Agarrá primero») crecía con el texto, y al 150 % salía la mitad más grande que su rótulo ([antes y ahora](docs/capturas/sesion25/energia_hud.jpg)).
- **Ahora:**
  - El rótulo mide lo que ocupa y la ayuda toma el resto.
  - Los dos comparten el tamaño más grande con el que entran el rótulo y la ayuda más larga que puede aparecer: agarrá primero, la tecla de esfuerzo, poca energía y sin energía. Así el rótulo no cambia de tamaño al agarrar o al cansarse.
  - La caja no se ensancha: en 4:3 con texto grande chocaría con las cajas de las manos.
  - El ajuste se recalcula si cambia el texto o la escala del lienzo, porque la letra se mide en píxeles redondeados.
  - Al 100 % no cambia nada.
- **`Ui`:** `SetSize` pasa a público, y `WidthAt` mide un texto cualquiera con la letra de un `Text` a un tamaño dado.
- **Prueba nueva:** `UiTests.Hud_EnergyLabelAndHint_ShareOneSize`, en el HUD detallado, en es_UY y en, al 100 y al 150 %, en unidades del lienzo. El rótulo y la ayuda deben:
  - ocupar una línea cada uno;
  - compartir un tamaño;
  - crecer con el texto, sin achicarse al 100 %;
  - no pisarse y quedar dentro de la caja.

  Con el diseño anterior falla: «es_UY 1,5: ENERGÍA=20, Agarrá primero=29: un solo tamaño».

| Comprobación | Resultado |
| --- | --- |
| PlayMode `MenuNavigationTests`, `UiTests`, `GameFlowTests`, `Session17PlayTests`, `RealInputTests`, `GuideLifecycleTests` | PASS 74/74 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25E`, commit `3157bac`) | PASS 15/15, 0 problemas. Revisado a ojo: al 150 %, en 16:9 y 4:3, rótulo y ayuda del mismo tamaño; al 100 % no cambia |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas; en 21:9 al 150 %, «ENERGY» y «Grip first» del mismo tamaño |
| EditMode, bots, red y rendimiento | NOT_RUN: el cambio es la disposición de dos textos del HUD |

## Sesión 25 · menú: la columna de botones crece con el texto · rama `claude/s25-columna-menu`

Sobre `main` `a104f3e` (PR #73 fusionada).

- **Antes:** la página del menú crece con el tamaño de texto (`Ui.K(620)`), pero sus botones, notas y campos medían 560 fijos. Al 150 % ([antes y ahora](docs/capturas/sesion25/columna_menu.jpg)):
  - «CREAR PARTIDA EN LA RED LOCAL» se partía en dos líneas chicas.
  - «CREAR SALA POR INTERNET» e «INGRESAR CÓDIGO DE SALA» salían más chicos que «UNIRSE CON CÓDIGO».
- **Ahora:**
  - La columna mide `FrontendMenu.ColumnWidth` = `Ui.K(560)`, y los campos escalan su rótulo y su caja. Al 100 % no cambia nada.
  - El botón del laboratorio articulado (solo editor, build de desarrollo o `-ueDebug`) dice en español «LAB: TÍO ARTICULADO (PRUEBA)», como en inglés. Con «LABORATORIO: …» se partía en dos líneas incluso al 100 %.
- **Prueba nueva:** `MenuNavigationTests.MenuColumns_ReadOnOneLine_AtOneSize`, en las páginas Principal, Solo, Amigos y Red local, en es_UY y en, al 100 y al 150 %, en unidades del lienzo. Exige que cada botón de la columna ocupe una línea y que la página tenga un solo tamaño.
  - Con el ancho fijo y el rótulo largo, falla ya al 100 % en el botón del laboratorio.
  - Con el ancho fijo y el rótulo corto, falla al 150 %: «es_UY 1,5 Solo: LAB: TÍO ARTICULADO (PRUEBA) en una linea. Expected 1, but was 2».

| Comprobación | Resultado |
| --- | --- |
| PlayMode `MenuNavigationTests`, `UiTests`, `GameFlowTests`, `Session17PlayTests`, `RealInputTests`, `GuideLifecycleTests` | PASS 73/73 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25M`, commit `16317b4`) | PASS 15/15, 0 problemas; revisado a ojo en 4:3 y 21:9 al 150 %: «CREAR PARTIDA EN LA RED LOCAL» en una línea y Amigos con un solo tamaño; al 100 % no cambia |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas |
| EditMode, bots, red y rendimiento | NOT_RUN: el cambio es el ancho de la columna del menú y un rótulo de desarrollo |

Visto de paso: en el menú principal en 4:3 al 150 %, «SALIR» aparece resaltado porque el cursor de la auditoría quedó encima. Mirado de cerca, no es un defecto: el foco de teclado («JUGAR SOLO») lleva el anillo ámbar grueso además del resaltado, y el paso del mouse solo el borde fino del botón.

## Sesión 25 · Opciones: la lista de teclas con un solo tamaño · rama `claude/s25-opciones-teclas`

Sobre `main` `2d98116` (PR #72 fusionada).

- **Antes:** cada fila de la lista de teclas ponía `fontSize = FontHud + 1` (21), pero con el ajuste automático Unity usa el máximo del botón. Las filas salían a 27, o a 40 con texto al 150 %. Al 150 % el ajuste achicaba solo las largas («Agarrar izquierda: [Clic izq.]», «Agarrar derecha: [Clic der.]»), y la lista quedaba con letra de varios tamaños ([antes y ahora](docs/capturas/sesion25/opciones_teclas.jpg)).
- **Ahora:**
  - **En `Ui`:**
    - `FitOneLineSize` mide el tamaño más grande, sin bajar de 2/3, con el que un texto entra en una línea.
    - `OneLine` lo usa.
    - `SameSize` da a un grupo el tamaño del rótulo más largo que todavía entra.
  - **En `OptionsView`:** aplica `SameSize` a la lista desde el tamaño de botón (`K(FontButton)`: 27, o 40 al 150 %) cuando cambian sus textos (idioma, reasignación o restablecer).
  - La primera versión (`1170976`, build `UncleExtraction_S25O`) partía de `K(FontHud + 1)` (21), como pedía el código viejo. Pasó la prueba y la auditoría, pero en las capturas, al 100 %, la lista quedaba chica al lado de la columna izquierda, y en inglés a 720p costaba leerla. Con el tamaño de botón, al 100 % se ve como antes; al 150 % toda la lista toma el tamaño de la fila más larga que entra.
- **Prueba nueva:** `MenuNavigationTests.Options_KeyList_SharesOneTextSize`, en es_UY y en, al 100 y al 150 %, en unidades del lienzo. Exige:
  - Una fila por acción, cada una en una línea.
  - Un solo tamaño, entre 2/3 y el tamaño de botón.
  - Con la lista anterior falla: «es_UY 1,5: ... Avanzar=36, Agarrar izquierda: [Clic izq.]=28».

| Comprobación | Resultado |
| --- | --- |
| Prueba nueva con la lista anterior (restituida un momento, sin commitear) | FAIL como se esperaba: «es_UY 1,5: un solo tamaño en la lista (... Avanzar=36, Agarrar izquierda: [Clic izq.]=28, Agarrar derecha: [Clic der.]=29 ...)» |
| PlayMode `MenuNavigationTests`, `UiTests`, `GameFlowTests`, `Session17PlayTests`, `RealInputTests`, `GuideLifecycleTests` | PASS 72/72, con la base de 21 y con la de botón |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría con base 21 (build `UncleExtraction_S25O`, commit `1170976`) | PASS 15/15 y 6/6, pero a ojo la lista quedaba chica al 100 %: descartada |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25O2`, commit `b4b1a71`) | PASS 15/15, 0 problemas; al 100 % igual que antes, al 150 % un solo tamaño |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas |
| EditMode, bots, red y rendimiento | NOT_RUN: el cambio es el tamaño de letra de una lista del menú |

## Sesión 25 · pausa y parte: botones que crecen con el texto · rama `claude/s25-botones-pausa`

Sobre `main` `0b7ed60` (PR #71 fusionada).

- **Antes:** los paneles de pausa y del parte crecen con el tamaño de texto (`Ui.K(700)`, `Ui.K(900)`), pero sus botones medían 520 fijos. Al 150 %, el ajuste automático achicaba solo los rótulos largos, y la columna de la pausa quedaba con letra de tres tamaños: «CONTINUAR» y «OPCIONES» a 40, «REPETIR CONFIGURACIÓN» a 33 y «REPETIR PRIMEROS PASOS» a 32 ([antes y ahora](docs/capturas/sesion25/botones_pausa.jpg)).
- **Ahora:** los botones miden `Ui.K(520)`, así que crecen con el texto y siguen entrando en los dos paneles.
- **Prueba nueva:** `UiTests.Pause_ButtonsShareOneTextSize`, en es_UY y en, al 100 y al 150 %, medida en unidades del lienzo. Exige que cada rótulo ocupe una línea, que todos tengan el mismo tamaño y que ninguno se achique. Con el ancho fijo falla con los tamaños de arriba.
- **De paso, sala (PR #71):**
  - En esta tanda, la prueba de la sala falló una vez en inglés al 150 %: el rótulo del código y el código estaban pegados, y el redondeo los superponía por 0,01 unidades («CodeLabel ... pisa a Code»).
  - Ahora hay 4 unidades de aire entre los dos, y la prueba conserva su comprobación estricta.

| Comprobación | Resultado |
| --- | --- |
| Prueba nueva con el ancho fijo de 520 (restituido un momento, sin commitear) | FAIL como se esperaba: «es_UY 1,5: un solo tamaño de letra en la columna (CONTINUAR=40, OPCIONES=40, REPETIR CONFIGURACIÓN=33, REPETIR PRIMEROS PASOS=32, SALIR DE LA PARTIDA=40)» |
| PlayMode `MenuNavigationTests`, `UiTests`, `GameFlowTests`, `Session17PlayTests`, `RealInputTests`, `GuideLifecycleTests` (primera tanda) | 70/71: falló la prueba de la sala por la superposición de 0,01 descrita arriba |
| La misma tanda, con el aire en la sala | PASS 71/71 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25P`, commit `2147bdc`) | PASS 15/15, 0 problemas; revisado a ojo: en 4:3 al 150 % la columna de la pausa tiene un solo tamaño, igual que los botones del parte en 21:9; al 100 % no cambia nada |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas |
| EditMode, bots, red y rendimiento | NOT_RUN: el cambio es el ancho de unos botones |

## Sesión 25 · sala: columna derecha apilada y desafío con rótulo propio · rama `claude/s25-sala`

Sobre `main` `a3841ef` (PR #70 fusionada).

- **Antes** ([antes y ahora](docs/capturas/sesion25/sala.jpg)):
  - El desafío iba entero dentro de su botón («Desafío: Ronda estándar ▸» / «Challenge: Standard round ▸») y se partía en dos líneas chicas en todos los tamaños y en los dos idiomas.
  - En una partida por internet, el código de sala empezaba 16 unidades por debajo del borde superior del botón de desafío y lo tapaba. Ninguna captura lo mostraba: la auditoría nunca tenía código, porque Relay sigue BLOCKED.
- **Ahora:**
  - Dificultad y desafío tienen cada uno su rótulo (DIFICULTAD, DESAFÍO), y el botón muestra solo el valor.
  - Rótulos, botones y el bloque del código van apilados de arriba abajo, con alturas que crecen con el tamaño de texto.
  - **`Ui.OneLine`:** el ajuste automático de Unity parte la línea antes de achicar, así que en botones altos partía en dos. El ayudante baja el tamaño, medido punto a punto y sin pasar de 2/3, hasta que el texto entra en una línea. La primera versión calculaba el tamaño con una regla de tres y al 150 % partía igual: el ancho de los glifos no escala justo en proporción.
  - **Auditoría:** nueva captura `lobby_code`, la sala con un código de muestra. La sesión sigue en loopback.
- **Prueba nueva:** `UiTests.Lobby_RightColumn_StacksWithoutOverlap_EvenWithTheRoomCode`, en es_UY y en, al 100 y al 150 %, con el código a la vista. Comprueba:
  - Nada se pisa y todo queda dentro del panel.
  - El desafío entra en su botón en una línea.
  - Cada rótulo va arriba de su botón.
  - Con la sala anterior falla: «es_UY 1: ChallengeBtn ... pisa a CodeLabel».

| Comprobación | Resultado |
| --- | --- |
| Prueba nueva con la sala anterior (restituida un momento, sin commitear) | FAIL como se esperaba: «es_UY 1: ChallengeBtn ... pisa a CodeLabel» |
| Prueba nueva con la regla de tres en `Ui.OneLine` | FAIL: «es_UY 1,5: Ronda estándar ▸ en una linea. Expected 1, but was 2»; con la medición punto a punto, PASS |
| PlayMode `MenuNavigationTests`, `UiTests`, `GameFlowTests`, `Session17PlayTests`, `RealInputTests` | PASS 67/67 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25S`, commit `931ec86`) | PASS 15/15, 0 problemas, con `lobby_code` en las 15 variantes; revisadas a ojo: rótulos arriba, desafío en una línea y el código debajo sin pisar nada |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas; «Standard round ▸» en una línea |
| Sala por internet real (Relay) | BLOCKED: sin proyecto de Unity Cloud; el código se muestra con una sesión en loopback |
| EditMode, bots, red y rendimiento | NOT_RUN: el cambio es la maquetación de la sala |

## Sesión 25 · el botón «Vista para captura» se lee en una línea · rama `claude/s25-boton-captura`

Sobre `main` `5a2e560` (PR #69 fusionada).

- **Antes:** el botón del parte medía 210 unidades. El ajuste automático seguía con el tamaño máximo del botón grande y partía «VISTA PARA / CAPTURA» en dos líneas chicas. Además quedaba a 16 unidades de la esquina inferior derecha, sobre el borde del panel ([antes y ahora](docs/capturas/sesion25/boton_captura.jpg)).
- **Ahora:**
  - Una línea al tamaño del HUD, escalada con el tamaño de texto.
  - El ancho sigue al texto del idioma actual (en inglés «VIEW FOR SCREENSHOT» es más largo).
  - Margen de 24.
- **Prueba:** `MenuNavigationTests.Results_ButtonsDoNotOverlap_AndNumbersStayWithTheirLabels` comprueba también, en es_UY y en:
  - El texto del botón ocupa una línea y entra en el botón.
  - El botón queda dentro del panel y no pisa «Volver al menú».
  - Con el código anterior falla: «es_UY: VISTA PARA CAPTURA en una linea. Expected 1, but was 2».
- **Segundo arreglo:** la primera versión (`d6e7c07`, build `UncleExtraction_S25B`) pasó la prueba y la auditoría (15/15), pero en sus capturas el texto se salía del botón por los dos costados.
  - Causa: el ancho se recordaba por texto. Al cambiar el tamaño de texto con la partida en curso, el panel se rehace, y el botón nuevo tenía el mismo texto, así que no se volvía a medir. La auditoría lo hace en `hud_textsize_live`; un jugador, desde Opciones en la pausa.
  - Ahora la medida se borra al construir el panel.
  - La prueba cambia el tamaño con el parte a la vista y el mismo idioma (es 1 → 1,5 → 1; en 1 → 1,5). Sin el arreglo falla: «es_UY 1,5: VISTA PARA CAPTURA entra en el boton (356 en 283)».

| Comprobación | Resultado |
| --- | --- |
| Prueba ampliada con la primera versión (`d6e7c07`, sin borrar la medida) | FAIL como se esperaba: «es_UY 1,5: VISTA PARA CAPTURA entra en el boton (356 en 283)» |
| PlayMode de menús, interfaz y flujo (`MenuNavigationTests`, `UiTests`, `GameFlowTests`) | PASS 16/16 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25B2`, commit `5fd1429`) | PASS 15/15, 0 problemas; revisadas las 15 capturas del parte: una línea, dentro del botón y con margen al borde |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas; «VIEW FOR SCREENSHOT» en una línea |
| EditMode, PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio es la maquetación de un botón del parte |

Lección: la auditoría compara textos entre sí y no detecta texto que se sale de su botón; hay que mirar las capturas antes de abrir la PR.

## Sesión 25 · las teclas especiales tienen nombre propio y corto · rama `claude/s25-nombres-teclas`

Sobre `main` `4dfbc9f` (PR #68 fusionada).

- **Antes:** los nombres de las teclas venían de Windows a través del Input System y seguían el idioma del sistema, no el del juego:
  - Shift salía «Mayusculas», sin tilde, aun con el juego en inglés.
  - La barra espaciadora salía «Barra Espaciadora», demasiado largo para su botón en Opciones, que achicaba el texto ([antes y ahora](docs/capturas/sesion25/nombres_teclas.jpg)).
- **Ahora:** `InputBindings.Display` busca `input.key_<tecla>` antes de caer en el nombre del sistema, como ya hacía con el ratón. Hay entradas para Shift, Ctrl y Alt (izquierda y derecha), espacio, Tab, Enter, Esc, retroceso y Bloq Mayús:
  - es_UY: Mayús, Ctrl, Espacio, Esc…
  - en: Shift, Ctrl, Space, Esc…
- **Prueba nueva (EditMode):** `Session17Tests.SpecialKeys_HaveShortNamesInTheGameLanguage` comprueba:
  - Esfuerzo, esquivar y agacharse en los dos idiomas.
  - El ratón conserva sus nombres.
  - Cada entrada existe en los dos idiomas y tiene a lo sumo 11 caracteres.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 106/107 (1 omitida, la de siempre); la prueba nueva da PASS |
| PlayMode de menús, interfaz y entrada real (`MenuNavigationTests`, `UiTests`, `RealInputTests`) | PASS 61/61 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25N`, commit `e64f19e`) | PASS 15/15, 0 problemas; en Opciones «Esquivar: [Espacio]» y «Esfuerzo: [Mayús]» a tamaño normal |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas; «Shift» en «Cómo jugar» |
| PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio son textos de teclas, sin física, red ni escena |

## Sesión 25 · «Cómo jugar» muestra los controles con sus teclas · rama `claude/s25-controles`

Sobre `main` `8961258` (PR #67 fusionada).

- **Antes:** los controles de «Cómo jugar» eran una sola línea gris de 560 px con seis acciones separadas por puntos. Cortaba en medio de una acción («Mantené / para agarrar») y costaba recorrerla con la vista.
- **Ahora:** un panel CONTROLES a la derecha de las tarjetas de pasos, con una fila por acción ([antes y ahora](docs/capturas/sesion25/controles.jpg)):
  - Las teclas van en teclas claras del kit, en tinta oscura.
  - Cada tecla se mide con su nombre real, así que entran traducciones, teclas remapeadas y nombres del mando.
  - Las acciones quedan alineadas en una columna común.
- **Primer intento descartado:** con el panel debajo de las tarjetas, la página pasaba su alto (600 px al 100 %, 720 al 150 %) y `FitContent` la achicaba entera a ≈ 70 %, con el texto de los pasos más chico que antes. Lo vio la auditoría (build `UncleExtraction_S25K3`, commit `4d0d1b7`), aunque dio PASS porque nada se pisaba ni se cortaba. Al costado no suma alto: la página conserva su tamaño, y en 21:9 se achica menos que con la línea vieja. El ancho es lo que deja el lienzo, entre 420 y 640 px (más con texto grande); 4:3 es el caso justo, con 611 px. Tapa parte del tío del fondo, como ya lo hace Opciones.
- **Segundo arreglo:** la columna de acciones estaba limitada al 55 % del panel. En 4:3 con texto al 150 % en español, «Clic izq.» / «Clic der.» llegan a 353 unidades y la acción empezaba en 336: la tecla tapaba «Mantené para agarrar». Lo mostraron las capturas de la auditoría (build `UncleExtraction_S25K4`, commit `b0b5e24`), aunque dio PASS porque compara textos entre sí y no imágenes. Ahora la columna empieza siempre 20 unidades después de las teclas más anchas; si queda poco lugar, la acción se achica con el ajuste del texto.
- **Prueba nueva (PlayMode):** `MenuNavigationTests.HowTo_ListsEachControlWithItsKeys` comprueba:
  - Seis acciones y ocho teclas.
  - Cada tecla dentro del panel y sin pisar su acción.
  - Cada nombre entra en su tecla, con contraste de al menos 4,5:1.
  - El panel queda a la derecha de las tres tarjetas y dentro de la pantalla.
  - Corre en español e inglés, con texto al 100 y al 150 %, sobre un lienzo del ancho de 4:3 (la pantalla de las pruebas es de 640×480), y exige al menos 8 unidades de aire entre cada tecla y su acción. Con el límite del 55 % falla en «Clic der.» (es_UY, 150 %): teclas hasta 353, acciones desde 336.
  - El cálculo de contraste se comparte con la prueba de los campos de texto.

| Comprobación | Resultado |
| --- | --- |
| Prueba nueva con el límite viejo de la columna (restituido un momento, sin commitear) | FAIL como se esperaba en es_UY al 150 %: «Clic der.» pisa la acción (teclas hasta 353, acciones desde 336) |
| PlayMode de menús e interfaz (`MenuNavigationTests`, `UiTests`) | 14/15 en la tanda final: falló `Gamepad_TogglesCaptureView_AndRestoresResultsFocus` («Expected: True», línea 205: los resultados no aparecieron en los 3 s de espera). Corrió antes de la prueba nueva y no toca nada de este cambio; `MenuNavigationTests` repetida entera dos veces: PASS 8/8 y 8/8. Queda como intermitente, a vigilar. La tanda anterior con el panel al costado: PASS 15/15 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz es_UY (`ui_audit.ps1 -Build UncleExtraction_S25K5`, commit `ec7507a`) | PASS 15/15, 0 problemas; revisado a ojo: la página conserva su tamaño al 100 % y en 4:3 al 150 % la acción empieza después de las teclas |
| Auditoría de interfaz en (`-Lang en -Quick`, misma build) | PASS 6/6, 0 problemas |
| EditMode, PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio es la maquetación de una página del menú |

Los nombres de teclas que da Windows («Mayusculas» sin tilde, también en inglés; «Barra Espaciadora») se resolvieron en la sección siguiente (nombres propios y cortos).

## Sesión 25 · lo que se escribe en IP, puerto, código de sala y nombre se lee · rama `claude/s25-campos-texto`

Sobre `main` `a6010ac` (PR #66 fusionada).

- **Antes:** los campos de texto usan la tecla clara del kit de interfaz (`keycap.png`), cuya cara es `#F3E7CF`. Ese es justo `Ui.Text`, el crema con el que se escribía. La IP, el puerto, el código de sala y el nombre del jugador quedaban crema sobre crema, con contraste 1:1; solo el sombreado de la tecla los insinuaba ([antes y ahora](docs/capturas/sesion25/campos_texto.jpg), puerto e IP de Red local).
- **Ahora:** con la tecla del kit escriben en `Ui.Ink` (`#10171D`, ≈ 15:1), mediante el nuevo `Ui.FieldInk`. Sin el kit siguen en crema sobre el panel oscuro.
- **Prueba nueva (PlayMode):** `MenuNavigationTests.TextFields_AreReadableOnTheirBackground` abre Amigos, Red local y Opciones, y exige que cada campo contraste al menos 4,5:1 con su fondo. Con el color viejo falla: «Friends/Code … contrasta 1,0:1».

| Comprobación | Resultado |
| --- | --- |
| Prueba nueva con el color viejo (restituido un momento, sin commitear) | FAIL como se esperaba: «Friends/Code: texto … sobre … contrasta 1,0:1» |
| PlayMode de menús e interfaz (`MenuNavigationTests`, `UiTests`) | PASS 14/14 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz (`ui_audit.ps1 -Build UncleExtraction_S25C -Lang es_UY`, commit `5576df2`) | PASS 15/15, 0 problemas |
| Capturas de Red local a 1080p, antes y ahora | «7777» y «127.0.0.1» se leen en tinta oscura; antes apenas se adivinaban |
| EditMode, PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio es el color del texto de cuatro campos de menú |

## Sesión 25 · las manos se cierran con dedos de dos falanges · rama `claude/s25-manos`

Sobre `main` `ba96dac` (PR #65 fusionada).

- **Antes:** cada dedo de la mano en primera persona era una cápsula rígida que giraba entera desde el nudillo; al agarrar, la mano parecía un manojo de palitos.
- **Ahora:**
  - Dedos y pulgar tienen dos falanges: la base y la punta, que cuelga de su propio pivote. El cierre se reparte entre las dos; la punta termina casi con el mismo ángulo que el dedo rígido, pero la mano se curva alrededor de lo que agarra ([antes y ahora](docs/capturas/sesion25/manos.jpg): hombro, manija de la puerta y vaso).
  - Cada dedo tiene un nudillo en el dorso, y el meñique es algo más fino.
- **Solo presentación:** no cambia el punto de agarre, el alcance, la física ni la red. Se mantienen los nombres que usan las pruebas (`GripPose/Palm`, `GripPose/SleeveRoot`, `Cuff`).

| Comprobación | Resultado |
| --- | --- |
| Recorrido de agarres (`-ueGrabTour`) en `UncleExtraction_S25I` (antes) y `UncleExtraction_S25H` (ahora, commit `85cbf23`) | 8/8 puntos `Ok` en ambas, 0 excepciones; revisado a ojo: en la manija y el hombro los dedos rodean, sin huecos en las articulaciones |
| PlayMode de manos, tripulación y entrada real (`HandGripTests`, `CrewAvatarTests`, `RealInputTests`) | PASS 53/53; la manga se corre y la palma queda a la vista al agarrar («palma-puño en pantalla 0,098») |
| Materiales y escena tras PlayMode | 0 reescritos |
| Bot solo sin gráficos, `Bar_LastRound`, build S25H | PASS: arrastre 23,5 s y carrito 29,2 s, 0 excepciones |
| EditMode, PlayMode completo, red y rendimiento | NOT_RUN: son 9 piezas de presentación más por mano, sin colisión ni sombra; el banco de vistas fijas no muestra manos |

## Sesión 25 · los iconos del HUD dejan de tapar su texto · rama `claude/s25-iconos-hud`

Sobre `main` `d84a4a6` (PR #64 fusionada).

**Antes.** `Ui.Icon` usaba el ancla como pivote. Así, la posición que pasa cada llamada marcaba el borde izquierdo del icono, no su centro. Los cuatro iconos del HUD quedaban corridos medio ancho a la derecha, encima del texto de su caja:

- **Mano:** el icono, en 46–110, tapaba «LIBRE», que empieza en 92.
- **Energía:** el rayo tocaba «ENERGÍA» y la barra.
- **Aviso de ataque:** el icono, en 60–132, tocaba «Hacete a un lado», que empieza en 120.

**Ahora.** El pivote es el centro, que es lo que ya pasaba cada llamada ([antes y ahora](docs/capturas/sesion25/iconos_hud.jpg)).

**Prueba nueva (PlayMode).** `UiTests.Hud_IconsStayClearOfTheirText` comprueba que cada uno de los cinco iconos del HUD queda dentro de su caja y no pisa ningún texto ni barra hermana. Con el pivote viejo falla en la mano izquierda («el icono (x:46 … width:64) pisa Title (x:92 …)»).

La auditoría de interfaz compara textos entre sí, no iconos; por eso no lo había detectado.

| Comprobación | Resultado |
| --- | --- |
| Prueba nueva con el pivote viejo (restituido un momento, sin commitear) | FAIL como se esperaba: «LeftHand: el icono (x:46 … width:64) pisa Title (x:92 …)» |
| PlayMode de interfaz, entrada, ataques y flujo (`UiTests`, `GameFlowTests`, `Session17PlayTests`, `RealInputTests`, `AttackSignalTests`; el filtro abarcó 160 casos) | 159/160 con la prueba buscando el lienzo en el lugar equivocado (0 iconos hallados); corregida la búsqueda, `UiTests` PASS 7/7 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz (`ui_audit.ps1 -Build UncleExtraction_S25I -Lang es_UY`, commit `f55e8fa`) | PASS 14/15, 0 problemas. 4:3 al 125 %: NOT_RUN en la tanda (se quedó tras la captura `hud`, sin error, y el guardián la cortó a los 120 s); repetida sola, PASS en 26 s con 0 problemas en las 18 pantallas. En S25J y S25T esa variante pasó: queda como intermitencia de la herramienta, a vigilar |
| Capturas a 1080p, antes y ahora | Mano, aviso de ataque y energía: el icono queda en su columna, sin tocar el texto |
| EditMode, PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio mueve iconos del HUD, sin física, red ni escena |

## Sesión 25 · el reloj del HUD se lee sobre el techo claro · rama `claude/s25-reloj-hud`

Sobre `main` `4d4d399` (PR #63 fusionada).

- **Antes:** con el HUD contextual (el de fábrica), el reloj de la ronda va sin caja y en gris. Sobre el techo de chapa claro del bar casi desaparecía: contraste de ≈ 1,4:1 ([antes y ahora](docs/capturas/sesion25/reloj_hud.jpg)).
- **Ahora:** cuando no tiene caja, lleva un borde oscuro. El HUD detallado y los últimos 30 s conservan la caja y no lo necesitan.
- **Prueba nueva** (PlayMode) `UiTests.Hud_BareTimer_HasADarkEdge`:
  - Contextual: sin caja y con borde oscuro.
  - Detallado: con caja y sin borde.

| Comprobación | Resultado |
| --- | --- |
| PlayMode de interfaz, flujo y parte (`UiTests`, `GameFlowTests`, `Session17PlayTests`) | PASS 11/11; la prueba nueva da PASS |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz (`ui_audit.ps1 -Build UncleExtraction_S25T -Lang es_UY`, commit `a72563c`) | PASS 15/15, 0 problemas |
| Captura del HUD a 1080p y 720p, antes y ahora | El reloj sin caja se lee sobre el techo de chapa |
| EditMode, PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio es un borde de texto del HUD, sin física, red ni escena |

## Sesión 25 · el parte final con jerarquía: reconocimientos destacados · rama `claude/s25-parte-jerarquia`

Sobre `main` `8218af3` (PR #62 fusionada).

- **Antes:** en el parte, los reconocimientos («Mano firme:», «Desenganchador:», «Cerrajero:») se leían igual que el resto del texto.
- **Ahora** ([español e inglés](docs/capturas/sesion25/parte_jerarquia.jpg)):
  - Sus títulos van en negrita, en el turquesa del encabezado del panel.
  - La línea final de jugadores y dificultad va en gris: es contexto, no un logro.
- El texto del parte no cambia: `RoundStats.Render` solo nombra su cantidad de reconocimientos (`ShownBest`), y el estilo lo pone `GameFlowUI.StyleReport`.
- **Prueba nueva** (EditMode) `ReportStyleTests.Awards_TitleHighlighted_TextUnchanged`:
  - Solo los reconocimientos llevan el acento.
  - El texto plano coincide con el parte.
  - Sin reconocimientos, el estilo queda como antes.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 105/106; la prueba nueva da PASS |
| PlayMode del parte, el flujo y la interfaz (`GameFlowTests`, `ReplayFeatureTests`, `Session17PlayTests`, `UiTests`) | PASS 13/13 |
| Materiales y escena tras PlayMode | 0 reescritos |
| Auditoría de interfaz (`ui_audit.ps1 -Build UncleExtraction_S25J -Lang es_UY`, commit `d103023`) | PASS 15/15 (5 aspectos × texto al 100, 125 y 150 %), 0 problemas; incluye el parte (`results`) |
| Parte con ventana, ronda real del bot, español e inglés | Títulos en turquesa y negrita, configuración en gris, «Desenganchador: Jugador 1 (1 vez)» / «Unhooker: Player 1 (1 time)» |
| PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio es estilo de texto del parte, sin física, red ni escena |

## Sesión 25 · el desenganchador dice cuántas veces · rama `claude/s25-parte-vez`

Sobre `main` `d8a1ab8` (PR #61 fusionada).

- El parte final mostraba un número pelado: «Desenganchador: Jugador 1 (1)». Ahora dice «(1 vez)» o «(3 veces)», y en inglés «(1 time)» o «(3 times)», con las mismas claves de singular y plural (`Loc.Count`) que el resto de los conteos del parte.
- Prueba nueva (EditMode) `ReportStyleTests.Unhooker_SaysHowManyTimes`: 1 y 3 en los dos idiomas.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 104/105; la prueba nueva da PASS |
| PlayMode del parte, el flujo y la interfaz (`GameFlowTests`, `ReplayFeatureTests`, `Session17PlayTests`, `UiTests`) | PASS 13/13 |
| Materiales y escena tras PlayMode | 0 reescritos |
| PlayMode completo, bots, red y rendimiento | NOT_RUN: el cambio es un texto del parte, sin física, red ni escena |

## Sesión 25 · charcos que reflejan la calle y sondas de la calle que no tapa la camioneta · rama `claude/s25-charcos`

Sobre `main` `37af66b` (PR #60 fusionada).

- **Charcos** ([antes y ahora](docs/capturas/sesion25/charcos.jpg)):
  - **Antes:** tres discos opacos de borde duro, que parecían agujeros.
  - **Ahora:** 22 charcos en el cordón, en la calle y algunos en las veredas. Cada uno es un quad transparente con forma irregular, tomada de un atlas 2×2 con aureola de asfalto mojado.
  - **Cómo se ven:** el agua solo oscurece lo que tiene debajo (el asfalto se sigue viendo) y suma el reflejo entero, con mezcla premultiplicada.
  - **Material:** flujo especular con mapa. Reflectancia y lisura valen cero fuera de la forma, así que el quad no brilla donde no hay agua.
  - **Sin brillos directos:** donde la lisura pasa del agua a la aureola, la luna dibujaba un contorno brillante.
  - **Qué se ve en el agua:** el reflejo de las sondas (farol de sodio, luces de la camioneta, ventanas de la fachada, la luna del cielo) en su lugar.
  - **Texturas:** las genera `tools/art/make_shell_textures_s25.py`; las texturas anteriores salen idénticas byte a byte.
  - **Solo presentación:** sin colisión ni sombra, lejos de la camioneta y de los autos. No se resbala.
- **Reflejos de la calle:**
  - **Antes:** una sola sonda, sin proyección de caja, 0,7 m arriba del techo de la camioneta. Media esfera veía chapa, así que charcos y pintura reflejaban cielo o techo en lugar de la calle.
  - **Ahora:** dos sondas con proyección de caja, una a cada lado del eje de la camioneta. Se capturan en el carril a la altura de los ojos y van de la fachada del bar a la cuadra de enfrente (z −20,2).
  - Se dibujan una vez al cargar, a 256 px.
- **Escena** frente a `main`:
  - Salen los tres `Puddle` y `Probe_Street`.
  - Entran `shell_puddles`, `Probe_Street_W` y `Probe_Street_E`.
  - Ningún collider cambia.
- **Prueba nueva** (PlayMode) `PuddleTests`:
  - Los charcos son planos y transparentes, sin colisión ni sombra, y no pisan la camioneta ni los autos.
  - Los discos viejos ya no están.
  - Las sondas de la calle están a la altura de los ojos, fuera de la camioneta, y cubren cada charco de la calzada.
- **Corrección de pendientes:** el punto 4 decía que el código de sala no se podía escribir con mando. Sí se puede: hay teclado en pantalla desde `929f7a8`, con prueba en `MenuNavigationTests`.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 103/104 |
| PlayMode completo | PASS 358/369, 0 fallas; `PuddleTests` da PASS |
| Materiales y escena tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25P2`, commit `353e2ea`) | PASS: bar 21,7 s arrastre y 42,1 s carrito; laboratorio 33,9 s y 31,4 s; sin excepciones |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 18,8 s, 0 excepciones en los dos procesos |
| Rendimiento sin vsync, RTX, calidad alta (S25K2 → S25P2) | 312 / 303 → 311 / 302 fps; GPU 2,24 / 2,29 → 2,28 / 2,35 ms (+0,04 a 0,06 ms). Las dos builds rindieron menos que en la tanda anterior (≈ 390 fps): la máquina estaba más cargada, y la comparación es en la misma tanda |
| Rendimiento sin vsync, Iris Xe, calidad baja | 240,9 / 240,8 → 237,2 / 236,8 fps; GPU 3,49 → 3,56 ms (+0,07 ms; en calidad baja no hay sondas en tiempo real, así que es el costo de los quads transparentes) |

## Sesión 25 · cielo de noche propio para la calle · rama `claude/s25-cielo`

Sobre `main` `6569ede` (PR #59 fusionada).

- **Antes:** el cielo era el procedural de Unity con poca exposición, un azul plano.
- **Ahora:** un shader propio, `UncleExtraction/NightSky` ([antes y ahora](docs/capturas/sesion25/cielo.jpg)):
  - Degradé de añil en el cenit a un azul más claro sobre el horizonte.
  - Resplandor ámbar de ciudad pegado al horizonte (sodio en la bruma), contra el que se recortan las siluetas lejanas.
  - Estrellas escasas y quietas (no titilan, para no distraer) que se apagan cerca del horizonte.
  - Una luna con mares suaves y halo frío, en la dirección opuesta a la luz de luna de la escena, así sombras y luna coinciden.
  - Es solo presentación: la luz ambiente sigue siendo Trilight, y los reflejos en tiempo real solo ven el cielo nuevo.
- **Material:** `BarShell.NightSky` crea `Sky_Night_S25.mat` y fija todos sus valores desde el código, así que el constructor es la fuente de verdad. El material procedural anterior (`Sky_Night.mat`) queda para comparar.
- **Escena** frente a `main`: solo cambió la referencia al material del cielo. Ningún objeto, posición, collider ni luz.
- **Prueba nueva** (PlayMode) `NightSkyTests`: la escena usa el shader propio y se puede dibujar, la luna está opuesta a la luz direccional y por encima de los techos, y la densidad de estrellas y el tamaño de la luna son creíbles.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 103/104 |
| PlayMode completo | PASS 357/368, 0 fallas; `NightSkyTests` da PASS |
| Materiales y escena tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25K2`, commit `37d83fc`) | PASS: bar 22,4 s arrastre y 52,8 s carrito; laboratorio 34,2 s y 60,2 s; sin excepciones |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 18,0 s, 0 excepciones en los dos procesos |
| Rendimiento sin vsync, RTX, calidad alta (S25F2 → S25K2) | 399 / 385 → 393 / 377 fps; GPU 2,26 / 2,36 → 2,29 / 2,41 ms (+0,03 a 0,05 ms) |
| Rendimiento sin vsync, Iris Xe, calidad baja | 234,3 / 233,6 → 235,1 / 233,5 fps; GPU 3,56 → 3,55 / 3,56 ms |

## Sesión 25 · los faroles de la ciudad alumbran la vereda · rama `claude/s25-faroles`

Sobre `main` `a7e7d42` (PR #58 fusionada).

- **Antes:** los seis faroles que trajo la ciudad solo tenían la luminaria encendida, y la calle seguía oscura debajo.
- **Ahora:** cada farol tiene un foco hacia abajo, igual al de la vereda del bar (`BarDressing`, `Street_Light`): sodio, intensidad 13 y apertura de 105°. Tiene un alcance un poco menor (11 m en vez de 12) y no da sombra, así que seis luces más en Forward+ cuestan poco. Quedan sobre el cordón, en x = ±19, ±33 y ±47, fuera de la calle jugable. Deja un charco cálido en la vereda y en el borde de la calle ([antes y ahora](docs/capturas/sesion25/faroles.jpg)).
- **Escena** regenerada con `BarShell.UpdateScene` y comparada con HEAD: solo 6 objetos `City_Lamp_Light` nuevos (GameObject, Transform y Light). No cambió ninguna posición, rotación, escala, collider ni intensidad de luz anterior.
- **Prueba nueva** (PlayMode) `CityBackdropTests.CityLamps_LightTheSidewalk_LikeTheBarLamp_WithoutShadows`: seis focos en esas posiciones, hacia abajo, sin sombra, sobre el borde de la calle, con el mismo color e intensidad que el farol del bar y sin superar su alcance.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 103/104 |
| PlayMode completo | PASS 356/367, 0 fallas; la prueba nueva de los faroles da PASS |
| Materiales y escena tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25F2`, commit `2d1bca7`) | bar: PASS, arrastre 22,1 s y carrito 33,4 s. Laboratorio: carrito PASS en 50,3 s; arrastre **FAIL (TIMEOUT a los 645 s)**, y después **PASS 5/5** (15,6–37,5 s) |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 47,1 s, 0 excepciones en los dos procesos |
| Rendimiento sin vsync, RTX, calidad alta (S25U2 sin faroles → S25F2) | 403 / 383 → 392 / 380 fps; GPU 2,22 / 2,37 → 2,30 / 2,41 ms (+0,04 a 0,08 ms) |
| Rendimiento sin vsync, Iris Xe, calidad baja | 234,6 / 235,6 → 234,4 / 235,0 fps; GPU 3,55 ms en las dos |

- **El TIMEOUT del arrastre en el laboratorio no viene de este cambio:** la rama no toca el laboratorio ni el código del juego, solo la escena del bar. Queda como intermitente conocido del bot (1 de 6 corridas):
  - El bot arrastró al tío **de pie** desde el antebrazo y el hombro hasta la abertura trasera de la camioneta. El tío quedó con la pelvis en z ≈ −9,0, justo afuera de la abertura (−9,25), y a 1,21 m de altura.
  - El jugador quedó adentro, en z ≈ −10,75, tirando hacia la cabina. El tío nunca entró: «trabado… se corre de costado» cada 5–10 s y «QUIETO 15 s» 22 veces, durante 600 s.
  - Probablemente el tío de pie no pasa por la abertura y el bot no tiene un plan para eso, como esperar a que caiga o tomarlo de los tobillos. Es lo próximo a revisar (registro: `.local-setup/logs/s25f/headless_PhysicsLab_drag.log`).

## Sesión 25 · auditoría de interfaz de la build nueva y textos del parte · rama `claude/s25-auditoria-ui`

Sobre `main` `9ee9dd9` (PR #57 fusionada).

- **`ui_audit.ps1 -Build <carpeta>`:** antes la auditoría solo podía revisar `Builds\UncleExtraction`, la build de referencia, que no se pisa. Ahora recibe la carpeta. El valor por defecto sigue siendo la de referencia, y el preflight revisa la build elegida.
- **Auditoría sobre una build limpia de este código** (`UncleExtraction_S25U`, commit `83865af`, en español): PASS en las 15 variantes (720p, 1080p, 21:9, 16:10 y 4:3, con texto al 100/125/150 %). Ningún texto fuera de pantalla, recortado, encimado ni tapado.
- **Revisión a ojo de las capturas** (720p con texto al 150 %, y 1080p al 100 %). Lo que la auditoría automática no ve:
  - El parte decía «El tío: 1 ataques (0 frenados) y 0 golpes.», y en inglés «1 attacks». Ahora cada cantidad concuerda con su sustantivo («1 ataque», «1 golpe», «1 frenado»; «1 attack», «1 hit»). Lo mismo en los destacados: «1 levantada», «2 golpes frenados». Los frenados solo aparecen si hubo alguno. Esto usa `Loc.Count(clave, n)` con claves `_one` y `_other`.
  - Cuando algo tapaba la puerta de la camioneta, el aviso mostraba el nombre interno del objeto: «Transport_Cart bloquea la puerta», también en inglés. Ahora viaja una clave (`object.cart`, `object.glass` u `object.thing`) que cada jugador traduce: «El carrito bloquea la puerta» o «The cart is blocking the van door». El bot reconoce el aviso por la clave nueva.
  - La pantalla de prueba de marcadores de la auditoría usaba el nombre guardado («Jugador 1»), no el que se muestra. Ahora usa el que se muestra.
- **Nuevas pruebas en EditMode:** `VanDoorMessageTests` (carrito, vaso y objeto cualquiera en los dos idiomas) y dos en `ReportStyleTests` (concordancia del renglón del tío y de los destacados).

| Comprobación | Resultado |
| --- | --- |
| Auditoría de interfaz (`UncleExtraction_S25U`, español, 15 variantes) | PASS 15/15, 0 problemas |
| EditMode | PASS 103/104 (9 pruebas nuevas) |
| PlayMode completo | PASS 355/366, 0 fallas |
| Materiales tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25U2`) | PASS: bar 25,4 s arrastre y 37,0 s carrito; laboratorio 56,5 s y 30,5 s; sin excepciones |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 18,4 s, 0 excepciones en los dos procesos |
| Parte final con ventana, español e inglés | «El tío: 2 ataques y 1 golpe.» y «The uncle: 4 attacks, 4 hits.» ([captura](docs/capturas/sesion25/parte_plurales.jpg)) |

- **Queda sin cambiar:** el destacado «Desenganchador: Jugador 1 (1)» muestra la cantidad sin sustantivo, igual que antes. Se entiende, pero podría decir «1 mano».

## Sesión 25 · el bot de carrito ya no se queda quieto con el asa en el borde del alcance · rama `claude/s25-bot-borde-alcance`

Sobre `main` `c287f14` (PR #56 fusionado). Es el pendiente que dejó la ciudad: la falla intermitente de `SoloAttempt_Cart_Normal_Succeeds`.

- **Causa** (registro de la falla):
  - El bot iba a buscar el carrito vacío con el asa a 1,20 m. Es justo el borde del alcance que usa el bot (alcance 1,4 − 0,2).
  - Con el vaivén de la cabeza, el asa entraba y salía del alcance varias veces por segundo. Al alcance no caminaba, pero no podía apuntarle; fuera daba un paso mínimo.
  - Cada alternancia reiniciaba el plazo de 1 s que lo manda a rodear el carrito, así que nunca rodeaba.
  - Su detector de «trabado» tampoco se activaba, porque al quedarse quieto se reinicia.
  - Resultado: 210 s quieto en el umbral, sin una sola línea en el registro.
- **Arreglo** (solo en el bot, `LabAutopilot`): el plazo solo se reinicia si el asa queda claramente lejos (más de 1,45 m). En el borde del alcance el plazo corre y a 1 s rodea el carrito, como ya hacía cuando algo tapaba el asa.
  - El acercamiento con el carrito cargado no cambia: tiene su propio respaldo (si no progresa en 1,5 s, rodea) y no hay evidencia de que falle.
- **Verificación:** el caso es raro y no se repitió en estas corridas; se corrigió la causa, no se reprodujo.

| Comprobación | Resultado |
| --- | --- |
| Intentos solos (`SoloAttemptTests`, PhysicsLab, PhysicsLab_Articulated y Bar_LastRound), dos tandas | PASS 20/20 y 20/20 (4 omitidas), carrito en el bar en 62,5 y 37,3 s |
| EditMode | PASS 94/95 |
| PlayMode completo | PASS 355/366, 0 fallas |
| Materiales tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25B`) | PASS: bar 21,9 s arrastre y 40,2 s carrito; laboratorio 19,6 s y 23,3 s; sin excepciones |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 18,3 s, 0 excepciones |

## Sesión 25 · la ciudad sigue más allá de la cuadra del bar · rama `claude/s25-ciudad`

Sobre `main` `77c4d96` (PR #55 fusionado). Con las vistas fijas corregidas se vio el problema visual más grande que quedaba: desde la vereda y la camioneta, el mundo terminaba en x = ±17,6. Después del último local se veía la parte de abajo del cielo, sin piso ni edificios.

- **Las dos cuadras siguen** hasta x ±57 (`BarShell.City`, determinista con semilla fija):
  - edificios de ladrillo, revoque y ocre, de 5,5 a 12,5 m;
  - parapeto y cornisa sobre los locales;
  - en planta baja, persiana baja, vidriera encendida o puerta oscura;
  - ventanas por piso: la mayoría oscuras, algunas con luz cálida, fría o el azul de una tele.
- **La calle termina contra una cuadra de frente** en cada punta (x ±58).
- **Silueta de ciudad lejana** detrás de la cuadra de enfrente, detrás del bar y a los costados (entre 42 y 96 m): edificios de 12 a 38 m, con ventanas sueltas encendidas y una baliza roja en los más altos. La niebla los apaga con la distancia.
- **Piso, vereda, cordón, línea amarilla y faroles.**
  - El asfalto y la vereda del bar siguen, con la misma densidad de textura que el piso y la vereda existentes, y el cordón y la línea amarilla continúan.
  - Hay seis faroles sobre el cordón, cada 14 m, con solo la luminaria encendida (sin luz real).
- **Costo y seguridad.**
  - Todo va en 16 mallas, una por material, sin colisiones, sombras ni luces.
  - Ningún vértice de edificio cae dentro de la calle jugable (|x| < 17,5, z entre −20,1 y −2,4), y el piso queda plano. Lo comprueba `CityBackdropTests`.
  - La escena se actualizó con `BarShell.UpdateScene` (el camino del menú). Por nombres, solo se agregaron los 16 objetos `shell_city_*` y no se quitó nada.
- **Tres materiales** (`Amb_Jukebox_Amber`, `Amb_Jukebox_Pink`, `Amb_Neon_Red`) cambian solo el canal alfa del color de emisión, que el shader no usa. Ahora coinciden con lo que escribe el generador; en la PR #50 los RGB se habían ajustado a mano.

| Comprobación | Resultado |
| --- | --- |
| `CityBackdropTests` | PASS |
| EditMode | PASS 94/95 |
| PlayMode completo | 354/366, 11 omitidas, **1 FAIL intermitente**: `SoloAttempt_Cart_Normal_Succeeds` quedó «moviendo el carrito a un lugar abierto» junto a la puerta durante 300 s, sin moverse, con el tío de vuelta en la barra. Sola, en la misma rama: **PASS 3/3** (27,9, 31,8 y 57,7 s) |
| Escena antes y después | Posiciones, rotaciones, escalas y tamaños de colisión idénticos; solo se suman los 16 objetos de la ciudad, en el origen. Cambia el orden interno de los objetos regenerados |
| Materiales tras PlayMode | Solo los 3 de alfa de emisión, ya mencionados |
| Bot sin gráficos (build `UncleExtraction_S25C`) | PASS: arrastre 29,8 s y carrito 55,3 s, sin excepciones |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 20,0 s, 0 excepciones |
| Banco, sin vsync, contra la misma build sin la ciudad (`S25H`) | GPU automática, calidad alta: 380–392 contra 388–408 fps (GPU +0,1 ms). Iris Xe, calidad baja: 236 contra 241–242 fps (GPU +0,1 ms) |

**Pendiente (bot, no juego), ya resuelto:** el autopiloto de carrito podía quedar trabado junto a la puerta, repitiendo «moviendo el carrito a un lugar abierto» con movimiento nulo. La causa y el arreglo están en la sección «el bot de carrito ya no se queda quieto con el asa en el borde del alcance», más arriba.

Captura: `docs/capturas/sesion25/ciudad.jpg`.
- Arriba: la vereda antes (el mundo terminaba detrás del árbol) y después.
- Abajo: la calle hacia el oeste y la cuadra de enfrente con la ciudad detrás.

## Sesión 25 · las vistas fijas vuelven a ser las pedidas: recorrido de capturas y banco de rendimiento · rama `claude/s25-herramientas-camara`

Sobre `main` `4d0de87` (PR #54 fusionado).

- **Defecto en las herramientas, no en el juego.** El recorrido de capturas (`CamTour`) y el banco (`Bench`) sueltan la cámara del jugador para ponerla en vistas fijas. La sacudida de la sesión 25 (`CameraFeel`) escribe la rotación local de esa cámara en cada cuadro. Con la cámara suelta, esa rotación es la del mundo y pisaba la vista pedida: todo miraba hacia el fondo del bar.
  - Las vistas de la camioneta, la vereda y el tío desde atrás de la barra mostraban la fachada o la pared de las botellas.
  - Varias capturas «de la camioneta» de esta sesión eran en realidad de la puerta.
  - En partida no pasa nada: la cámara sigue unida al cuerpo.
- **Arreglo.** Ahora las dos herramientas usan `CameraFeel.FreeCamera(cam)`, que apaga la sacudida de esa cámara antes de soltarla. La prueba `CameraFeelTests.FreeCamera_KeepsTheRequestedView` comprueba tres vistas, una hacia la calle.
- **Medición correcta contra la referencia** (`perf_bench.ps1`, 1920×1080, sin vsync, 2 repeticiones, las mismas vistas en las dos):

| Build | GPU automática, calidad alta: fps · GPU ms · CPU ms | Iris Xe, calidad baja: fps · GPU ms · CPU ms |
| --- | --- | --- |
| Referencia `UncleExtraction` (0.17.0) | 289–301 · 2,9–3,2 · 2,0 | 168–172 · 5,1–5,3 · 2,6 |
| `main` + este arreglo (`S25H`) | **306–310 · 2,4–2,6 · 1,5** | **247–249 · 3,4 · 1,8** |

  Con todo lo de la sesión 25 (bar, luz, tripulación, barman, calle) la build va más rápido que la referencia. La referencia también dibujaba la cámara general por debajo, desde el techo y más barata; apagarla compensa con margen.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 94/95 |
| PlayMode completo | PASS 354/365 (11 omitidas, 0 fallas), con la prueba nueva |
| Materiales tras PlayMode | 0 reescritos |
| Recorrido de 16 vistas (build `UncleExtraction_S25H`) | 0 excepciones; camioneta abierta, su interior, vereda con la camioneta y el tío de frente desde atrás de la barra |

Captura: `docs/capturas/sesion25/recorrido_vistas_corregidas.jpg`. Arriba, la vista «camioneta» antes y después; abajo, la vista del tío desde atrás de la barra antes y después.

## Sesión 25 · sin «+» de depuración sobre los paneles y el parte final con título propio · rama `claude/s25-mira-paneles`

Sobre `main` `5183dae` (PR #53 fusionado). Dos detalles vistos en las capturas reales de la pantalla de conexión y del parte final.

- **Una mira de más.** El HUD de depuración (`LabDebugHud`) dibujaba un «+» en el centro siempre, también en la build final. Aparecía:
  - sobre el cartel «Conectando…»;
  - sobre el parte final (tapaba «cerró las puertas»);
  - en juego, encima de la mira del HUD.

  El HUD del juego (`GameHud`) ya tiene su propia mira, que se oculta con avisos, paneles y sin control. Ahora el «+» solo se dibuja cuando no hay HUD del juego, como el resto de los textos de depuración.
  - Las capturas del recorrido no lo mostraban porque apagan `LabDebugHud`; las del autopiloto y la de conexión, sí.
- **Encabezado del parte.** «PARTE DE EXTRACCIÓN · Tiempo 0:46 · Caídas 0» se cortaba donde caía: «… Tiempo 0:46 ·» / «Caídas 0». Ahora el título va solo en su renglón, en negrita, y el tiempo y las caídas en el siguiente.
  - Es la misma cantidad de renglones que antes con el corte.
  - El texto de `RoundStats.Render` no cambia: solo la presentación (`GameFlowUI.StyleReport`).
- **Resumen del tío.** «El tío: 3 ataques, 2 golpes, 0 frenados a mitad de camino.» dejaba «camino.» solo en el renglón siguiente. Ahora dice «El tío: 3 ataques (0 frenados) y 2 golpes.», y en inglés «The uncle: 3 attacks (0 stopped), 2 hits.». Mismo dato, en un renglón.
- **Nombre por defecto en inglés.** Sin nombre elegido, cada jugador se llama «Jugador N». Ese texto viaja a todos y se guarda así en el parte, por eso en inglés el parte decía «Jugador 1 grabbed him first».
  - Ahora se traduce al mostrarlo, en cada cliente y en su idioma (`PlayerMotor.DisplayName`, clave `player.default`): «Player 1» en inglés. Cubre el parte (momentos, destacado y premios), las marcas sobre la cabeza, la sala de espera («esperando a …»), «lo tiene …» y «ayudá a … a levantarse».
  - Lo replicado y los registros no cambian. Un nombre elegido se muestra tal cual.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 94/95, con `ReportStyleTests` (título solo y el texto sin cambios, en los dos idiomas; nombre por defecto traducido y nombres elegidos intactos) |
| PlayMode completo | PASS 353/364 (11 omitidas, 0 fallas) |
| Materiales tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25M`) | PASS: arrastre 58,4 s y carrito 45,2 s, sin excepciones |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 18,4 s, 0 excepciones |
| Capturas reales | Conexión sin «+». Parte en español al 100 % y en inglés al 150 %: título solo, resumen del tío en un renglón, «Player 1» en inglés y todo dentro del panel |

Captura: `docs/capturas/sesion25/paneles_parte.jpg`.

## Sesión 25 · la cámara de conexión encuadra la calle y ya no dibuja de más · rama `claude/s25-vista-general`

Sobre `main` `b4966a9` (PR #52 fusionado).

- **Lo que se veía al conectar.** Hasta que aparece el jugador local (al entrar por Relay pueden ser varios segundos), la escena se ve por `Overview_Camera`. Mostraba el techo del bar desde arriba, con el horizonte negro, y sin posproceso: `ScenePostFx` solo actuaba sobre `Camera.main`.
  - Ahora está a la altura de la calle, al costado de la camioneta, en (−4; 2,1; −10). A la izquierda se ven la puerta con el cartel y el farol; a la derecha, la caja abierta con la luz trasera. Quedan a los lados del cartel «Conectando…», que ocupa el centro. Es el objetivo del juego en una imagen.
  - Se calculó con la cámara real y se verificó con un invitado que apunta a un anfitrión inexistente y queda conectando (`-ueClient 127.0.0.1 -uePort 7899 -ueShot`). El primer encuadre, visto así, dejaba la puerta detrás del cartel.
  - La vista personalizada de `CamTour` sale corrida respecto de esa cámara (usa la del jugador): para esta vista, manda la captura real.
  - Se cambió en el generador (`LevelSpecs`) y en `Bar_LastRound.unity` (solo la transform de esa cámara, que no tiene red).
  - `ScenePostFx` le pone posproceso mientras no hay cámara principal.
  - La vista «general» del recorrido de capturas es la misma.
- **Costo oculto corregido.** Nadie apagaba la cámara general. Con profundidad −10, seguía dibujando la escena entera cada cuadro por debajo de la del jugador, sin que nadie la viera. Ahora `PlayerMotor` la apaga cuando aparece el jugador local y la vuelve a encender si se despawnea con la escena abierta.

Banco de vistas fijas (`perf_bench.ps1`, 1920×1080, sin vsync, 2 repeticiones). **Corrección posterior:** en las builds de la sesión 25 estas vistas salían giradas, porque la sacudida de cámara pisaba la vista pedida. La diferencia entre `S25BM` y `S25V` vale, porque las dos tenían el mismo defecto. La comparación con la referencia no valía: mirá la sección «las vistas fijas vuelven a ser las pedidas», más arriba, para la medición correcta.

| Build | GPU automática, calidad alta: fps · GPU ms · CPU ms | Iris Xe (`-Device 1`), calidad baja: fps · GPU ms · CPU ms |
| --- | --- | --- |
| Referencia `UncleExtraction` (0.17.0, `66b7e1c`) | 290 · 3,0–3,2 · 1,9–2,1 | 171 · 5,1 · 2,6 |
| Sesión 25 con barman (`S25BM`) | 183–192 · 5,2–5,4 · 3,2–3,3 | 126 · 7,2 · 2,8 |
| Esta rama (`S25V`) | 290–299 · 2,5–2,9 · 1,7 | 245 · 3,45 · 1,9 |

- Con la cámara apagada vuelve todo lo que había sumado la sesión 25 (gráficos, avatares, barman), y queda por encima de la referencia, que también dibujaba la vista general (del techo, más barata).
- **Con vsync no se puede medir mientras la sesión de Windows está bloqueada:** las tres dan ~3 fps con p95 de 760 ms. Es la limitación de presentación ya conocida, no del juego.
- La primera tanda del banco quedó descartada porque se superpuso con capturas.
- Sin otros costos ocultos parecidos: las sondas de reflejo se renderizan una vez (`OnAwake`), la escena tiene una sola cámara y no hay cámaras ni texturas de render en tiempo de ejecución fuera de las de depuración.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 91/92 |
| PlayMode completo | PASS 353/364 (11 omitidas, 0 fallas), con `OverviewCameraTests`: la puerta y la caja abierta en cuadro, a la altura de la calle; la cámara se apaga cuando aparece la del jugador. Con la pose final, `OverviewCameraTests` + `StreetPlayTests` PASS 2/2 |
| Materiales tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25V`) | PASS: arrastre 32,9 s y carrito 32,2 s, sin excepciones; «cámara general apagada» al aparecer |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión en Success a los 18,4 s, 0 excepciones; la cámara se apaga en el anfitrión y en el invitado |

Captura: `docs/capturas/sesion25/camara_conexion.jpg`. A la izquierda, la vista general anterior (recorrido); a la derecha, la pantalla real de conexión.

## Sesión 25 · hay un barman detrás de la barra · rama `claude/s25-barman`

Sobre `main` `7992cdb` (PR #51 fusionado).

- **Por qué.** Con la campana de última ronda, el tío «se da vuelta hacia el barman», y el comentario de la torre de vasos decía «reacciona el barman», pero detrás de la barra no había nadie. El guion además tenía un remate que nunca sonaba: el tío dice «No me voy. Yo trabajo acá.» (DLG_011) y el cantinero contesta «Vos nunca trabajaste acá.» (DLG_012, evento `bartender_reply`, sin ningún `Say`).
- **`Barman`** (solo presentación: sin colliders, cuerpos ni estado de red). Es un `CrewAvatar` de vitrina con aspecto propio, `CrewAvatar.Barkeep`, que no está entre los cuatro de los jugadores: camisa blanca arremangada, chaleco bordó, moño, bigote y peinado a la gomina.
  - **Dónde está:** x 3,6 y z 9,5, en el pasillo entre la barra (9,3) y el estante (9,7). Queda libre de la caja registradora, bajo la luz del cartel y a un costado de la línea del tío (x 4,5), para no taparle las poses de ataque.
  - **Repasando:** sostiene un vaso y lo repasa con un trapo, mirando la barra.
  - **De reojo:** cada tanto mira al tío; si lo ve aferrado a la barra, niega con la cabeza.
  - **Campana:** se acerca hasta x 4,1 sin pasar al frente del tío, lo mira y levanta el dedo («última ronda»).
  - **Torre de vasos:** se agarra la cabeza mirando los vasos.
  - **Remate:** cuando el tío termina «Yo trabajo acá», el cantinero contesta, lo señala y mueve la boca. Murmura con el mismo sintetizador del balbuceo, más grave (tono 0,8), desde su cabeza.

  Lee solo lo que ya llega a todos los pares: `BarProps.BellRings` y `Falls`, la ronda, la línea en pantalla y la posición del tío. Con cada ronda vuelve a su lugar. `-ueNoBarman` lo saca, para comparar.
- **`CrewAvatar`** (los jugadores no cambian; peso de pose 0 y sin mirada):
  - poses de vitrina: manos, mirada a un punto del mundo y boca que habla;
  - pelo `Slick`;
  - chaleco con tela propia;
  - bigote sin barba;
  - moño;
  - mangas arremangadas.

  Con pose, el codo va abajo y afuera: la dirección de codo de los jugadores, con la mano cerca del pecho, lo metía en el torso y el antebrazo le salía del mentón (visto en las capturas y corregido).
- **Capturas** (`.local-setup/captures/s25bm*`; la vista del tío es de la build final): se lo ve desde el salón, en la vista del tío (a la izquierda, sin taparlo) y en el fondo del menú. En el primer plano se leen los ojos, la nariz y el bigote. Mirando el vaso de cerca agachaba la cabeza y se le veía la coronilla; ahora mira la barra.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 91/92 (1 omitida) |
| PlayMode completo | 351/363 con 1 FAIL: `CrewAvatarTests.LocalPlayer_OnlyCastsAShadow` tomaba «cualquier `CrewAvatar`» como el jugador local y encontró al barman. Ahora toma el que tiene `PlayerMotor` (las mismas condiciones); `CrewAvatarTests` + `BarmanTests` PASS 6/6 |
| `BarmanTests` | PASS 2/2. Sin colliders ni cuerpos, más de 30 piezas, entre la barra y el estante, a un costado del tío y mirando al salón. Con la campana se acerca sin pasar al frente y levanta la mano; con los vasos, las manos a la cabeza; vuelve a su lugar. Con «Yo trabajo acá» contesta DLG_012, después de la línea del tío, murmurando más grave y señalando hacia el salón |
| Materiales tras PlayMode | 0 reescritos |
| Bot sin gráficos (build `UncleExtraction_S25BM`) | PASS: arrastre 22,5 s y carrito 50,5 s, sin excepciones |
| Red en dos procesos sin ventana (localhost, misma build) | PASS: anfitrión en Success a los 23,1 s, 0 excepciones en los dos, 16 líneas de diálogo en cada uno. En las cuatro corridas, el cantinero contestó 4 veces y reaccionó a la torre 1 vez |

Captura: `docs/capturas/sesion25/barman.jpg` (vista del tío desde el salón y primer plano).

## Sesión 25 · la calle de noche y el motor de la camioneta · rama `claude/s25-calle`

Sobre `main` `aeedef5` (PR #50 fusionado).

- **Calle de noche** (`street_night`, bucle de 24 s). Ciudad lejana, ráfagas de viento y tres autos que pasan con el motor subiendo y bajando. Sonido sintetizado, original.
  - Afuera suena a 0,26.
  - Adentro baja a 0,06 detrás de un pasabajos de 1,1 kHz (la pared), como el bar visto desde la vereda.
  - Fundido de potencia constante en la vuelta.
- **Motor de la camioneta** (`van_idle`, bucle exacto de 2 s). Ralentí diésel de 26 explosiones por segundo, con un cilindro más flojo, retumbe y escape.
  - Es 3D: sale de debajo del capó, delante de la mampara de la cabina. Desde la puerta del bar se la oye antes de verla y orienta hacia dónde ir.
  - Al cerrar las puertas, el chofer acelera un momento (tono +55 %, 2,4 s).
  - El golpeteo va en la banda de 0,9 a 3 kHz, para que se oiga también en parlantes chicos (con solo el bombo grave no se oía).
  - El ruido del escape se calcula de más y se funde con el principio, para que el bucle no salte.
- **Alcance.** Solo presentación, igual en todos los pares. `-ueNoStreet` apaga las dos cosas; `AudioPreview` exporta `calle_noche.wav` y `motor_camioneta.wav`.
- **Guía del jugador** (`docs/COMO_PROBAR.md`, que la build copia como `LEEME.txt`): un consejo sobre el sonido (avisos de golpe, motor, pasos por piso, balbuceo). También pide anotar si algún sonido ayuda o molesta.
- **Resumen.** «Qué se puede jugar» ya no dice «sin voz ni música».
- **Error de prueba corregido antes de subir.** La prueba de PlayMode usaba `Camera.main` para escuchar desde adentro y desde la vereda. En la tanda completa no había cámara principal en ese momento. Ahora la cámara de prueba se queda con la etiqueta (se la saca a cualquier otra que aparezca) y verifica que es la que escucha.

Medido:

| Sonido | Bandas de energía | Otros datos |
| --- | --- | --- |
| Calle | 20–80 Hz 24 %, 80–250 Hz 16 %, 250 Hz–1 kHz 17 %, 1–3 kHz 15 %, más de 3 kHz 17 % | La envolvente sube de 0,06 a 0,23 con cada auto |
| Motor | 80–250 Hz 52 %, 250 Hz–1 kHz 15 % | Autocorrelación a 1/26 s de 0,46 |

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 91/92 (1 omitida), con `StreetSoundTests`: autos que pasan, costura sin bajón ni clic, 26 Hz y medios audibles |
| PlayMode completo | 349/361 con 1 FAIL: la prueba nueva, por `Camera.main` (arriba). Corregida; `StrappedUncleTests_Lab` + `StreetPlayTests` PASS 13/13 |
| Materiales tras PlayMode | 0 reescritos (el arreglo de la rama de materiales se sostiene) |
| Bot sin gráficos (build `UncleExtraction_S25S`) | PASS: arrastre 25,1 s y carrito 30,9 s, sin excepciones |
| Red en dos procesos sin ventana (localhost, misma build) | PASS: anfitrión en Success a los 18,1 s, 0 excepciones en los dos, 10 líneas de diálogo en cada uno |

## Sesión 25 · PlayMode ya no reescribe materiales · rama `claude/s25-materiales`

Sobre `main` `42c7e18` (PR #49 fusionado).

- **Causa de raíz.** Hasta ahora, cada corrida de PlayMode que cargaba el bar reescribía 54 `.mat` y les quitaba `_EMISSION`, y había que restaurarlos a mano.
  - URP 17 valida los materiales Lit al dibujarlos o cargarlos en el editor (`BaseShaderGUI.SetMaterialKeywords`) y deja `_EMISSION` solo si las banderas de iluminación global incluyen `RealtimeEmissive` o `BakedEmissive`.
  - Los generadores ponían `None` para que nada se horneara, así que la validación les borraba la emisión a carteles, neones, ventanas, botellas y faroles.
  - Además, la validación canonizaba el resto: etiqueta `RenderType`, mezcla premultiplicada y pases de sombra y profundidad apagados en los transparentes, y `_MainTex` igual a `_BaseMap`.

  Es la misma causa que en la sesión 17 llevó a no copiar `Uncle_Shirt.mat`.
- **Arreglo.**
  - Los emisivos usan `RealtimeEmissive`. Las escenas no tienen GI en tiempo real ni mapas horneados, así que la luz no cambia.
  - `MaterialHygiene` (editor nuevo) pasa la validación de URP al generar, y el archivo ya queda como lo dejaría el editor. Lo llaman `BarShell.UpdateScene`, `PhysicsLabBuilder.Build` y `RouteS21Setup`; también existe como menú y como `-executeMethod …MaterialHygiene.NormalizeFromCommandLine`.
  - La intención de emitir se lee del archivo guardado, porque en memoria ya puede faltar. Así se normalizaron 82 materiales; los 42 que emitían siguen emitiendo.
- **Manchas sin brillo.** Las tres manchas (`Shell_Damp`, `Shell_Grime` y `Shell_Van_Dirt`) quedan con mezcla alfa común. Con «conservar especular» URP sumaría reflejos en todo el quad, también donde la mancha es transparente. En el archivo anterior tenían premultiplicación y mezcla `SrcAlpha` a la vez (se veían un poco más tenues que lo diseñado).
- **Vidrios.** El vidrio (puerta, vasos, estante) conserva su reflejo con mezcla premultiplicada. Vasos y estante ya no proyectan sombra opaca.
- **Pruebas frágiles mías corregidas** (aparecieron al correr clases sueltas):
  - `CameraFeelTests` medía el tirón en el segundo cuadro, que ya había decaído si ese cuadro duraba 0,33 s (falló con 0,37 contra 0,5).
  - `FootstepsTests` podía contar menos pasos con cuadros largos.

  Las dos usan ahora `Time.captureDeltaTime = 1/60` y esperan en tiempo de juego. Las condiciones no cambiaron.

| Comprobación | Resultado |
| --- | --- |
| `MaterialHygieneTests` (EditMode, nueva) | FAIL con los materiales anteriores («Amb_Beer.mat: emite pero sus banderas de GI son 0»); PASS con los normalizados. Revisa más de 50 materiales y más de 20 emisivos: la emisión cargada es igual a la guardada y la validación de URP no cambia nada |
| EditMode completo | PASS 89/90 (1 omitida) |
| PlayMode completo (antes del ajuste de manchas y pruebas) | PASS 349/360 (11 omitidas), sin fallas, y **0 materiales reescritos** (antes, 54) |
| PlayMode de las clases de la sesión 25 + `AttackSignalTests`, juntas | PASS 105/105, 0 materiales reescritos |
| Regenerar el bar (`BarShell.UpdateScene`) | Sin cambios de materiales; la escena regenerada se descartó (sin cambios buscados) |
| Bot sin gráficos (build `UncleExtraction_S25M`) | PASS: arrastre 22,1 s y carrito 41,3 s |
| Red en dos procesos sin ventana (localhost) | PASS: anfitrión e invitado Success a los 17,0 s, 0 excepciones |
| Comparación visual (recorrido de 16 vistas, build anterior S25B contra S25M2) | Hecha: las capturas funcionan aunque la sesión esté bloqueada. Ver abajo |

**Lo que mostró la comparación.** Las builds anteriores **ya salían sin esa emisión**: la build también carga y valida los materiales en el editor. Ventanas, faroles, lamparitas, rocola y tiras LED estaban apagados en el juego desde que se generaron. Con el arreglo se encienden:

- la ventana cálida de la vereda;
- las lamparitas del techo y del colgante;
- la rocola con sus tubos;
- la tira del escenario de karaoke;
- los faroles junto a la puerta.

Algunas intensidades se habían elegido sin verlas nunca en una build, así que se ajustaron en el generador y en el material:

| Material | Antes | Ahora | Motivo |
| --- | --- | --- | --- |
| Neón rosa del cartel | 6 | 2,2 | Con 6 salía blanco |
| Neón rojo | 5 | 2 | Con 5 salía blanco |
| Rocola | 3,2 | 1,5 | Era un bloque plano |
| Botellas | 0,35 | 0,12 | Parecían pintadas, no vidrio |
| Botella transparente | 0,2 | 0,07 | Ídem |

Comparación de tres columnas (anterior, sin ajuste, ajustada): `docs/capturas/sesion25/emision_restaurada_cartel.jpg` y `emision_restaurada_salon.jpg`.

## Sesión 25 · el tío balbucea cuando habla · rama `claude/s25-balbuceo`

Sobre `main` `5e28254` (PR #48 fusionado).

- **`UncleBabble`** (solo presentación y local). Las líneas del tío eran solo subtítulos: el catálogo no tiene voz grabada (`NOT_RECORDED`) y la voz final necesita un actor. Ahora, cuando dice algo, balbucea desde la cabeza, en 3D: un murmullo de borracho que no forma palabras.
  - **Síntesis por formantes:** pulso de garganta Rosenberg y cuatro resonadores en cascada (Klatt) que se deslizan entre cinco vocales.
  - **El tono** es grave, baja a lo largo de la frase, tiene acentos y se bambolea; hay vocales estiradas, algún hipo y algunas consonantes de ruido.
  - **Duración:** depende del largo del texto (de 3 a 12 sílabas). Cada línea suena siempre igual, porque la semilla sale del id.
  - **Preparación de un ataque:** baja a 0,4 (de 0,6) para no tapar el aviso.
  - **Otros personajes:** las líneas del cantinero no se balbucean.

  Medido sobre cinco líneas: 91 % de la energía por debajo de 1 kHz y 6,7 % entre 1 y 3 kHz (voz apagada, sin siseo). `-ueNoBabble` lo apaga; `AudioPreview` exporta `balbuceo_tio.wav`.
- **Error de prueba encontrado y corregido.** La prueba de PlayMode tomaba el tío y el diálogo de la escena anterior: `SceneManager.LoadScene` surte efecto en el cuadro siguiente. Falló en la tanda completa (por la escena que dejaba la clase anterior) y pasó sola. Ahora espera un cuadro y comprueba que el tío es de la escena activa. Se reprodujo con `AttackSignalTests` + `BabblePlayTests`: falla antes de corregir y pasa después (103/103).

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 88/89 (1 omitida), con `BabbleTests`: voz silábica (cruces por cero, cortes entre sílabas), largo según el texto, determinista y distinta por línea |
| PlayMode completo | 348/360 con 1 FAIL: la prueba nueva, por el error de arriba. Corregida; `AttackSignalTests` + `BabblePlayTests` PASS 103/103 |
| Bot sin gráficos (build `UncleExtraction_S25B`) | PASS: arrastre 29,2 s y carrito 40,3 s, sin excepciones; 16 líneas de diálogo por ronda |
| Red en dos procesos sin ventana (localhost, misma build) | PASS: anfitrión e invitado en Success a los 17,1 s, convergencia 0,00 s, 0 excepciones en ambos (pasos, balbuceo y cámara activos en el invitado) |
| Materiales tras PlayMode | 54 reescritos; restaurados |

## Sesión 25 · pasos y arrastre · rama `claude/s25-pasos`

Sobre `main` `7c53517` (PR #47 fusionado).

- **`Footsteps`** (solo presentación y local en cada par). Antes nadie hacía ruido al caminar. Ahora:
  - cada jugador y el tío pisan según el piso: baldosa en el bar (taco seco), vereda (arenilla) o la caja de la camioneta (madera hueca);
  - hay tres variantes por piso, con tono al azar;
  - el tío pisa más grave, más fuerte y con pasos más cortos;
  - el jugador propio se oye más bajo y, agachado, todavía más bajo;
  - al tío tirado y arrastrado se le oye un raspado en bucle, con volumen y tono según la velocidad. En el carrito no raspa.

  Cuentan la distancia recorrida por la posición que ya se ve (replicada); no agregan nada a la red. Cada personaje tiene su propia fuente, así que los pasos no le roban la fuente a un aviso de ataque. `-ueNoSteps` los apaga.
- Sintetizados en `SfxSynth` (`step_tile|street|van_0..2`, `drag_scrape`). Se escuchan juntos en `.local-setup/audio/pasos_y_arrastre.wav` (exportación de audio). Medido: cada paso tiene entre 25 y 35 % de energía por encima de 500 Hz (se oye en parlantes chicos); el raspado concentra el 55 % entre 500 Hz y 2 kHz (roce, no siseo).

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 87/88 (1 omitida); `Sfx_AllClipsAudible` cubre los 10 sonidos nuevos |
| PlayMode completo (con `FootstepsTests`) | PASS 348/359 (11 omitidas), sin fallas. La prueba nueva controla que el jugador local y el tío tienen pasos y que el tío pisa más pesado. También clasifica el piso (salón, vereda, caja de la camioneta) y comprueba que caminar 6 m da entre 4 y 12 pasos, que sin caminar no hay pasos y que arrastrado raspa y no pisa |
| Bot sin gráficos (build `UncleExtraction_S25P`) | PASS: arrastre 21,0 s y carrito 47,1 s, sin excepciones |
| Materiales tras PlayMode | 54 reescritos; restaurados |

## Sesión 25 · los golpes se sienten en la vista · rama `claude/s25-camara`

Sobre `main` `b42e545` (PR #46 fusionado).

- **`CameraFeel`** (solo en el jugador propio y solo presentación). Antes, un cachetazo o una patada del tío solo cambiaban el estado: la vista quedaba igual. Ahora:
  - al trastabillar, la vista da un tirón corto que la aleja del tío;
  - al caer, el tirón es más fuerte, con sacudida;
  - un velo rojizo en los bordes se apaga en medio segundo;
  - hay sacudidas chicas si el tío cae a menos de 4 m o si se cierra la camioneta a menos de 7 m.

  Rota la cámara (hija del pivote) y vuelve sola; la física y la red no cambian. La mira se corre ~3° durante 0,2 s al trastabillar; al caer, hasta ~7°, pero caído no se puede agarrar.
- **Opciones:** con «Reducir movimiento» no se sacude y queda solo el velo. `-ueNoCamFeel` lo apaga todo.

| Comprobación | Resultado |
| --- | --- |
| EditMode | PASS 87/88 (1 omitida), sin fallas |
| PlayMode completo (con `CameraFeelTests`) | PASS 347/358 (11 omitidas), sin fallas. La prueba nueva controla que el golpe mueve la vista más de 0,5° y enciende el velo, que todo vuelve a cero en 2 s y que con «Reducir movimiento» la vista no se mueve pero el velo sigue |
| Bot sin gráficos (build `UncleExtraction_S25C`) | PASS: arrastre 20,5 s y carrito 63,7 s, sin excepciones |
| Materiales tras PlayMode | 54 reescritos otra vez; restaurados con `git checkout` |

## Sesión 25 · la rocola suena y el bar murmura · rama `claude/s25-audio`

Sobre `main` `6f7f740` (PR #45 fusionado).

- **Rocola** (`JukeboxSynth.cs`): un tema propio, una cumbia lenta en la menor a 92 negras por minuto. Son 16 compases (~42 s) en bucle sin costura:
  - bajo de cumbia;
  - piano eléctrico a contratiempo;
  - güiro, bombo y aro;
  - acordeón en la segunda mitad.

  Pasa por un «parlante viejo» (filtros y saturación suave). Se calcula en otro hilo una sola vez por proceso y suena desde el aparato, en 3D. En la vereda o en la camioneta se oye apagada, como detrás de la pared. `-ueNoJukebox` la apaga.
- **Ambiente** (`SfxSynth` «ambience»): era un bucle de 8 s con un bajón audible en cada vuelta. Ahora son 16 s sin costura, con seis voces en la banda de la voz (con sílabas y pausas), fondo grave y vasos sueltos. Afuera se oye apagado y más bajo.
- **Mezcla revisada por análisis** (no se pudo escuchar):
  - en la primera versión, el 87 % de la energía de la rocola estaba por debajo de 250 Hz y en una notebook casi no se oiría; ahora el bajo suena por sus armónicos y el acordeón domina su mitad;
  - el ambiente tenía 24 % de siseo por encima de 3 kHz y ahora tiene 1 %.
- **`AudioPreview`** (menú o `-executeMethod ...AudioPreview.ExportFromCommandLine`): exporta `rocola.wav` y `ambiente_bar.wav` a `.local-setup/audio` para escucharlos.

| Comprobación | Resultado |
| --- | --- |
| EditMode (`JukeboxTests` incluidas) | PASS 87/88 (1 omitida), sin fallas. La primera versión de la prueba del ambiente era frágil (una ventana de 0,1 s contra la media) y destapó un defecto real: el fundido lineal bajaba a 2/3 en el empalme. Ahora el fundido es de potencia constante y la prueba controla que la vuelta no se apague, que no haya chasquido y que el tramo fundido conserve la potencia |
| PlayMode completo (antes del arreglo del fundido) | 345/357, 1 falla: `Karaoke_StartsAcrossTheRoom...`. El bot quedó atrapado dentro de la camioneta, detrás del tío, tras su tercera caída. Corrida sola: PASS (gana en 24,5 s). Intermitente: el audio no toca la física |
| PlayMode `JukeboxPlayTests` + karaoke | PASS 2/2: la rocola suena en bucle desde el aparato en (-2,60; 0,84; 9,66) |
| Bot sin gráficos (build `UncleExtraction_S25A`) | PASS: arrastre 21,0 s y carrito 41,8 s, sin excepciones. La rocola arranca en las dos |
| Costo | La rocola tarda ~1,3 s en calcularse, en otro hilo y una sola vez por proceso (~7 MB). El ambiente, ~19 ms, una vez |

**Materiales y PlayMode:** resuelto en la rama `claude/s25-materiales` (más arriba).

## Sesión 25 · la camioneta se cierra aunque el juego vaya lento · rama `claude/s25-cierre-lento`

Sobre `main` `2c02055` (PR #44 fusionado).

- **Error:** con cuadros de más de 0,15 s no había forma de cerrar la camioneta (pasa en una PC justa, en un tirón largo o con la ventana frenada por Windows). Mantener E sumaba progreso, pero si el `Update` de `VanDoors` corría antes que las manos, veía «0,15 s sin E» entre dos cuadros y lo reiniciaba. El cierre nunca pasaba de ~33 %.
- **Cómo apareció:** el bot con ventana se trabó en 33 % con la sesión de Windows bloqueada (~4 fps). Pasó lo mismo con la build anterior.
- **Arreglo:** `VanDoors.HoldLapsed` exige 0,15 s **y** un cuadro entero sin E. A muchos cuadros por segundo se comporta igual que antes.
- **Pruebas:**
  - `VanHoldTests` (EditMode), sobre la regla;
  - `Van_HoldClose_Works_AtFourFramesPerSecond` (PlayMode, variantes normal y articulada), que mantiene E a 4 fps con `Time.captureDeltaTime`.

| Comprobación | Resultado |
| --- | --- |
| Prueba nueva con el código viejo | FAIL 2/2, como se esperaba («But was: Holding»: el cierre se corta antes de terminar) |
| Prueba nueva con el arreglo | PASS 2/2 |
| EditMode | PASS 85/86 (1 omitida), sin fallas |
| PlayMode `PhysicsLabPlayTests` (normal y articulada) | PASS 61/61 |
| Bot sin gráficos (build `UncleExtraction_S25H`) | PASS: arrastre 26,1 s y carrito 37,2 s |
| Bot con ventana y la sesión bloqueada (~4 fps), las mismas condiciones que antes fallaban | PASS: cierra y gana en 38,8 s (antes se trababa en 33 % hasta agotar el tiempo) |
| Materiales tras las pruebas | sin cambios (corrida filtrada) |

## Sesión 25 · luz, sombras, reflejos y cuadra de enfrente · rama `claude/s25-graficos`

Sobre `main` `3007673` (PR #43 fusionado). Stefano pidió subir la calidad gráfica sin miedo al costo («subí eso, no hay problema»). Detalle en [docs/ESTETICA_S25.md](docs/ESTETICA_S25.md) (quinta tanda).

- **Sombras** (`BarShell.Shadows`): antes, en el salón la gente y el tío flotaban. Ahora dan sombra:
  - la luz de presentación del tío;
  - el relleno del salón;
  - las cuatro colgantes, como focos hacia abajo;
  - el otro foco de la barra y el karaoke;
  - la luz de la caja de la camioneta.
- **Reflejos** (`BarShell.Reflections`): tres sondas en tiempo real, en el salón (con proyección de caja), la vereda y la camioneta.
- **Imagen:**
  - MSAA 4x;
  - SSAO con 12 muestras, lo que corrige las motas en la piel;
  - bloom de alta calidad;
  - dithering en la cámara;
  - FSR 1 en calidad Baja.
- **Cuadra de enfrente** (`BarShell.StreetBlock`): nombres en los carteles, cruz verde de la farmacia de turno, luz del kiosco, tanques y antenas, y cables que cruzan la calle.
- **Menú:** fondo nuevo con la luz actual.
- **Diagnóstico:** `-ueGfx "msaa=2;pointshadows=0;spotshadows=0;ssao=0"` en las builds de QA y `perf_bench.ps1 -Extra`.

| Comprobación (build `Builds/UncleExtraction_S25G`) | Resultado |
| --- | --- |
| Escena y build | PASS, 0 errores de C#; `CamTour` registra las tres sondas dibujadas (256, 128 y 128) |
| `perf_bench` RTX 3070 Ti, 1080p alta, sin VSync, 2 repeticiones | S25 → S25G: 319 → 200 fps (GPU 3,1 → 5,0 ms; CPU 1,95 → 2,7 ms). Medido antes de devolver la luz de la camioneta a puntual (una sombra de más) |
| Costo por pieza en la RTX (`-ueGfx`, salón) | sombras puntuales ~1 ms (eran 7; ahora quedan 2), SSAO alto ~1 ms, MSAA 4x y sombras de focos ~0 |
| `perf_bench` Iris Xe, 1080p alta | 52,6 → 36,3 fps. La Iris arranca en Baja por defecto |
| `perf_bench` Iris Xe, 1080p baja (la de por defecto en integradas) | 151 → 124 fps (FSR, sondas y geometría nueva) |
| EditMode | PASS 84/85 (1 omitida), sin fallas |
| PlayMode | PASS 343/354 (11 omitidas), sin fallas (28 min) |
| Bot sin gráficos (misma build) | PASS: arrastre 30,5 s y carrito 33,5 s, sin excepciones |
| Bot con ventana | BLOCKED: la sesión de Windows se bloqueó (`LogonUI`) y el juego quedó limitado a ~4 fps. La build anterior (S25) falla igual, así que no es esta rama. Expuso un error real: con cuadros de más de 0,15 s no se puede cerrar la camioneta (rama siguiente) |
| Capturas `CamTour` | salón, karaoke, barra, camioneta, vereda, cuadra y menú, sin excepciones (`docs/capturas/sesion25/luz_sombras_*.jpg`, `cuadra_enfrente.jpg`) |

**Ojo al correr PlayMode en el editor.** Al terminar la corrida, Unity vuelve a guardar ~45 materiales (`Art/Materials`, `RouteS21/Materials`) y les quita `_EMISSION`. Esos materiales no se subieron: se restauraron con `git checkout` y se volvió a correr `BarShell.UpdateScene`. Falta encontrar qué prueba los ensucia.

## Sesión 25 · camioneta por fuera y pruebas con la pantalla encendida · rama `claude/s25-camioneta`

Sobre `main` `653e34c` (PR #42 fusionado). `BarShell.VanBody` agrega a la camioneta:
- rotulado «FLETES / MUDANZAS · ACARREOS» en los dos costados;
- juntas y manija de la cabina, y espejos;
- luces de gálibo ámbar y rojas;
- guardabarros;
- patentes «TIO 0405»;
- tierra en la parte baja.

Todo va por fuera de la caja, sin colisiones ni sombras. Para reutilizar el texto pintado, `BarAmbience.Text`, `PaintedText` y `FontBold` pasan a ser `internal`. Detalle en [docs/ESTETICA_S25.md](docs/ESTETICA_S25.md).

| Comprobación (build `Builds/UncleExtraction_S25`, `653e34c` + esta rama) | Resultado |
| --- | --- |
| Escena (`BarShell.UpdateScene`) y build | PASS, 0 errores de C# |
| Bot solo **con ventana** 1280×720, pantalla encendida | PASS: arrastre 25,2 s y carrito 35,1 s, 0 saltos de cuadro, 0 excepciones. Confirma que el FAIL anterior era la pantalla apagada |
| `ui_audit` con la S25 (argumento directo; el script usa `Builds/UncleExtraction`) | 18 pantallas, 0 problemas en 1280×720 con texto al 100 % y en 1920×1080 al 150 %; con texto grande, los botones del menú no tapan a la tripulación |
| `perf_bench` RTX 3070 Ti, 1080p alta, 2 repeticiones | S24 → S25: sin VSync, 339 → 305 fps (GPU 2,9 → 3,2 ms); con VSync, 248 → 241 fps |
| `perf_bench` Iris Xe (`-Device 1`), 1080p alta, sin VSync | S24 → S25: 55,2 → 52,6 fps (GPU 17,3 → 18,2 ms, +5 %) |
| PlayMode completo (03:25–03:53 UTC) | PASS 343/354, 11 omitidas, 0 fallas |

**Hecho después:** las motas de la piel se corrigieron con el SSAO a 12 muestras (ver la sección de luz y sombras, más arriba).

## Sesión 25 · mangas propias en primera persona · rama `claude/s25-mangas`

Sobre `main` `407c90a` (PR #40 fusionado). Cada jugador ve en primera persona las mangas y la piel de su personaje, en lugar del azul marino para todos. El nombre del compañero baja a 1,98 m, sobre la cabeza del cuerpo visible. `CrewAvatarTests.LocalPlayer_OnlyCastsAShadow` ahora también comprueba el color de las mangas.

| Comprobación | Resultado |
| --- | --- |
| Compilación Runtime/Editor y build `Builds/UncleExtraction_S25` | PASS, 0 errores |
| Capturas en primera persona de los 4 aspectos (`-ueCrewLook 0..3`) | Revisado a ojo: azul, mostaza, bordó y verde |
| EditMode | PASS 84/85 |
| PlayMode completo (00:26–00:54 UTC) | PASS 343/354, 11 omitidas, 0 fallas; las 4 de `CrewAvatarTests` pasan, incluida la de mangas |
| Bot solo sin gráficos (build con estos cambios, `6882398` + mangas) | PASS: arrastre 25,6 s y carrito 44,2 s, 0 excepciones |

**Próxima acción:** los pendientes de la sesión 25, más abajo: bot con ventana, y `ui_audit` y `perf_bench` con la pantalla encendida. Las motas del SSAO en la piel ya se corrigieron con 12 muestras.

## Sesión 25 · arquitectura del bar, luz y cuerpos de la tripulación · rama `claude/s25-estetica`

Sobre `main` `a753067`. Detalle y capturas en [docs/ESTETICA_S25.md](docs/ESTETICA_S25.md) y `docs/capturas/sesion25/`.

- **Tripulación** (`CrewAvatar.cs`, `ToonMesh.cs`, nuevos): los compañeros dejan de ser manos flotantes. Hay cuatro personajes propios (Gorra, Rodete, Barba, Rulos), uno por jugador. Tienen paso, agachado, caída, esfuerzo, mirada, brazos que siguen las manos y expresiones. El cuerpo propio solo proyecta sombra. Son solo visuales: no agregan colisiones, cuerpos rígidos ni datos de red. `PlayerMotor`: en el cliente, el giro de los demás jugadores ahora sigue al transform replicado.
- **Arquitectura y luz** (`Editor/BarShell.cs`, nuevo; también desde el menú sobre la escena guardada, sin regenerar):
  - Techo de chapa estampada con vigas.
  - Friso verde con pilastras.
  - Conducto, caños y cajas a la vista.
  - Banco corrido de cuero y canillas.
  - Manchas de humedad.
  - Seis apliques.
  - Ambiente de tres tonos y corrección de color más suave.
  - Una sola colisión nueva: `Banquette_Collision`, contra la pared izquierda y lejos de la puerta.

| Comprobación (build `Builds/UncleExtraction_S25`, Mono release) | Resultado |
| --- | --- |
| Escena (`BarShell.UpdateScene`) y build | PASS, 0 errores de C# |
| EditMode completo | PASS 84/85, 1 omitida, 0 fallas |
| PlayMode completo (batch con gráficos, 20:20–20:48 UTC) | PASS 341/348, 7 omitidas, 0 fallas; incluye las 4 nuevas de `CrewAvatarTests` |
| Bot solo `drag`/`cart`, ventana 1280×720 | FAIL de entorno: la S25 y también la S24 de referencia se congelan o quedan en `van.hold_close`. Sin ventana en primer plano: pantalla bloqueada o apagada, el dibujado se traba (saltos de 0,33 s) |
| Bot solo sin gráficos (`-batchmode -nographics`), localhost puerto 7795 | PASS 4/4 en S25 (arrastre 22,7 y 19,6 s; carrito 40,1 y 41,8 s); S24 de control, arrastre 30,4 s. 0 excepciones |
| Red en dos procesos sin gráficos (localhost, puerto 7796, anfitrión con bot `drag`) | PASS: Success en 24,8 s, convergencia 0,00 s. Cada proceso arma el cuerpo visible del otro (Gorra 53 piezas / Rodete 58) y solo la sombra del propio |
| **Segunda tanda** (camioneta vestida, fondo del menú, globos; rama con `main` `b4ab409` fusionado: #39 y #41) | |
| PlayMode completo antes de fusionar `main` | 340/348, 7 omitidas, 1 FAIL: `StuckRecoveryTests.Cart_CrookedInDoorway("lab_fail_m28")` en Bar_LastRound, la intermitencia que corrige el #39 |
| `StuckRecoveryTests` tras fusionar `main`, 3 veces | PASS 19/26 cada vez, 7 omitidas, 0 fallas |
| EditMode | PASS 84/85 |
| Bot solo sin gráficos, build `1760a39` | PASS: arrastre 22,1 s y carrito 31,3 s, 0 excepciones |
| Dos procesos sin gráficos (anfitrión con bot `cart`) | PASS: Success en 70,8 s, convergencia 0,00 s; cuerpos visibles cruzados |
| Capturas antes/después y vitrina de la tripulación | Revisado a ojo; corregidos brazos en jarra, entrepierna, ojos y colores de Rulos |
| `ui_audit`, `net_smoke` (usa `Builds/UncleExtraction`), `perf_bench`, ver a otro jugador caminando en pantalla, prueba humana | NOT_RUN: la pantalla estaba apagada o bloqueada |

**Próxima acción de esta rama:**
1. Con la pantalla encendida, correr `ui_audit` y el bot con ventana sobre la S25.
2. Mirar a un compañero caminando en una partida de dos ventanas.
3. Correr `perf_bench` (se suman 6 luces puntuales y unas 60 piezas por compañero).
4. ~~Definir qué hacer con las motas del SSAO en la piel.~~ Hecho: SSAO a 12 muestras.

## Sesión 24 · auditoría de código y pulido de ventanas · rama `claude/s24-auditoria`

Sobre `main` `14f15f3` (PR #36 fusionado).

**Auditoría** (12 600 líneas de juego, 126 archivos con editor y pruebas):

| Revisado | Hallazgo |
| --- | --- |
| RPC al anfitrión (intención, listo, nombre, marca, reintento) | Todas validan remitente o estado de ronda; la intención se sanea (no finitos, rangos, máscara de botones). Sin cambios |
| Excepciones, errores y NaN en registros | 0 en el último PlayMode y en 199 registros de red recientes |
| Suscripciones a eventos | Sin altas repetidas: las de `NetworkManager` se crean una vez con el administrador |
| Advertencias del compilador | 3 → 0 (campos sin uso en `LabAutopilot` y `NetSession`; `UiAudit.tag` ocultaba `Component.tag`) |
| Estado estático con «Enter Play Mode» sin recarga de dominio | En el editor, modo, código Relay y aviso de la sesión anterior seguían vigentes al volver a Play. Corregido con un reinicio de `NetSession` al entrar a Play; las builds no cambian |
| `GrabRegistry.ReleaseWhere` | Lista estática compartida: un oyente que soltara otros agarres rompía el recorrido. Hoy solo escucha el audio; endurecido igual |
| Trabajo por cuadro | Búsquedas y textos por cuadro acotados (uGUI no redibuja si el texto no cambia). Sin cambios |

**Interfaz:** en el menú, Opciones, el error y el teclado del código oscurecen el fondo; tarjetas de «Cómo jugar» con el texto bajo su título y franja ámbar; parte de resultados con resumen en negrita y horas de los momentos en ámbar (estilo en la vista: el texto probado de `RoundStats.Render` no cambia). Fondo con viñeta detrás de las ventanas modales (pausa, opciones, confirmación, resultados, sala, conexión) y apagado en la vista limpia de captura; sombra suave en todos los paneles; en la sala, nombres en negrita y estado en color (listo verde, pendiente ámbar), sin depender solo del color.

| Comprobación | Resultado |
| --- | --- |
| Build Windows Mono release `Builds/UncleExtraction_S24` | PASS, 0 errores, 0 advertencias de C# |
| `ui_audit` 720p con la build S23 (antes de los cambios) | 18 pantallas, 0 problemas |
| `ui_audit` 720p con la build S24 | 18 pantallas, 0 problemas; antes/después en `docs/capturas/sesion24/ventanas_antes_despues.jpg` (arriba antes) |
| EditMode completo (S24) | PASS 84/85, 1 omitida, 0 fallas |
| PlayMode completo (S24, batch) | PASS 331/338, 7 omitidas, 0 fallas (27 min). `Cart_CrookedInDoorway("lab_fail_m28")`, que fallaba de forma intermitente en `main` según otra sesión, pasó en las dos escenas (sale en 3,7 y 3,9 s). En `PhysicsLab.unity` la puerta, el carrito y el tío solo cambian de hash de red y de orden en el archivo entre `66b7e1c` y `main` |
| `ui_audit` 720p tras pulir menú y resultados | 18 pantallas, 0 problemas |
| Red, `ui_audit` completo (5 aspectos × 3 tamaños) | NOT_RUN: otra sesión verifica `main` y ocupa puertos y CPU; se corre al liberarse |

**Fuera de esta rama:** camisa del tío y baldosas, porque el PR #28 (abierto) cambia el modelo del tío, sus materiales y las texturas del piso.


## Sesión 23 · pasada estética · rama `claude/s23-estetica`

Sobre `66b7e1c`. Detalle, criterios y capturas antes/después en [docs/ESTETICA_S23.md](docs/ESTETICA_S23.md) y `docs/capturas/sesion23/`.

- **Ambientación** (`Editor/BarAmbience.cs`, nuevo; se arma desde `BarDressing.Apply`): ventanas a la calle con persianas, toldos y neón ABIERTO; sillas, rockola, perchero, planta, ventiladores; afiches, pizarrón del día, tele con fútbol, reloj a las 4:05, trofeos; restos del cumpleaños (guirnaldas, cartel «FELIZ CUMPLE, TÍO», globos, torta, gorros, serpentinas, papel picado); vajilla sobre barra y mesas (la mesa del vaso señuelo queda limpia); fachada y vereda con árbol, autos estacionados, bolsas, charcos, tanque y equipo de aire; haces de luz (`Haze.shader`) y polvo en suspensión. 519 piezas, 8 colisiones estáticas, 6 luces sin sombra. Movimiento ambiental local (`AmbientMotion`), respeta «reducir movimiento».
- **Tío**: corregido el sentido de las caras de `Tube` en `UncleHead.cs` (cejas, bigote, labio y peinado se veían huecos); pelo nuevo como casquete continuo (`HairShell`) con mechones y patillas.
- **Interfaz**: sombra en títulos grandes (`Ui.Label`) y logo del menú con eco ámbar y sombra de profundidad. Medidas sin cambios.
- **Sin cambios** en física, red, sockets, puertas, rampa, zona ni identificadores.

| Comprobación (build `Builds/UncleExtraction_S23`, Mono release) | Resultado |
| --- | --- |
| Regeneración de escenas y build | PASS, 0 errores |
| EditMode completo | 84 PASS, 0 FAIL, 1 omitida (85) |
| Ronda solo con autopiloto `drag` / `cart` (localhost, puerto 7795) | PASS / PASS: 34,1 s y 33,5 s, tío asegurado, puertas cerradas, 0 excepciones |
| PlayMode dirigido (cabeza, ruta, geometría, flujo, UI, puertas; 42 casos) | 41 PASS, 1 FAIL intermitente: `Bot_CartPlan_UncleAtTheDoor_StillUsesTheStrap(-1.2)` en PhysicsLab (sin correa en 90 s; escena sin ambientación nueva). Repetida sola: 6/6 PASS (22,8 s en ese caso). Registros `.local-setup/logs/unity/s23_playmode2` y `s23_playmode3` |
| Condición del equipo | Autopilotos y capturas con ventana: 15:56–15:58, antes del reposo con pantalla apagada (16:18:57, evento 506). Los dos PlayMode (16:26–16:40) corrieron en batch sin gráficos con el equipo en reposo; la intermitencia puede venir de ahí |
| Recorrido de cámara, menú y primeros planos del tío | Revisado a ojo (capturas) |
| Red multi-proceso, `ui_audit.ps1`, `perf_bench.ps1` en Iris Xe, prueba humana | NOT_RUN |

**Próxima acción de esta rama:** PlayMode completo; vigilar la intermitencia del bot de carrito con el tío adentro junto a la puerta en PhysicsLab; correr `ui_audit.ps1` y `perf_bench.ps1`; luego la camisa del tío (marcas de costura) y la escala de baldosas, coordinando con el PR #28 de Mateo.


## `main` final de la sesión 20 · `a793e8c`

`main` = `a793e8c936d166f36ef027c08858e9a08b6216b0`: PR #5 (mando para códigos Relay, Mateo), #6 (auditoría técnica), #7 (entorno) y #8 (cabeza del tío y menú). Stefano aprobó visualmente #7 y #8 tras probar la build S20.

**ZIP de jugadores:** `Builds/UncleExtraction_a793e8c_Windows_x64.zip` (51,1 MB), SHA-256 `f7b7d35e656eeba1c0864483cef2fe93bc1258446f7128ee7abd71f61a1fbc0a`. Copia extraída en `Builds/UncleExtraction_a793e8c_Jugar/`.

| Comprobación sobre `a793e8c` | Resultado |
| --- | --- |
| EditMode completo | 76 PASS, 1 omitida |
| PlayMode completo | 177 PASS, 1 omitida, assets sin cambios. Incluye: menú con mando virtual 5/5, entrada real y agarre 34/34, cabeza y expresiones 2/2, ataques 17/17, laboratorio y extracción 21/21 |
| Red localhost (20 escenarios, 2–4 procesos) | 20/20 PASS. `netsim` tardó 213,6 s (antes ~30 s): pasó, queda anotado |
| Red por la IP LAN de esta PC (10.0.0.30, una sola máquina) | extracción en 21,6 s, concordante, 0 excepciones. **No es LAN entre dos PC** |
| ZIP extraído | menú en 20 s sin excepciones; herramientas de QA aisladas; invitado de jugadores se conecta y entra a la sala |
| Ronda completa con el ejecutable de jugadores | requiere que una persona marque LISTO |
| PC sin Unity, LAN entre dos PC, Relay entre redes, mando físico, grupos nuevos | NOT_RUN |

**Pendiente del tío (UE-14):** cuerpo, torso y ropa con volumen, cuello, cinturón, calzado y manos, y deformación en las poses reales. La cabeza nueva ya está en `main`.


## Controles de mando · UE-10 y UE-11

Sobre `main` en `456a4fc`, la página de amigos tiene un teclado en pantalla para editar y confirmar el código Relay con el mando. El campo de texto sigue disponible para escribir y pegar. En resultados, A o B cierra la vista para captura y devuelve el foco a su botón.

Las dos regresiones de mando virtual están en `MenuNavigationTests`. **NOT_RUN** en este equipo, donde no se encontró el editor Unity 6000.3.28f1. Quedan pendientes las pruebas de mando físico, la unión por Relay y la revisión visual en español e inglés con texto al 150 %.

## Candidata integrada de Windows · 54b5246

Fuente de las builds de jugadores, QA y desarrollo `54b5246bc9e7f3d793ea6ec9faeb0a1c74840eef`. Unity **6000.3.28f1**, Windows x64 Mono, juego 0.17.0 y protocolo 2. El historial de este corte contiene el HUD del PR #1, el desenganche y el reinicio de agarre del PR #3 y los materiales del PR #2.

| Comprobación de este corte | Resultado |
| --- | --- |
| EditMode completo | **75 PASS**, 1 omitida. El proyecto ya está vinculado a Relay. |
| PlayMode completo | **173 PASS**, 1 omitida. La variante de cápsula central del laboratorio no tiene pie independiente. Los assets versionados quedaron intactos tras ambas tandas. |
| Copia extraída de jugadores | **PASS** de arranque, menú, Opciones y persistencia del perfil. Los argumentos de laboratorio, auditoría, cámara, rendimiento, sonda, autopiloto y capturas no activaron herramientas de QA. |
| Extracción desde la copia extraída | **PASS** en ronda estándar Normal de dos procesos. Abrí la sala e inicié la ronda en el ejecutable de jugadores. Un cliente de QA del mismo SHA hizo el recorrido por localhost. El anfitrión de jugadores registró el primer agarre, desenganche, tío dentro de la camioneta y cierre completo en **39,2 s**, con victoria en pantalla. |
| Auditoría de interfaz | **30/30 PASS** de disposición, 15 por idioma. Dos perfiles, cinco formatos de pantalla y texto al 100 %, 125 % y 150 %. En las capturas a 720p y 150 %, el aviso de Contextual se lee y el rótulo 3D de Detallado pierde contraste sobre la ropa iluminada. Las tarjetas de mano se leen. |
| Regresión localhost | **20/20 escenarios verificados** con las builds QA y desarrollo del mismo SHA. En la primera tanda hubo 18 PASS, un FAIL de compatibilidad y un BLOCKED de ingreso tardío. Las dos repeticiones de cada uno pasaron. En la disputa ambos apuntaron al cinturón y el anfitrión registró un titular y un rechazo `SocketBusy`. |
| Regresión ampliada localhost | **16/16 PASS**. Combinadas con la tanda base cubren 1–4 jugadores en tres dificultades. Se verificaron caída del anfitrión en 10,1 s, ocho victorias consecutivas en solitario y diez victorias concordantes en cada uno de cuatro procesos, sin excepciones. |
| Relay en una PC | **PASS** en dos procesos. Ambos terminaron con el tío asegurado y las puertas cerradas. Anfitrión 67,2 s e invitado 67,1 s. RTT 77–85 ms. |
| PC sin Unity, LAN y Relay entre equipos, mando físico y grupos nuevos | Pendientes de equipo o participantes. |

ZIP `UncleExtraction_Demo_54b5246_Windows_x64.zip`. SHA-256 `9167da7fa203beaa3dcbd216b4fbfe4b349c116bae35dfcf4a717b63f39f5bbe`. La copia extraída está en `UncleExtraction_Demo_54b5246_Jugar`. El ZIP anterior sigue disponible como referencia. XML, logs de builds, arranque y extracción en `.local-setup/qa/main_54b5246/`.

El registro de red conserva la tanda inicial en `localhost_all_first.csv`, las repeticiones en `localhost_rerun.csv` y la verificación por escenario en `localhost_20_verificados.csv`. Los archivos `localhost_qa.csv` y `relay_una_pc.csv` registran la tanda ampliada y Relay por separado. Los logs están en `red/`, `compat_first/` y `latejoin_first/`. Los CSV y capturas de interfaz están en `ui_es_UY/` y `ui_en/`.

- **Compatibilidad.** El cliente antiguo recibió el rechazo de versión, pero el script lo cerró antes de observar el regreso al menú. La espera ahora termina al observar el rechazo y el regreso o al vencer el límite. Dos repeticiones con los mismos binarios, en ambos sentidos, confirmaron los tres pasos.
- **Ingreso tardío.** El anfitrión rechazó correctamente al invitado y ganó en 21,6 s. En el cierre automático posterior hubo una excepción nativa `0xc0000005` en `UnityPlayer.dll`. La causa queda sin confirmar. Dos repeticiones de la misma prueba pasaron sin reproducir el cierre anómalo.

**Decisión de entrega.** Candidata apta para playtest. La aprobación para distribución queda pendiente de una ronda con input físico en una PC sin Unity, LAN, Relay entre redes independientes y dos grupos nuevos. La [prueba S18 de HUD](docs/PRUEBA_HUD_S18.md) orienta la comprobación con mando físico.

**Próxima prueba humana.** Abrí este ZIP en una PC de Windows sin Unity y completá una ronda estándar con input físico. Anotá el tiempo al primer agarre y cualquier ayuda necesaria. Después alterná los dos HUD desde pausa, comprobá español e inglés con texto al 150 % y probá un mando físico. Hacé una ronda de LAN por IP y otra por Relay en redes independientes con la segunda PC. [Guion de la candidata](docs/VOLVER_A_PROBAR_CANDIDATA.md)

Última actualización: 2026-11-19, integración de la candidata y sesión 19 (materiales del bar), sesión 18 (variante HUD y agarre), sesión 17 (correcciones de la auditoría, campana, desafío karaoke, demo `UncleExtraction_Demo_s17.zip`). Sesión 16 (malla del tío, materiales de barra/puerta/carrito, race). Sesión 15 (producción: manos, sonido, tío, camioneta, bar que reacciona, desafíos, parte de extracción, material de lanzamiento). Detalle de sesiones anteriores (sin reescribir, con todos los FAIL): `docs/HISTORIAL.md`.

## Sesión 19 · materiales del bar

**Rama de evaluación** `codex/s19-materiales-bar`, desde `main` en `863888b`. Madera barnizada y desgastada en el canto, baldosas con juntas y marcas de paso, revoque mate y roces alrededor de la manija y el marco. Los PNG originales y sus metadatos están versionados e integrados en Bar_LastRound.

**Verificación:** recorrido de arrastre desde la barra hasta asegurar la camioneta en 21,8 s, PlayMode dirigido 6/6 y comparación de escena con los colliders, cuerpos rígidos, bisagra y luces idénticos a la referencia. [Capturas comparables, origen y pasos de reproducción](docs/MATERIALES_BAR_S19.md).

**Integración con la candidata:** 42/42 en PlayMode sobre `9abd55e827e4c9996031b457328d5a5dd45b45b3`. Se comprobó la geometría del bar, el cambio de HUD en pausa, el desenganche y el ciclo de la guía. Unity no modificó archivos versionados. `tests_PlayMode_main_integracion_9abd55e.xml`.

## Desenganche de la baranda · revisión de la candidata

Stefano probó la copia local y reportó que costaba descubrir cómo desenganchar al tío. Cerca y con línea de visión hacia la mano o su punto de apoyo, ambos perfiles del HUD ahora indican hacia dónde mirar y qué tecla mantener. La acción alcanza hasta 2,1 m desde la cámara. El cono pasa de 30° a 46° y llega a 56° mientras se mantiene la tecla sobre el objetivo. La duración base sigue en 0,9 s.

- **FAIL antes del cambio.** Sin apuntar con precisión a la mano, el HUD quedaba vacío a pesar de estar cerca. `tests_PlayMode_demo_anchor_red_cleanport.xml`.
- **38 PASS en PlayMode** con `RealInputTests|InteractPriorityTests|GuideLifecycleTests`. La regresión comprueba los dos HUD, la tecla reasignada, el progreso al mantener, la cancelación al soltar y el desenganche con un leve movimiento de cámara. El caso previo comprueba que mirar claramente hacia otro lado cancela el progreso. `tests_PlayMode_demo_anchor_targeted.xml`.
- **Prueba humana.** Stefano confirmó que pudo resolver el desenganche. El desafío **Arranca en el karaoke** permite repetir ese paso desde el inicio. El recorrido completo de la ronda estándar sigue en el guion de prueba.

## Candidata de demo de Windows · corte del HUD

Rama `codex/demo-candidate` desde el `main` de GitHub `863888be7d82edf3307586197624858b28976178`. El PR #1 está fusionado con cabeza `82c28e123adde35455ba0a6d8064a75e6823c3c7`. Stefano confirmó que esa build del HUD funciona. El PR #3 se fusionó con cabeza `4565749348de4e9d410703145fae7014abbd22a2`. S19 se verificó en el PR #2 sobre `5a478cb21be923b07d19c8a96c774cb6c319a6d7` antes de integrar ambos cambios. Las ramas de selección, frenado y cámara siguen disponibles para comparaciones.

| Comprobación sobre el corte de `main` | Resultado original y reproducción |
| --- | --- |
| Intento pendiente en Alternar durante un reinicio | **FAIL.** Mirar hacia arriba sin candidato, pulsar la mano izquierda con Alternar, reiniciar mientras el intento sigue armado. `PendingToggle_IsCancelledByRoundRestartBeforeConfirmation` confirma que la intención de la ronda anterior seguía activa. XML y log `tests_PlayMode_demo_red_pending.*`. |
| Argumentos de auditoría en la build de jugadores | **FAIL.** Abrir jugadores `863888b` con `-ueUiAudit <carpeta>` ejecuta la auditoría, entra al bar y genera capturas. Registro `player_qa_argument_FAIL.log`. |

La candidata rearma ambas manos cuando cambia la identidad del jugador local o el número de ronda. Los argumentos de diagnóstico toman una lista vacía en jugadores. La prueba de arranque del ZIP incluye auditoría, recorrido de cámara, rendimiento, sonda, autopiloto y captura de menú. `VERSION.txt` incluye el SHA completo.

**SHA de jugadores, QA y desarrollo** `42dcfcd0d7b8861b89cdc374d9a1eee81a449bc5`, Unity **6000.3.28f1**, Windows x64 Mono. ZIP `UncleExtraction_Demo_42dcfcd_Windows_x64.zip`, SHA-256 `8ab1916922116067d4a2770aaa251e8d604beafb3f2bb65a5878160281612547`. El ZIP de s17 queda como referencia. [PR #3](https://github.com/Stefano936/uncle-extraction/pull/3)

| Verificación de la candidata | Estado |
| --- | --- |
| EditMode completo | **75 PASS, 1 omitida.** El caso sin proyecto Relay vinculado no aplica al proyecto configurado. |
| PlayMode completo | **172 PASS, 1 omitida.** El laboratorio de cápsula central no tiene un pie independiente. Assets versionados iguales antes y después de ambas tandas. |
| Copia extraída de jugadores | **PASS** de arranque, opciones, persistencia de HUD y exclusión de herramientas de QA. Entró al bar con ambos perfiles. Falta completar la extracción con input físico. |
| Extracción individual automática | **PASS** por arrastre, 26,9 s. Usó la build QA de este SHA. |
| Auditoría de UI | **30/30 PASS**, 15 por idioma. Cinco resoluciones o aspectos y texto al 100 %, 125 % y 150 %. La inspección visual encontró contraste bajo en el rótulo 3D de Detallado sobre ropa muy iluminada. |
| Localhost | **20/20 PASS**, con las rutas de ejecutable verificadas en los logs. `race` confirmó candidato `belt` en las dos vistas, un titular y un rechazo `SocketBusy` del otro jugador. El ciclo pasó 9/9 y las desconexiones liberaron agarres. |
| Matriz ampliada de localhost (UE-02) | **PASS** en las 12 combinaciones de 1–4 jugadores y tres dificultades. `hostkill` detectó la caída en **10,1 s**, con retorno al menú y sin excepciones. `long4` repitió **10 rondas ganadas y concordantes en los cuatro procesos**, sin excepciones. |
| QA complementaria de localhost | **5/5 PASS.** Ocho victorias consecutivas en solitario, sin excepciones ni crecimiento sostenido de memoria. Rendimiento medido con uno y cuatro procesos, y a 1920×1080 en Alta y Baja. En dos repeticiones de la disputa guiada, ambos jugadores llegaron al cinturón y el anfitrión registró un solo titular. En dos carreras naturales hubo como máximo un titular, sin rechazo por el cinturón. |
| Relay en una PC | **PASS** en dos procesos. Ambos registraron victoria con el tío asegurado y las puertas cerradas. Anfitrión 40,2 s, invitado 40,1 s. RTT 84–101 ms. |
| LAN y Relay entre equipos | **NOT_RUN.** Requieren una segunda PC. Para Relay entre redes, usar dos redes distintas y guardar los dos logs. |

**S19** `5a478cb` pasó la revisión técnica aparte. Comparé tres pares a 1600 × 900 en Baja con luces, posiciones y ángulos iguales. Veta, juntas y puerta se distinguen. Los roces alrededor de la manija se leen de cerca. Los 55 archivos de arte y `.meta` coinciden tras regenerar, junto con las referencias de 6 materiales y 9 mallas. La cámara, luces, colisiones, bisagra y posiciones de juego coinciden con `863888b`. La extracción con carrito pasó en ambos cortes. [PR #2](https://github.com/Stefano936/uncle-extraction/pull/2)

El script de localhost usaba `$exe` para elegir el binario de la sonda. En PowerShell ese nombre sobrescribía `$Exe` y los casos siguientes usaban desarrollo bajo la etiqueta QA. Se cambió la variable y la etiqueta de los escenarios con latencia. La primera tanda quedó archivada. Se repitieron y pasaron los siete casos afectados. El CSV consolidado local `localhost_20_escenarios_verificados.csv` identifica el binario usado y la carpeta del registro por escenario. El árbol de Unity sigue siendo el del SHA compilado.

La primera corrida de `long4` informó aprobado con diez victorias del anfitrión y una por invitado. El script ahora pasa la repetición a los cuatro procesos y compara sus resultados por ronda. Se preservó la primera corrida. Los logs corregidos confirman los intentos 1–10, cierre completo y tío asegurado en cada proceso. El cambio se limita al script de QA. Las dos corridas usaron la build QA `42dcfcd`.

**Próxima acción exacta:** abrir la build extraída en **Jugar solo → Iniciar extracción**, alternar los dos HUD desde pausa con input físico y completar el recorrido hasta la victoria. Guardar el log con el resultado. La candidata está lista para playtest dirigido. La distribución requiere ese recorrido, el humo en otra PC sin Unity, dos PC para LAN y Relay, y grupos nuevos. Usar [el guion de la candidata](docs/VOLVER_A_PROBAR_CANDIDATA.md). En Trello quedaron completas UE-00 y UE-04. UE-02 tiene resultado publicado y 3/4 comprobaciones. Los adjuntos de UE-01 y UE-02 están preparados en la evidencia local. [UE-02](https://trello.com/c/a7HoL8uf)

## Sesión 18 · variante de HUD y feedback de agarre

**Rama de evaluación** `codex/s18-hud-agarre`, desde `main` en `c21dce7`. Builds Windows Mono QA y desarrollo de `dc892ce`, editor **6000.3.28f1**, versión 0.17.0, protocolo 2.

- **Contextual** es la opción inicial. En reposo quedan la mira y el reloj de perfil bajo. La pista central usa el dispositivo y la asignación en uso, identifica al titular de un agarre ocupado y da prioridad a los avisos de peligro y las interacciones. **Detallado** mantiene las tarjetas, barras de tensión y rótulos en el mundo.
- La mano se cierra parcialmente al pedir agarre y cierra del todo con la confirmación. La tensión tiene gesto de muñeca y sonido. El registro autoritativo distingue soltada y pérdida en el anfitrión. El invitado usa la intención local y la caída replicada para elegir el sonido, con un roce neutro para las causas indeterminadas.

| Verificación propia de la sesión 18 | Código o build | Resultado |
| --- | --- | --- |
| Builds Windows Mono QA y desarrollo | `dc892ce` | **PASS**, 0 errores |
| Auditoría rápida de interfaz en español e inglés | `dc892ce` | **6/6 PASS por idioma**, 720p y 21:9, texto 100/125/150 %, ambos perfiles. Se corrigió el cruce inicial del aviso de ataque con el reloj. |
| `guesttoggle`, `guesttoggle_sim` y `race` en localhost | `dc892ce` | **3/3 PASS**. Las sondas del invitado dieron 9/9 cada una, con confirmación a 68 y 610 ms, respectivamente. En la disputa hubo un solo titular simultáneo del cinturón. |
| EditMode | `dc892ce` | **75 PASS**, 1 omitida |
| PlayMode dirigido a HUD, entrada real, guía y prioridades de interacción | `dc892ce` | **40/40 PASS**. Los archivos versionados de Unity quedaron iguales en ambas tandas. |
| Regresión PlayMode completa, primera pasada | antes de `728da9f` | **169 PASS, 1 omitida, 1 FAIL** en la comprobación nueva del panel de energía. La comprobación pasó tras consultar la visibilidad efectiva del panel. |

Registros locales en `.local-setup/logs/unity/`, `.local-setup/logs/net/` y `.local-setup/shots/s18_final_*/`. Unity se ejecutó con una ruta corta al checkout tras detectar el límite de longitud durante la importación inicial de URP.

El [guion A/B y las hipótesis de la sesión 18](docs/PRUEBA_HUD_S18.md) reúnen la validación humana y la entrega a Claude.

## Estado vigente

**Build para probar** (local, no versionada): `Builds/UncleExtraction/UncleExtraction.exe`, con `VERSION.txt` (commit, cambios sin commitear, fecha, tipo), `LEEME.txt` (cómo jugar, controles) y `PRUEBA_HUMANA.txt` (guion corto de prueba con planilla). `Builds/UncleExtraction_Dev/` es la de desarrollo (simulador de red). Build de referencia anterior: `2fc2d5d` (respaldo local en `Builds/UncleExtraction_Backup_2fc2d5d/`).

**Qué se puede jugar:** Bar_LastRound solo o en cooperativo de 2 a 4 (internet por Relay con código de sala; red local por IP). Tío articulado de 11 cuerpos con poses de ataque; bar de noche con techo, luces cálidas, neones y calle; camioneta con carrocería propia; carrito con modelo propio; tío con ropa, materiales y gorro de fiesta; vaso señuelo, ayuda para levantarse, extracción con puertas. Interfaz del kit (menú, sala, HUD, pausa, opciones, resultados, errores), EN/es_UY, controles reasignables, opciones guardadas, mando en menús y juego. Sonido sintetizado y original: subtítulos del tío con balbuceo (sin voz grabada), rocola con cumbia propia, murmullo del bar, pasos por piso, calle de noche y motor de la camioneta (sesión 25).

**Niveles de evidencia:** PM = PlayMode en el editor; EM = EditMode; AUTO = partida completa con entradas de jugador simuladas; NET = procesos de la build en **localhost**; VIS = auditoría y capturas reales de la build. Las pruebas humanas históricas tienen su propio [registro](docs/OBSERVACIONES_PRUEBAS.md).

### Sesión 17: correcciones de la auditoría, demo para compartir con resultados asociados

**Rama:** `s17-demo` (desde `s15-produccion`, auditada en `1ca19d7`; sin fusionar a `main`: lo decide Stefano). **Versión 0.17.0, protocolo de red 2** (una sola fuente: `GameVersion`; se ve en el menú, `VERSION.txt`, registros y admisión). La prueba humana anterior del dueño (demo s15) sigue como entrada propia en `docs/OBSERVACIONES_PRUEBAS.md`.

**Demo para compartir:** `Builds/UncleExtraction_Demo_s17.zip` (38,8 MB), build **de jugadores** de `b44386d` (solo menú y bar; sin sondas, autopiloto, capturas, laboratorios ni atajos de diagnóstico; `-ueScene`/`-ueAutopilot` se ignoran). SHA-256 `57d883e47b03dba0dac57be5c0d34c2daf352d1554e4d0308a73cda94c51362f` (también en `UncleExtraction_Demo_s17.zip.sha256`). Incluye `VERSION.txt`, `LEEME.txt`, `PRUEBA_HUMANA.txt` y `VOLVER_A_PROBAR.txt`. Generada y verificada con `tools/windows/make_demo_zip.ps1`: descomprimida en otra carpeta, llega al menú en 20 s sin excepciones y con argumentos de QA se queda en el menú (PASS). Demo anterior conservada: `UncleExtraction_Demo_s16.zip` y `Builds/UncleExtraction_Ref_s16/`. Builds de QA y desarrollo: `1bc221d` (mismo código de juego que la demo; la diferencia es solo el bloque `UE_PLAYER_BUILD`).

**Correcciones (bloque 1)**
- **Sin carrito en rondas seguidas:** el modo se reaplica en cada ronda y en todos los pares (visual, colisión y asa apagados; el anfitrión lo guarda y lo teletransporta por red). Volver a Estándar devuelve un carrito con física, en su lugar.
- **Torre de vasos** ligada al número de ronda replicado: se rearma en todos, una caída por ronda, eventos viejos descartados.
- **Compatibilidad de versión:** el protocolo de NGO queda fijo y la admisión compara versión/protocolo; el que entra con otra versión ve «Las versiones del juego no coinciden… actualizá y volvé a intentar desde la sala» y vuelve al menú (antes NGO cortaba sin motivo).
- **Nombres** por capacidad UTF-8 real (29 bytes, caracteres completos; tildes, emoji, `|` y `=` se conservan); mensajes codificados con escape. **Parte** estructurado (JSON por RPC, tope en bytes, traducido en cada cliente, solo el de la ronda actual) con un momento destacado real.

**Bloques 2–4**
- **Disputa por un agarre:** `race` exige evidencia del anfitrión atada a un intento (dos jugadores distintos, SocketBusy del segundo mientras el primero lo tiene, candidato local, IA restaurada). Nuevo `race_natural`: juego normal (IA activa, sin reubicar, 80 ms ±15 simulados) con métricas aparte. El autopiloto restaura `brainEnabled` y entradas al terminar, cancelar o reiniciar.
- **Pruebas que modificaban el proyecto:** causa encontrada — URP le quitaba `_EMISSION` al asset de la camisa la primera vez que se dibujaba en el editor (ningún script lo tocaba; confirmado con una sonda por cuadro y procesos de editor nuevos). Los `.mat` del tío ya no llevan la palabra clave; `NpcPresentation` la activa en copias en ejecución. `tools/windows/run_tests.ps1` compara los archivos versionados antes y después y **falla** si cambian.
- **Tandas aisladas:** bloqueo atómico (mutex con nombre; una tanda cancelada se recupera; solo libera el dueño) con `guard_selftest.ps1`; `net_smoke` ya no cierra procesos ajenos y usa el siguiente puerto libre. Error de herramienta encontrado: una variable de `race_natural` pisaba los argumentos de ventana (PowerShell no distingue mayúsculas) y el escenario siguiente arrancaba mal; corregido.
- **Perfil:** materiales de `BarProps`/`Challenges` cacheados por nombre (antes uno nuevo por reconstrucción); `AttackTelegraph` rehace sus mallas solo si cambia la forma y reutiliza arreglos (antes dos mallas nuevas por cuadro). Medido con el banco de vistas fijas (no con el Profiler de Unity).
- **Primer minuto:** el rótulo del punto apuntado dice con qué botón agarrar y, si está ocupado, quién lo tiene; las ayudas siguen al dispositivo en uso (mando ↔ teclado en vivo).
- **Campana de última ronda (4.1):** E en la punta de la barra; el tío mira al barman 2 s; si está aferrado no se suelta solo pero soltarle la mano cuesta el 40 % (jugada de a dos). Espera 20 s, dos por ronda (la segunda rinde la mitad), sonido y línea en todos, momento en el parte.
- **Desafío «Arranca en el karaoke» (4.2):** el tío empieza aferrado a la baranda de la tarima, al otro lado del salón (su «casa» pasa a ser la tarima); Estándar lo devuelve a la barra. En red, «Repetir configuración» vuelve a la sala con el mismo grupo y el anfitrión elige el desafío.

**No hecho en esta sesión:** arte del bloque 5 (malla nueva del tío, cuatro poses, manos que se cierran, materiales y encuadres nuevos, fondo del menú, líneas grabadas), secuencia audiovisual completa del agarre (bloque 3) y remate en el cierre de la camioneta (4.3), clip con sonido (sin grabador instalado: necesita permiso para ffmpeg/OBS).

#### Verificación (sesión 17; cada resultado con su build)

| Prueba | Código / build | Resultado |
| --- | --- | --- |
| EditMode | `475d746` (código) | **74/74**, 1 ignorada |
| PlayMode completa (con control de assets) | `475d746` (código) | **168/168**, 1 omitida; **archivos versionados sin cambios**. `lab_fail_m28` PASS (sin límite de FPS) |
| `lab_fail_m28` (StuckRecoveryTests_Lab) a 30/60/120 FPS | `1bc221d` (código) | **PASS** las tres (6/6 + 1 omitida cada una), assets sin cambios |
| Sin carrito ×3 → Estándar y gana con carrito; torre ×2; campana; karaoke ×2 → Estándar y gana arrastrando | `475d746` (código) | **4/4** (karaoke: gana en 31,8 s; Estándar tras Sin carrito: 43,4 s) |
| Autoprueba del bloqueo | — | **PASS** (4 simultáneos: 1 dueño, 3 rechazados; cancelado recuperado) |
| Red en localhost (20 escenarios: los 17 + `cycle`, `compat`, `race_natural`) | build `032702b` | **20/20 PASS** (`cycle` 9/9; `compat` en los dos sentidos contra la demo s16; `race` con disputa atada) |
| `race` repetido | builds `032702b` | **5 PASS** válidos; 5 corridas inválidas por el error de herramienta (anfitrión sin registro), corregido y repetido 2/2 PASS |
| `race_natural` ×12 | build dev `032702b` | **12/12 PASS** (nunca dos a la vez); disputa real en 5/12, aproximaciones fallidas en 6/12, ganador en 11/12 |
| Sesión larga 4 jugadores × 10 rondas (`long4`) | build `032702b` | **PASS**: 10/10 victorias, 0 excepciones, memoria +1/0/0/0 MB |
| `long` (1 jugador, 8 rondas) / `perf4` | build `032702b` | **PASS** (+1 MB; 4 procesos en una PC: p99 11,1 ms cada uno) |
| Auditoría de interfaz ES y EN (5 aspectos × 100/125/150 %) | build `1bc221d` | **15/15** por idioma, 0 problemas |
| Banco de vistas fijas, Alta, 1920×1080 (×2) | `1bc221d` vs build S16 (`c7a05c7`+) | con vsync 123 fps, p99 11,1 ms (igual); sin vsync 175 vs 174 fps, p99 7,2–7,5 vs 7,4–7,9 ms |
| Banco, Baja, sin vsync / Baja con `-Device 1` | `1bc221d` vs `1ca19d7` | 180,0 vs 179,8 fps (p99 7,08 vs 7,14 ms) / 198,7 vs 198,1 fps; **el nombre de la GPU no se registró**: no consta que `-Device 1` haya sido la Iris Xe |
| Demo: ZIP, SHA-256, copia descomprimida | build de jugadores `b44386d` | **PASS** |
| Relay desde una PC / dos equipos / LAN / grupos nuevos / clip | — | **NOT_RUN** (otra PC, personas y permiso para grabador) |

Resultados: `.local-setup/logs/unity/tests_*_s17*.xml`, `.local-setup/logs/net/net_smoke_history.csv`, `.local-setup/logs/perf/bench_*_s17_*.csv`, `.local-setup/shots/ui_audit_s17_*/`.

**Para volver a probar:** `docs/VOLVER_A_PROBAR_S17.md`. **Prueba con dos grupos nuevos (preparada):** `docs/PRUEBA_GRUPOS_S17.md`.

### Sesión 16: prueba del dueño, pulido de materiales y malla, prueba `race`

**Prueba humana del dueño:** Stefano jugó la demo de la sesión 15 (`fd0bce5`) el 2026-11-18. **Los detalles por tarea quedan pendientes** de que los pase (`docs/OBSERVACIONES_PRUEBAS.md`).

**Qué cambia a la vista**
- **Tío:** la malla del kit se importa con normales calculadas (suavizado 60°): cabeza, nariz, panza, brazos y piernas se ven redondos; ropa, calzado y bordes siguen marcados (antes: todo facetado). Pasa por el mismo rig: agarres, poses, caídas, correa y extracción verificados en la regresión.
- **Materiales que se distinguen de cerca** (texturas propias generadas con mapas de normales): acero cepillado (carrito, herrajes de la puerta), pintura naranja gastada con desconchados y rayones (carrito), goma con grano (ruedas, empuñaduras), madera barnizada oscura (molduras, marco), además de la madera y la tela del kit.
- **Barra:** moldura barnizada en el canto, franja gastada donde se apoyan los codos y apoyapiés de bronce con soportes (sin colisión: no compite con la baranda que se agarra).
- **Puerta de salida:** marco de madera con cabezal; en la hoja, placa de empuje, placa de patada y bisagras de metal (se mueven con la hoja).
- Comparación: `docs/capturas/sesion16/antes_despues_y_primeros_planos.jpg` (vistas fijas de la sesión 15 contra la 16 y primeros planos con `tools/windows/closeup_shots.sh`).

**Prueba de red `race` (disputa por el mismo punto):** fallaba porque el tío se movía antes de la señal y uno de los dos terminaba apuntando a otro punto (no había disputa que medir). Ahora el tío queda quieto en el anfitrión durante la prueba, el anfitrión ubica a los dos jugadores frente al cinturón hasta la señal y el criterio es la evidencia del anfitrión: rechazo «SocketBusy» en el cinturón, nunca dos a la vez y un solo ganador. **5/5 PASS**, los dos apuntando al cinturón, y PASS en la regresión completa de `1ca19d7`.

#### Verificación (sesión 16)

| Prueba | Código / build | Resultado |
| --- | --- | --- |
| `race` ×5 | build de `race: host places both players…` | **5/5 PASS** (rechazos=1, ganadores=1, apuntaban 2/2) |
| EditMode | `1a5dd5a` (código) | **64/64**, 1 ignorada |
| PlayMode completa | `1a5dd5a` (código) | 162/165: 1 omitida; FAIL `lab_fail_m28` (conocido, solo sin límite de FPS) y FAIL `Hold_HandsIndependent…` → defecto de la prueba (los dos hombros a la misma altura cambiaban de orden y a veces elegía el que ya sostenía la otra mano); corregido en `1ca19d7`: RealInputTests **29/29** |
| Red en localhost (17 escenarios) | build `1ca19d7` | **16 PASS + `loaddrop` NOT_RUN** (el bot de carrito del invitado no llegó a cargar en 240 s); repetido ×2: **2/2 PASS**. `race` PASS |
| Primeros planos y vistas fijas | build `S16` | `docs/capturas/sesion16/` |

**Candidata: `1ca19d7`**, demo `Builds/UncleExtraction_Demo_s16.zip` (incluye `VOLVER_A_PROBAR.txt`). Referencia anterior: demo de la sesión 15 (`fd0bce5`).

**Observación de pruebas:** al ejecutar PlayMode, una prueba le quita a `Uncle_Shirt.mat` la palabra clave de emisión (el brillo de aviso); se restauró el archivo, la causa queda por revisar (solo editor).

**Para volver a probar (vos):** ver `docs/VOLVER_A_PROBAR_S16.md`.

### Sesión 15: producción — lo que se ve, se oye y se siente; rejugabilidad; material de lanzamiento

**Rama:** `s15-produccion` (sin fusionar a `main`). **Candidata: `fd0bce5`** (`Builds/UncleExtraction/VERSION.txt`, rama `s15-produccion`; código de juego igual a `9a2d7cb` salvo dos rótulos de interfaz); ZIP de demo `Builds/UncleExtraction_Demo_s15.zip`. **Referencia de la sesión 14 conservada:** `Builds/UncleExtraction_Ref_s14/` y `Builds/UncleExtraction_Ref_s14.zip` (`85998c0`). Comparativa: `docs/capturas/sesion15/antes_despues.jpg` (mismas vistas fijas con `tools/windows/compare_shots.sh`).

**Qué cambia al jugar**
- **Manos:** antebrazos mate que salen hacia las esquinas inferiores (antes: cilindros con tapas a la vista); cada clic aprieta y empuja la mano al instante con un roce de tela, antes de la confirmación del anfitrión.
- **Sonido (síntesis propia):** contacto del clic, resbalón (te lo arrancaron con el botón apretado) distinto de soltar, crujido de tela con tensión alta, ruedas del carrito según velocidad y golpes contra el marco, pestillo al cerrar, ambiente de bar, remate breve al ganar, vasos.
- **El tío reacciona a lo que pasa:** se da cuenta de que está en la camioneta, se levanta, le frenan un golpe, se rompen vasos (líneas nuevas DLG_101–109, con guion grabable en `docs/GUION_VOZ.md`).
- **Ropa y luz:** cuello abierto, bolsillo con costura, botones, ruedos, cinturón con hebilla; menos exposición y luces que lavaban la camisa; piel y camisa con tono propio.
- **Camioneta:** burletes, ventanillas, manijas y bisagras en las hojas; piso con nervaduras; luz que marca dónde acomodar al tío y huellas con luz en el lugar desde donde se cierra; menos brillo saturado.
- **Bar que reacciona:** torre de vasos junto a la salida; si el carrito, el tío o alguien pasa rápido, se cae, el barman reacciona y el tío se distrae 2,5 s (se suelta de la barra). Una vez por ronda.
- **Desafíos opcionales** (menú solo o sala, anunciados en el objetivo y en el parte): *Sin carrito* y *Ruta estrecha* (barricada de cajones con un solo paso de 1,2 m y marca amarilla en el piso). La ronda estándar sigue siendo la principal.
- **Parte de extracción:** tiempo, caídas, ataques del tío (y cuántos frenaron), momentos reales con su minuto (primer agarre, mano soltada, carrito, camioneta, cierre, torre) y destacados solo positivos; «Vista para captura» sin HUD.

**Error encontrado antes de entregar:** al agregar `-ueNoHud` (capturas de tienda) un comentario quedó en la misma línea que la creación del HUD: la candidata `ed7d493` **no mostraba el HUD**. Lo detectaron dos pruebas de interfaz; corregido en `04d5df4`. También: el aviso del desafío nunca aparecía (corregido) y la guía quedaba atrás cuando el jugador ya llevaba al tío (ahora salta a la camioneta).

**Carrito en la puerta (investigado):** en las tandas que fallaban, el jugador del autopiloto quedaba 200 s empujando la hoja entreabierta de la puerta de salida; una persona la empuja o la rodea. Era el autopiloto abandonando una situación recuperable, no un atasco del juego: se agregó destrabe genérico (si camina y no avanza en 2,5 s, se corre de costado). Fallo anterior registrado en el historial de la sesión 14.

#### Verificación (cada resultado con su build)

| Prueba | Código / build | Resultado |
| --- | --- | --- |
| EditMode | `2b36fd4` (código) | 64/64, 1 ignorada |
| PlayMode: desafíos, torre, parte, guía, entrada real | `2b36fd4` → `9fbdbe3` | Sin carrito: gana solo en 21,7 s; Ruta estrecha: gana solo en 40,4 s por el paso; torre: el carrito a 2,2 m/s la tira y el tío se distrae; se rearma al reiniciar; guía y entrada real verdes |
| PlayMode: intentos completos solo (laboratorio, articulado) + desafíos | `9fbdbe3` (código) | **12/12** (incluye los intentos con carrito del laboratorio articulado) |
| PlayMode completa | `9a2d7cb` (código) | **164/165, 0 FAIL**, 1 omitida (sobre `ed7d493` había dado 162/165: 2 FAIL de interfaz que destaparon el HUD faltante, ver abajo) |
| Red en localhost (17 escenarios, incluye 4 procesos y latencia simulada) | build `9fbdbe3` | **16/17 PASS**; `race` FAIL (rechazos=0). Repetido ×3: 1 PASS, 2 FAIL. Causa vista en el registro: el invitado tenía como candidato el antebrazo y no el cinturón, así que no hubo disputa simultánea que medir; la invariante (un solo ganador, nunca dos manos en el mismo punto) se cumplió en las 4 corridas. En las sesiones 13–14 había pasado 3/3: **abierto**, revisar la puntería del autopiloto en la carrera |
| Cuatro procesos reales con capturas | build `S15` previa | Sala con selector de desafío, agarres simultáneos, carrito, cierre de la camioneta (`.local-setup/clips/cuatro_*.png`) |
| Capturas comparables antes/después | builds `85998c0` y `S15` | `docs/capturas/sesion15/antes_despues.jpg` |
| Clips de juego real | build `S15` | 3 verticales + 2 horizontales (WebP) en `docs/lanzamiento/clips/` |
| Red en localhost (17 escenarios) | build `9a2d7cb` | **16/17 PASS**; `race` FAIL otra vez (rechazos=0): abierto |
| Auditoría de interfaz ES/EN | build `9a2d7cb` | 4/15 por idioma: rótulo de la sala «DIFICULTAD · Desafío: …» y botón «Vista para captura» recortados con texto 125–150 % → corregido |
| Auditoría de interfaz ES/EN (reauditoría) | build `fd0bce5` | **15/15 por idioma** |
| Partida completa de humo con la build final | build `fd0bce5` | Gana sola con el autopiloto, sin excepciones |
| Prueba humana del dueño | demo `fd0bce5` | **Hecha** (Stefano, 2026-11-18); detalles por tarea pendientes de que los pase (`docs/OBSERVACIONES_PRUEBAS.md`) |
| Relay desde una PC / dos equipos / grupos nuevos | — | **NOT_RUN** |

**Material de lanzamiento (borradores, sin publicar):** `docs/lanzamiento/` — referencia de mercado, textos de tienda ES/EN, cápsulas desde capturas reales, lista de tomas del tráiler, clips verticales, plan de pruebas sin instrucciones y de difusión.

### Pendientes reales (en orden)

0. **Terminaciones visuales que siguen pendientes:** la malla del tío es la del kit (facetada) con cejas y boca propias; camioneta, edificios y carteles son geometría simple; texturas sin mapas de rugosidad; banco a batería. **Nada de esto lo revisó todavía una persona.**

1. **Prueba con personas** (`docs/PRUEBA_HUMANA.md`): objetivo sin explicación, controles, ataques, carrito y atascos, camioneta, perder/reintentar, sala con amigos. Registrar en `docs/OBSERVACIONES_PRUEBAS.md`. No bloquea el desarrollo.
2. **Internet:** Relay ya funciona en una PC. Falta verificar dos equipos por Relay en la misma red y dos equipos en **redes distintas** (por ejemplo, uno con datos del celular), anotando el código, la región y si se nota la latencia.
3. **LAN real** con dos PC (conexión directa).
4. **Revisión humana de la interfaz:** legibilidad y jerarquía a 720p, 21:9 y texto al 150 % (la auditoría automática solo detecta textos fuera de pantalla, cortados o encimados). El código de sala con mando ya se escribe con el teclado en pantalla (`929f7a8`, `MenuNavigationTests`); falta que una persona lo pruebe.
5. **Audio de producción** (voz del tío, música, efectos grabados): necesita fuentes con licencia o actor; no bloquea la primera prueba con amigos.
6. Fallos intermitentes del autopiloto (ver abajo): revisar solo cuando cambie su código.
7. Steam e IL2CPP (bloqueados).

### Fallos intermitentes conocidos (se mantienen visibles)

- **Bot del modo carrito:** falló en 2 de 4 regresiones completas de la sesión 8 y 2 de 3 tandas completas en la sesión 14 (laboratorio articulado: el tío se suelta en la puerta, vuelve al banco y el bot no lo vuelve a buscar; aislado 4/4 PASS). Es el punto más inestable de las pruebas automáticas, no una regla del juego.
- **`StuckRecoveryTests_Lab lab_fail_m28`** (carrito −28° en el laboratorio) falla solo **sin límite de FPS** (~2000 fps en el editor por lotes); pasa a 30, 60 y 120 fps (`UE_TEST_FPS`). Prioridad baja; si fallara a 30/60/120 fps se trata como regresión.
- **`Uncle_Escapes_BackInsideThroughTheDoor` (articulado):** 1 de 3 corridas en la sesión 8 terminó con el tío en el umbral (z = −1,50 con la condición > −1,5) a los 15 s. En la sesión 9 pasó 6/6, pero con 11–13 s de un límite de 15 s; la prueba ahora registra la trayectoria.

## Bloqueado por cuentas, equipos o participantes

| Bloqueo | Paso mínimo |
| --- | --- |
| Internet entre equipos | Otra PC (idealmente en otra red): Jugar con amigos → Crear sala por internet en una; Unirse con código en la otra. Proyecto de Unity Cloud ya vinculado (`UnityProject`). |
| LAN | Otra PC en la misma red: `UncleExtraction.exe` → Jugar con amigos → Red local (IP) → Crear partida (aceptar el firewall) en una; Unirse por IP en la otra. |
| Prueba con personas | Jugar con `PRUEBA_HUMANA.txt`. No bloquea el desarrollo. |
| Steam | Cuenta de Steamworks, pago de Steam Direct y App ID. |
| IL2CPP | Visual Studio 2022 con «Desarrollo de juegos con C++». |

## Próxima acción exacta

1. **Vos (15 min):** jugar `Builds/UncleExtraction_Demo_s17.zip` con `VOLVER_A_PROBAR.txt` y contarme lo que viste (y, si podés, los detalles pendientes de tu prueba de la demo s15). Lo anoto en `docs/OBSERVACIONES_PRUEBAS.md` como prueba del dueño.
2. **Con otra PC y 2–4 personas:** `docs/PRUEBA_GRUPOS_S17.md` (grupo A: Relay entre dos PC; grupo B: 3–4 personas en redes distintas). Anotar localhost, LAN e internet por separado.
3. **Decidir** si fusionar `s17-demo` en `main` y si se puede instalar un grabador (ffmpeg u OBS) para el clip con sonido.
4. **Desarrollo siguiente (sin depender de nadie):** bloque 5 de arte (malla del tío con ojos/párpados/cuello, cuatro poses, manos que se cierran sobre cinturón/tela/baranda, materiales y cuatro encuadres fijos, fondo del menú), secuencia audiovisual completa del agarre y remate en el cierre de la camioneta.
