# Estado del proyecto

## Sesión 21 · tío de cuerpo completo y luz con volumen · fusionada en `main` (`52bc0f8`)

**Manos según la superficie (pedido de Stefano, 2026-11-29, UE-15):** [PR #21](https://github.com/Stefano936/uncle-extraction/pull/21) fusionado en `main` (`398149e`) con aprobación de Stefano.

**Poses por ataque (UE-15, 2026-11-30):** [PR #23](https://github.com/Stefano936/uncle-extraction/pull/23) fusionado en `main` (`c2d5f4e`) con aprobación de Stefano. A la pose de cada ataque se le suma el torso, la cabeza y la extremidad libre:
- manotazo: giro del torso y el otro brazo de contrapeso;
- empujón: se echa atrás y se tira adelante;
- patada: se inclina atrás y abre los brazos;
- sacudida: cabeza atrás.

Se espeja por lado, nunca mueve una extremidad que un jugador tiene sujeta y no cambia el golpe ni los tiempos. `-ueOldAttackPoses` vuelve a las poses anteriores para comparar; `-ueAttackTour carpeta` guarda las capturas ([antes/después](docs/capturas/sesion21/poses_ataque_antes_despues.jpg)).

Verificación:
- Suites: EditMode 76/77 y PlayMode 199/200 (las omitidas de siempre), con las pruebas nuevas `Silhouette_*`. `net_smoke all` localhost: 20/20 PASS.
- Bot: en la primera tanda NoCart falló 4/12. La A/B aislada e intercalada dio 1/10 con las poses nuevas y 1/10 con las viejas: ruido, no regresión.
- El empujón casi no se distingue en la imagen, y la pierna de la patada apenas sube, igual que antes (hallazgo).
- LAN, internet y una partida jugada por una persona: NOT_RUN.

**Mano propia a la vista (pedido de Stefano, 2026-11-29, UE-15):** [PR #22](https://github.com/Stefano936/uncle-extraction/pull/22) fusionado en `main` (`addd57b`) con aprobación de Stefano. Mientras agarra, la mano apunta desde el hombro y la manga se corre 7,5 cm atrás, así que se ven la muñeca y el dorso (`-ueOldHandView` para comparar). Pruebas de agarre 3/3. Suite: EditMode 76/77, PlayMode 186/188 (`Narrow` por tiempo). Bot A/B en la misma máquina: 45/50 la nueva frente a 46/50 la anterior, con fallos por tiempo en las dos. `net_smoke all` localhost: 19/20; `coop` falló con latencia de 1 s y en la repetición dio 3/3 PASS. LAN, internet y una partida jugada por una persona: NOT_RUN.
- `HandRig` da una forma de mano distinta según el punto agarrado:
  - cinturón: gancho;
  - ropa: puño con la tela;
  - brazo o pierna: rodea algo grueso;
  - asa, manija o silla: puño cerrado;
  - vaso: mano de costado.
- Es solo presentación. `-ueOldHands` vuelve a la mano única; `-ueGrabTour carpeta` captura cada agarre real ([antes/después](docs/capturas/sesion21/manos_antes_despues.jpg)).
- Desde los ojos del propio jugador, el puño de la manga tapa casi toda la mano. Que se vea mejor queda como siguiente paso.
- Verificación:
  - `HandGripTests` y las pruebas de agarre: 46/46 PASS.
  - Bot: 20/20.
  - Suite completa: `Narrow` falló una vez (intermitente).
  - `net_smoke -Scenario all` (localhost): **PASS 20/20** con builds QA y desarrollo de `70896da`, rtt 7–11 ms (repetición del 2026-11-29 11:46). La tanda anterior había dado BLOCKED por el entorno: latencia de hasta 1 s, y `main` también falló en ese momento. LAN e internet: NOT_RUN.
  - LAN, internet y revisión humana: NOT_RUN.

**Inclinación al caminar (pedido de Stefano, 2026-11-28, UE-15):** [PR #20](https://github.com/Stefano936/uncle-extraction/pull/20) fusionado en `main` (`f21eec9`) con aprobación de Stefano.
- Causa: la fricción de los pies (`NpcBody.Hover`) frenaba también su propia marcha y lo volcaba hacia adelante.
- Ahora la fricción descuenta solo la velocidad que ya va en la dirección de la marcha, sin pasar de la marcha deseada.
  - Frenado contra un obstáculo, la fricción no lo empuja.
  - `-ueOldLean` restaura la fricción anterior para comparar.
- Inclinación media al caminar: 17,3° → 7,6° ([antes/después](docs/capturas/sesion21/tio_inclinacion_antes_despues.jpg)).
- **Cambio de juego para decidir:** el escape articulado de la vereda a la puerta baja de 8,2 s a 4,2 s, porque ahora camina a la velocidad de diseño. El tío de cápsula y la resistencia al arrastrarlo no cambian.
- Verificación:
  - EditMode 76/77 y PlayMode 184/185 PASS (1 omitida en cada uno).
  - Bot ×6: 29/30 (con `-ueOldLean`: 28/30).
  - `net_smoke` coop/race/repeat/party4: PASS (localhost).
  - LAN, internet y revisión humana: NOT_RUN.

**Levantarse animado (pedido de Stefano, 2026-11-28, UE-15):** PR #19 fusionado en `main` (`49deb4d`) con aprobación de Stefano.
- `UncleGetUp`: del piso a agachado (0,7 s) y de agachado a de pie (0,6 s), en lugar de aparecer de pie de golpe.
  - Interpola los ángulos de las articulaciones y rearma la cadena desde la cadera; nada se hunde en el piso.
  - Durante la secuencia se mueve sin física en el anfitrión; los clientes lo ven por las partes replicadas.
  - Si lo agarran a mitad de camino, se corta y queda en el piso.
  - `-ueInstantGetUp` vuelve al comportamiento anterior; `-ueUncleFall s` sirve para capturas.
- Comparativa: [levantarse antes/después](docs/capturas/sesion21/tio_levantarse_antes_despues.jpg).
- `UncleGetUpTests`:
  - cadera 0,16 → 0,60 → 0,94 en 1,31 s; pieza más baja a 0,01 sobre el piso;
  - agarrarlo a mitad de camino corta la secuencia.
- Verificación sobre `b6f66d5` (localhost):

  | Comprobación | Resultado |
  | --- | --- |
  | PlayMode completo | 184 PASS, 0 FAIL |
  | Tanda del bot | 30/30 |
  | Red | 4/4 PASS |

**Movimiento del tío (pedido de Stefano, 2026-11-28, UE-15):** PR #18 fusionado en `main` (`0f70c02`) con aprobación de Stefano.
- `UncleMotion`: capa física aditiva sobre los objetivos de las articulaciones, en el anfitrión.
  - Paso según el desplazamiento real de la pelvis (antes se deslizaba con las piernas rectas).
  - Quieto: respiración, balanceo, cambio de apoyo y cabeza que sigue al jugador.
  - Agarrado y tirando: inclina el torso hacia donde tira. Cerca de caerse: abre los brazos.
  - Durante un ataque mandan las poses del ataque.
  - `-ueOldMotion` la apaga para comparar; `-ueUncleFrom x,z@s` sirve para capturas.
- Comparativa: [paso antes/después](docs/capturas/sesion21/tio_paso_antes_despues.jpg).
- Pruebas nuevas `UncleMotionTests` (3): sin pasos quieto, mirada ±45°, camina 8 m y llega, el ataque manda.
- Bot (UE-18): tres debilidades expuestas por el cambio (fachada ×2, carrito vacío en la camioneta), corregidas.

  | Tanda del bot | Resultado |
  | --- | --- |
  | Esta rama con `-ueOldMotion` | 30/30 |
  | Movimiento nuevo, sin arreglos del bot | 46/50 |
  | Movimiento nuevo, con arreglos | 39/40 (queda carrito atravesado contra la fachada) |

- Verificación:

  | Comprobación | SHA | Resultado |
  | --- | --- | --- |
  | PlayMode completo | `4ed258d` | 182 PASS, 0 FAIL |
  | EditMode | `4ed258d` | 76 PASS |
  | Red localhost | `3470f2e` | 4/4 PASS |

- Pendiente:
  - levantarse sigue siendo instantáneo;
  - camina inclinado ~30° (ya pasaba antes; corregirlo cambia el arrastre, a decidir);
  - revisión visual en partida por una persona.

**UE-18, resto (pedido de Stefano, 2026-11-24):** PR #17 fusionado en `main` (`8408847`); **UE-18 cerrada** en Trello con aprobación de Stefano.
- **Bot que ganaba sin correa** (Cart_Normal articulado, 2/25 en `main`): el carrito vacío quedaba lejos y el bot llevaba al tío a mano. Ahora vuelve a acercar el carrito.
- **C3:** con el tío ya adentro, el carrito cargado asomaba por la abertura. Ahora el bot lo empuja más adentro.
- **Bot por afuera de la camioneta:** el carrito terminó en la vereda y el bot caminaba al costado de la caja. Ahora vuelve detrás de la rampa.
- **`lab_fail_m28`:** no se reproduce (12/12 a ~2700 fps).
- **Escape por el umbral:** no se reproduce (12/12). Ahora registra su tiempo: cápsula 12,7 s de 15, articulado 9,5 s.
- Resultados en la rama:

  | Comprobación | Resultado |
  | --- | --- |
  | Tanda del bot (5 pruebas × 8) | 40/40 |
  | EditMode | 76 PASS |
  | PlayMode | 179 PASS, 0 FAIL |

- Sin cambios en el juego.

**UE-18, intermitencias del bot con el carrito (pedido de Stefano, 2026-11-24):** PR #16 fusionado en `main` (`a242d15`) con aprobación de Stefano.
- Diagnóstico con los registros del bot (`Cart_Normal`, `NoCart`, `Narrow`). Ninguno era un atasco físico del juego.
  - **A:** asa del carrito vacío en el marco de la puerta, con el jugador afuera; quedaba quieto 150–250 s.
  - **C1:** carrito vacío tapando la abertura de la camioneta.
  - **C2:** carrito cargado raspando la pared de la camioneta; el zigzag lo trababa más.
- Correcciones del bot como haría una persona:
  - A: ir al costado del asa del lado del carrito y volver a apuntar.
  - C1: empujar el carrito fuera de la abertura, soltarlo y cerrar.
  - C2: recentrar el carrito dentro de la camioneta.
- Registros: línea QUIETO, estado en el reporte periódico y registro del bot en `Narrow`/`NoCart`.
- `run_tests.ps1` ahora falla con errores de compilación. Antes Unity corría las pruebas con el código anterior y daba verde.
- Sin cambios en el juego.

  | Tanda (5 pruebas × 5 repeticiones) | Resultado |
  | --- | --- |
  | `main` `9cf7a28` | 22/25 |
  | Rama, dos tandas | 50/50 |
  | Rama, PlayMode completo | 179 PASS, 0 FAIL |

- Pendiente: el bot todavía puede arrastrar al tío sin carrito si el carrito quedó lejos (la prueba lo detecta). 50 corridas no prueban que la intermitencia desapareció.

**UE-18, pie en la camioneta (pedido de Stefano, 2026-11-24):** PR #15 fusionado en `main` (`9cf7a28`) con aprobación de Stefano.
- Diagnóstico: `Van_FootInDoorway` falla siempre desde la regeneración de escenas de la S21.
  - Al soltar el tobillo empujado, la rodilla floja del tío caído se vuelve a estirar y el pie regresa a la franja.
  - El plan B de la prueba tomaba el hombro opuesto a 1,61 m (alcance 1,4 m) y quedaba con una sola mano. 420 N no vencen el roce del tío acostado (~480 N): la pelvis se movía 5 cm.
- Cambio solo en la prueba: el plan B se para detrás de la cabeza, en el centro, y toma los dos hombros (1,29 m). Sin cambios en el juego ni en la condición final.
- Resultados:

  | Comprobación | Resultado |
  | --- | --- |
  | `Van_FootInDoorway` a 30/60/120 fps y 3 veces sin límite | 6/6 PASS (pelvis 26–29 cm más adentro, cierre en ~11 s) |
  | `StuckRecoveryTests` | 13 PASS, 1 omitida |

- Pendiente: ver en partida si el pie que vuelve a salir molesta a un jugador. En ese caso, revisar la rodilla floja dentro de la camioneta.

**`main` con todo S21 (#10, #11 resuelto, #13, #14), `52bc0f8`:**

| Comprobación | Resultado |
| --- | --- |
| Build QA | PASS |
| EditMode | 76 PASS, 1 omitida |
| PlayMode | 176 PASS, 3 FAIL, 1 omitida |
| Red localhost coop/race/repeat/party4 | 4/4 PASS |

Las 3 fallas de PlayMode: `Van_FootInDoorway`, que arregla #15, y `Narrow` y `Cart_Normal`, intermitencias del bot ya vistas en el A/B. El conflicto del #11 en `Finishing.cs` se resolvió con el mismo archivo del corte probado; `UnityProject/` en `main` es idéntico al corte `4edc725`.

**Fusión anterior en `main` (2026-11-24): #10, #13 y #14 sin conflicto; #11 después de resolver el conflicto con autorización de Stefano.**

**Fusión en `main` (pedido de Stefano, 2026-11-24: «mergeá todo lo que haya si no hay conflicto»):**
- Fusionados sin conflicto: #10 personaje (`8e7c9fa`), #13 muebles (`1a0477c`), #14 menú (`47d97cb`).
- **#11 render sin fusionar:** tras entrar #10 quedó en conflicto en `Editor/Finishing.cs`.
  - #10 agrega `UncleS21` y #11 agrega la manga del jugador en el mismo lugar.
  - La resolución (conservar ambas) ya está probada en `claude/s21-playtest`; falta que Stefano autorice resolverlo.
- `main` en `47d97cb` (sin #11):

  | Comprobación | Resultado |
  | --- | --- |
  | EditMode | 76 PASS, 1 omitida |
  | PlayMode | 178 PASS, 1 FAIL (`Van_FootInDoorway`, UE-18), 1 omitida |

  Sin build ni red sobre `main` todavía.

**Actualización (pedido de Stefano: «fondo del menú»):**
- PR #14 (`claude/s21-menu-pr`, sobre `main`; la imagen muestra lo de #10, #11 y #13, conviene fusionarlo después):
  - fondo nuevo con encuadre propio (`CamTour` vista `menu_s21`): el tío de frente desde atrás de la barra, en el tercio derecho, bajo SALIDA, con el carrito entre él y los botones;
  - el fondo recorta en lugar de estirarse (`AspectRatioFitter` EnvelopeParent); antes, a 21:9, el tío salía achatado;
  - velo en degradado (0,7 detrás de los botones, 0,15 sobre el tío);
  - `-ueCamViews` en `CamTour` para buscar encuadres sin recompilar; prueba PlayMode nueva del fondo.
- Corte integrado `4edc7258b568861e0e283c632d709c04430181d6` (personaje + render + entorno + muebles + menú).

  | Comprobación sobre `4edc725` | Resultado |
  | --- | --- |
  | Auditoría de interfaz es_UY (720p, 1080p, 21:9, 16:10, 4:3 × texto 100/125/150 %) | PASS 15/15, 0 problemas |
  | Auditoría de interfaz en (mismas variantes) | PASS 15/15, 0 problemas |
  | EditMode | 76 PASS, 1 omitida |
  | PlayMode | 177 PASS, 2 FAIL (`Van_FootInDoorway`, UE-18; `NoCart…`, intermitencia previa), 1 omitida |
  | Red localhost coop/race/repeat/party4 | 4/4 PASS |
  | ZIP desde copia recién extraída | PASS: menú sin excepciones; el invitado entra a la sala |
  | LAN entre dos PC, Relay, mando físico, lectura por una persona | NOT_RUN |

- ZIP `Builds/S21/UncleExtraction_4edc725_Windows_x64.zip` (53,6 MB), SHA-256 `13c8e7b04e594ed6993b9263ce5fd17a8a3e07f452f2a9a4fd37b84aed645cdc`.
- Capturas: [antes/después 16:9 y 21:9](docs/capturas/sesion21/menu_antes_despues.jpg) · [4:3](docs/capturas/sesion21/menu_4x3.jpg).

**Actualización anterior (pedido de Stefano: «fusionar el PR y seguir con los muebles del bar»):**
- PR #12 (entorno de la ruta) fusionado en `main` (`b6bc487`) con aprobación de Stefano.
- Muebles del bar modelados en Blender por script (`tools/art/blender/build_bar_s21.py`); PR #13 (`claude/s21-bar`, sobre `main`):
  - barra con frente de paneles, tapa de canto redondo, baranda de anclaje y apoyapiés de bronce, canillas, caja y vasos;
  - mueble del fondo con espejo, estantes de vidrio y botellas;
  - banquetas tapizadas y mesas torneadas;
  - tarima de karaoke con luz, micrófono y parlantes;
  - silla liviana y vaso señuelo (pinta con espuma).
- Solo capa visual, montada sobre las colisiones existentes; no se regeneran escenas. `-ueOldRoute` vuelve a todo lo anterior.
- Corte integrado `dc1d7bacb55ca2a3219e3dc4f6a9d4d945795623` (personaje + render + entorno + muebles).
- EditMode: 76 PASS, 1 omitida.
- PlayMode completo: 175 PASS, 3 FAIL, 1 omitida. `RouteDressingTests` (11 muebles, tamaños) da PASS.
  - `Van_FootInDoorway`: el ya conocido (UE-18).
  - `NoCart_StaysAway…` y `Cart_Normal` (Bar): el bot no termina la ronda con el carrito. A/B aislado:

    | Entorno | `NoCart` | `Cart_Normal` |
    | --- | --- | --- |
    | Nuevo | 2/3 | 3/3 |
    | Anterior (`-ueOldRoute`) | 1/3 | 3/3 |

    Son intermitencias que ya existían, no las causa el cambio.
- Red localhost coop/race/repeat/party4: 4/4 PASS.
- Rendimiento, Alta 1080p sin vsync (misma sesión):

  | Build | fps | GPU |
  | --- | --- | --- |
  | `a793e8c` (referencia) | 129,7 | 2,35 ms |
  | rama de muebles | 129,5 | 2,45 ms |
  | corte | 109 | 6,7 ms |

  Los muebles cuestan ~0,1 ms de GPU; la máquina rindió menos que en la tanda anterior.
- ZIP `Builds/S21/UncleExtraction_dc1d7ba_Windows_x64.zip` (53,7 MB), SHA-256 `5d283491c14d2a00e720db547dfaab0705bb67d8bc3d810703bb6f5798c47f14`.
  - Copia recién extraída: menú sin excepciones; QA aislado.
  - El invitado entra a la sala con los 11 muebles montados.
- Comparativas (`route_shots.ps1 -Set bar`): [antes/después](docs/capturas/sesion21/bar_antes_despues.jpg) · [barra de cerca](docs/capturas/sesion21/bar_zoom.jpg) · [calidad Baja](docs/capturas/sesion21/bar_baja.jpg).

**Actualización anterior (pedido de Stefano: «entorno de la ruta»):**
- Carrito, camioneta (carrocería, interior de carga y hojas traseras), puerta de salida y cuadra de enfrente, modelados en Blender por script (`tools/art/blender/build_route_s21.py`). PR #12 (`claude/s21-entorno`, sobre `main`).
- Solo capa visual (`RouteDressing`): se monta al cargar la escena, sin colliders ni objetos de red.
  - Colisiones, masas, sockets, piso, rampa, zona y bisagras sin cambios.
  - No se regeneran escenas (ver UE-18).
  - `-ueOldRoute` vuelve al entorno anterior.
- Corte integrado `50a9f33362089f1f820c4058d6ed5f24c1b8dcba` (personaje + render + entorno).
- EditMode: 76 PASS, 1 omitida.
- PlayMode completo: 177 PASS, 1 FAIL (`Van_FootInDoorway`, UE-18, el ya conocido), 1 omitida. La nueva `RouteDressingTests` da PASS.
  - En la rama sola, `Narrow` y `Cart_Normal` fallaron una vez. A/B aislado:

    | Entorno | `Narrow` | `Cart_Normal` |
    | --- | --- | --- |
    | Nuevo | 3/3 | 8/9 |
    | Anterior (`-ueOldRoute`) | 2/3 | 8/9 |

    Son intermitencias del bot, no las causa el cambio.
- Red localhost coop/race/repeat/party4: **4/4 PASS** (RTT 22 ms).
  - Dos tandas previas dieron 4/4 FAIL con RTT de 600–1200 ms y saltos de cuadro de 0,33 s: carga de la máquina en ese momento.
  - A/B del RTT en la misma build: 11–12 ms con y sin el entorno nuevo.
- Rendimiento, Alta 1080p sin vsync (banco de vistas del bar, misma sesión):

  | Build | fps | GPU |
  | --- | --- | --- |
  | `a793e8c` (referencia) | 161 | 1,70 ms |
  | entorno solo | 159 | 1,83 ms |
  | corte | 118 | 5,1 ms |

  El entorno cuesta ~0,1 ms de GPU; el resto del costo del corte es el tío S21 y la luz.
- ZIP `Builds/S21/UncleExtraction_50a9f33_Windows_x64.zip` (53,2 MB), SHA-256 `ce4c16dde15c3680ba5b28fc800f929ef3f200a3fb9fe3064036f5f60ba2b59f`.
  - Copia recién extraída: menú en 14 s sin excepciones; QA aislado.
  - El invitado (build de jugadores) entra a la sala con el entorno montado.
- Comparativas (mismas cámaras, `tools/windows/route_shots.ps1`): [antes/después](docs/capturas/sesion21/ruta_antes_despues.jpg) · [de cerca](docs/capturas/sesion21/ruta_zoom.jpg) · [calidad Baja](docs/capturas/sesion21/ruta_baja.jpg).
- Sin hacer todavía: vecinos pegados al bar y farol.

**Actualización anterior (pedido de Stefano: «después bajar los brazos»):**
- En reposo los brazos cuelgan bajos en lugar de la «A» del rig: brazo a ~18° de la vertical, antebrazo apenas adelante. Commit `0c1b97e` (PR #10).
- Es una pose física: el anfitrión fija el objetivo de las articulaciones. Se calcula al empezar en `UncleAttackPose`, sin regenerar escenas.
  - Las poses de ataque no cambian.
  - Aferrado a la barra el brazo queda libre; en el piso el cuerpo sigue flojo.
  - Los puntos de agarre del antebrazo se mueven con el brazo.
  - `-ueArmsA` vuelve a la «A» para comparar.
- Pesos de las manos corregidos. Las puntas de los dedos estaban pesadas a las piernas y se estiraban hacia el muslo al bajar el brazo. Control en Blender: 4584 vértices de manos y brazos, 0 fuera del brazo, 0 sin peso.
- Corte integrado `7e85469ce3c900bc64098f213e15e6b2b5a6c6c8`.
- PlayMode completo: 175 PASS, 2 FAIL, los mismos ya explicados abajo.
  - Además, `SoloAttempt_Cart_Normal` falló una vez en la tanda completa. A/B aislado: 6/6 PASS con brazos bajos y 6/6 con `-ueArmsA`, así que es intermitente y no lo causa el cambio.
- Red localhost coop/race/repeat/party4: 4/4 PASS.
- ZIP `Builds/S21/UncleExtraction_7e85469_Windows_x64.zip` (52,2 MB), SHA-256 `bd7acb2fe3e75846055d67e9f3a3bc122ff6578b61d4b71c65ce938bcc551107`.
  - Copia recién extraída: menú en 39 s sin excepciones; QA aislado.
  - El invitado (build de jugadores) entra a la sala del anfitrión.
- Comparativas: [antes/después](docs/capturas/sesion21/brazos_antes_despues.jpg) · [zoom](docs/capturas/sesion21/brazos_zoom3.jpg).

**Actualización anterior (pedido de Stefano: «primero engrosar las piernas»):**
- Piernas más gruesas (muslo y rodilla +17 %, pantorrilla +18 %, tobillo +20 %, cadera más ancha) y pies +15 %, en `e79bfbf` (PR #10). Corte integrado `78429d520c23010d1d416bda227f51b3092b1ba1`: contra `5da0616` solo cambia el FBX del cuerpo; no se regeneraron escenas.
- PlayMode dirigido 130/130.
- ZIP `Builds/S21/UncleExtraction_78429d5_Windows_x64.zip` (52,2 MB), SHA-256 `256acfedfb3a3adab7c6ecc366c58836e425fc011458708544dcbedb12a98844`: menú sin excepciones, QA aislado, invitado en la sala.
- Comparativas: [de lejos](docs/capturas/sesion21/tio_piernas_lejos.jpg) · [zoom](docs/capturas/sesion21/piernas_zoom.jpg) · [Blender](docs/capturas/sesion21/piernas_blender_antes_despues.jpg).


**Corte integrado para probar:** rama `claude/s21-playtest`, código `dc1d7bacb55ca2a3219e3dc4f6a9d4d945795623` (la tabla de abajo es de la base `5da0616`). Builds en `Builds/S21/` (la referencia `a793e8c` y su ZIP quedan intactos).

**PR para revisión:** personaje (`claude/s21-personaje`) y render (`claude/s21-render`). Detalle, defectos ordenados, método, pendientes y reproducción: [docs/S21_PRODUCCION.md](docs/S21_PRODUCCION.md).

**Hecho:**
- Tío de cuerpo completo modelado en Blender por script, fuente editable en `art_source/uncle_s21/`. Montado sobre el rig físico existente; colliders, joints, masas y puntos de agarre sin cambios.
- SSAO y sombras de dos cascadas, suaves, con mapas de 4096.
- Mangas de jean del jugador.

**No hecho:** animación propia del tío, manos por superficie, remate del cierre y ajuste de control.

| Comprobación sobre `5da0616` | Resultado |
| --- | --- |
| EditMode | 76 PASS, 1 omitida |
| PlayMode completo | 175 PASS, **2 FAIL**, 1 omitida. `Narrow…`: intermitente del bot (6/6 PASS aislada). `Van_FootInDoorway…`: **FAIL determinista** que aparece al regenerar las escenas (orden de creación de cuerpos en PhysX; física idéntica en valores). Ver docs/S21_PRODUCCION.md |
| Red localhost 20 escenarios | 20/20 PASS |
| Auditoría de interfaz ES/EN | 30/30 |
| Rendimiento Alta 1080p | 131 fps sin vsync (referencia 185), +3,6 ms de GPU |

**Comparativas:** [tío Alta](docs/capturas/sesion21/tio_alta.jpg) · [tío Baja](docs/capturas/sesion21/tio_baja.jpg) · [recorrido Alta](docs/capturas/sesion21/recorrido_alta.jpg) · [recorrido Baja](docs/capturas/sesion21/recorrido_baja.jpg) · [modelo en 4 ángulos](docs/capturas/sesion21/tio_blender_4_angulos.jpg) · clips [antes](docs/capturas/sesion21/clip_antes_a793e8c.webp) / [después](docs/capturas/sesion21/clip_despues_s21.webp).

**Patada (UE-15, PR #24 fusionado en `main` = `d6562e2`):** la cadera del tío solo flexionaba 40° hacia adelante y la patada quedaba en el tope con el pie en el piso. Ahora flexiona hasta 95° (`NpcBody.HipFlexLimit`, `-ueOldHipLimit` para comparar) y la pierna recoge la rodilla y se estira al golpear: pie a 0,22–0,25 m (antes 0,02–0,08), muslo a 61–66° (antes ~34°). Prueba nueva `Silhouette_KickLiftsTheFoot`. EditMode 76/77 PASS, PlayMode 202/203 PASS (1 omitida en cada una). Bot 6×5: nueva 1 fallo/30, vieja 5/30 (ruido; antes decía 4/30 por un error de conteo). Red localhost 20/20 PASS. [Captura](docs/capturas/sesion21/patada_cadera_antes_despues.jpg).

**Cancelación y arco (UE-15 paso 3, PR #25 fusionado en `main` = `a8a4501`):** pruebas nuevas en `AttackSignalTests`: sujetar la extremidad elegida corta el golpe (manotazo, empujón, patada); sujetar la del otro lado no lo corta; el jugador que sale del arco tras fijarse la dirección no recibe golpe. El torso se echa más atrás en la patada (−18°/−22°; medía 5,7–10° contra un piso de 6°, ahora 9,8–12,6°). AttackSignalTests ×3 270/270; PlayMode 225/227 (1 omitida, `Drag_Hard` intermitente: A/B 12/12 y 12/12); bot 1/30; red 19/20 y `repeat` repetido 3/3.

**Reducir movimiento (UE-15, PR #26 fusionado en `main` = `c8f2274`):** la opción solo apaga el latido del rótulo y la entrada animada del aviso; poses y arco no dependen de ella. `Attack_WindupAndStrike_AreReadable` corre con la opción apagada y encendida (4 ataques × 3 escenas): mismo movimiento, arco, aviso del HUD y rótulo quieto. AttackSignalTests 102/102; EditMode 76/77, PlayMode 238/239 PASS (1 omitida en cada una).

**Relay tardío (UE-19, PR #27 fusionado en `main` = `35a03d2`):** la respuesta de Relay escribía el transporte (que sobrevive a la escena) aunque el jugador hubiera cancelado; ahora trae los datos y la sesión los aplica solo si el intento sigue vigente (`NetSession.Attempt`). `RelayLateResponseTests` (proveedor falso, sin red) cubre cancelar y reintentar, respuesta en el menú y dos intentos en la misma escena; con el código viejo fallan. EditMode 76/77, PlayMode 242/243 PASS; red localhost 20/20; **Relay real en una PC: PASS**. Dos PC / dos redes: NOT_RUN.

**Tarjetas pendientes (sesión 22, 2026-12-07; `3914810`, PR #29 fusionado en `main` = `f314b9b`):** detalle en `docs/SENALES_Y_PREFERENCIAS_S22.md`.

| Tarjeta | Qué cambia | Comparar con |
| --- | --- | --- |
| UE-12 | Sonido y gesto propios para agarre rechazado y fuera de alcance; una sola respuesta por clic | `-ueOldGrabFeedback` |
| UE-13 | Cabeceo, dos balizas ámbar y sonido al cerrar, una vez por victoria; el parte espera. Si el tiempo se agota con las puertas en movimiento, el tío ya no queda «asegurado» | `-ueOldFinale` |
| UE-31 | Frenada de 0,18 s al cargar; reagarrar rápido no regala velocidad | `-ueOldLoadBrake` |
| UE-32 | La mira conserva su punto ante un casi empate | `-ueOldAim` |
| UE-33 | Cámara al caer 40° en vez de 65° (Reducir movimiento: 12°) | `-ueOldFallCam` |
| UE-59 | Teclas guardadas dañadas se recuperan; un control nuevo no comparte tecla con uno elegido | — |
| UE-19 | Pruebas de cancelar y unirse a otra sala | — |
| UE-52 | Control estático del repo (`tools/windows/check_project.ps1` y workflow de GitHub, base de Mateo) | — |
| UE-55 paso 3 | El registro guarda solo dos letras del código de sala; cómo reportar fallas de conexión en `docs/COMO_PROBAR.md` | `-ueLogCode` |

| Comprobación | Commit | Resultado |
| --- | --- | --- |
| EditMode | `3914810` | 84/85 PASS, 1 omitida |
| PlayMode completa | `87faebf` | 269/271 PASS, 1 omitida, **1 FAIL**: `SoloAttempt_Cart_Normal` (bot trabado contra la pared de la camioneta) |
| PlayMode de lo tocado después | `3914810` | 68/68 PASS |
| Bot 8×5 | `87faebf` | 2 fallos/40 con los cambios; 5/40 con `-ueOldLoadBrake -ueOldAim`, uno con el mismo bucle |
| Red localhost, 20 escenarios | `87faebf` | 20/20 PASS; `party4` tardó 384,6 s (bots estorbándose en la puerta de la camioneta) |
| `party4` ×8 | `3914810` | 8/8 PASS, 15,9–32,3 s |
| Relay real en una PC | `3914810` | PASS; código tapado en el registro del invitado |
| UE-32 con 120 ms simulados, 8 rondas por variante | `3914810` | Punto confirmado distinto del pedido: 29/76 nueva, 27/67 vieja (sin diferencia). **1 ronda nueva sin terminar en 150 s**: tío caído contra el marco de la puerta del bar |
| `check_project.ps1` con fallos simulados | `e1ff624` | Detecta `.meta` faltante, huérfano o repetido, paquete desfasado, editor distinto y espacios. Workflow en GitHub: PASS en el PR #29 (`19edfa1`); un fallo en GitHub, NOT_RUN |
| Dos PC, dos redes, preferencias con build instalada, cómo se siente | — | NOT_RUN |

**Tío trabado en la puerta del bar (sesión 22, 2026-12-07; `claude/s22-puerta-bar` = `19edfa1`, PR #29 fusionado en `main` = `f314b9b`):** se levanta con cuerpos cinemáticos, sin colisiones; pegado al muro, un brazo quedaba dentro o del otro lado y, si lo agarraban en ese momento, quedaba enganchado (dos jugadores tirando 5 s lo movían 2 cm). Ahora busca un lugar y un giro donde entra el cuerpo entero, sin muro de por medio; si lo interrumpen con una parte dentro de un sólido, vuelve a la última pose limpia. Comparar con `-ueOldGetUpSpace`.

| Comprobación (`19edfa1`) | Resultado |
| --- | --- |
| `DoorJamTests`, 60 casos a 30 / 60 / 120 fps | 0 / 0 / 0 problemas; código viejo 16 / 13 / 15 |
| Sonda de 144 casos | 0 enganchados; código viejo 9, 3 de ellos imposibles de sacar |
| EditMode | 84/85 PASS, 1 omitida |
| PlayMode completa | 278/280 PASS, 1 omitida, **1 FAIL**: `SoloAttempt_Cart_Normal` (el bot ganó arrastrando y la prueba exige la correa) |
| Bot 6×5 | 2 fallos/30 con el cambio, 1/30 con el código viejo; los tres son el bot dando vueltas con el carrito junto a la fachada o la puerta, no el tío enganchado |
| Dos bots con 120 ms simulados, 10 rondas por variante | 10/10 y 10/10 terminan; la traba no apareció en ninguna, así que no comparan el arreglo |
| Red localhost, 20 escenarios | 20/20 con PASS en dos pasadas. **En la primera, 12 PASS, 6 FAIL y 2 NOT_RUN**: la PC estuvo en suspensión moderna de 13:07 a 14:01 y los bots corrieron a ~3 fps. `guesttoggle` y `guesttoggle_sim` fallaron ya despierta: el clic simulado no llegó al juego (causa no confirmada). Repetidos: `guesttoggle` 3/3, `guesttoggle_sim` 3/3 y los otros seis 1/1 |
| LAN, internet, jugado por una persona | NOT_RUN |

**UE-10 / UE-11 (en `main` desde `929f7a8`):** pruebas con mando virtual PASS en la suite completa del 2026-11-29. Mando físico, unión real por Relay y revisión visual ES/EN/150 %: NOT_RUN.

**Carrito que despedía al levantarse el tío (sesión 22, 2026-12-07; `claude/s22-carrito-fachada` = `88d67d5`, [PR #30](https://github.com/Stefano936/uncle-extraction/pull/30) fusionado en `main` = `1b90e4b`):** si el tío se levantaba arriba del carrito o pegado a él, el carrito y los jugadores cercanos salían despedidos (problema anterior a la sesión 22). Ahora se baja a un lugar libre y, mientras se levanta, no choca con el carrito ni con los jugadores; el carrito nunca cuenta como piso para él. Comparar con `-ueOldCartGetUp`. La primera versión (`a2e043d`) lo hacía subir por el aire si le corrían el carrito encima; corregido en `ac4658e` antes de subir la rama.

El carrito trabado en la fachada era del bot, que quería volver al bar a través de la pared: con controles de jugador sale en 1,2 a 1,3 s (3/3, tío sin resistirse).

| Comprobación (`88d67d5`, una PC) | Resultado |
| --- | --- |
| `CartGetUpTests` | 11/11 PASS. Peor velocidad a 30/60/120 fps: jugador 0,2 m/s, carrito 0,6 m/s; código viejo (medido en `a2e043d`) 21,4 y 35,9 m/s |
| EditMode / PlayMode completas | 84/85 PASS, 1 omitida / 293/297 PASS, 4 omitidas |
| Bot 6×5 | 29/30; el fallo es de Ruta estrecha, sin carrito |
| Red localhost, 20 escenarios | 20/20 con PASS en dos pasadas. **En la primera, 18 PASS y 2 FAIL** (`coop` y `repeat`): suspensión moderna de 20:36 a 20:54, juego a ~3 fps. Repetidos despierta: 3/3 y 3/3 |
| LAN, internet, jugado por una persona | NOT_RUN |

**El tío vuelve a su lugar esquivando obstáculos (sesión 22, 2026-12-08; `claude/s22-ruta-estrecha` = `6c8d7ba`, [PR #31](https://github.com/Stefano936/uncle-extraction/pull/31) fusionado en `main` = `74bac56`):** suelto adentro del bar, volvía en línea recta y quedaba empujando contra cajones, mesas, banquetas o el carrito. Ahora busca un camino (`UncleRoute`, solo en el anfitrión; `-ueOldHomeRoute` para comparar). No cambia cómo tira cuando lo agarran. Si lo sueltan ya no queda trabado cerca de la salida: es más difícil, sobre todo en Ruta estrecha y Karaoke. Protocolo 2.

| Prueba (una PC) | Resultado |
| --- | --- |
| Llega a su lugar: Normal, Sin carrito, Ruta estrecha, Karaoke | 59/59, 61/61, 53/53, 59/59 (antes 45, 46, 15 y 32) |
| Con el carrito en el medio, a 30, 60 y 120 fps | 63/63 (antes 36/63) |
| Carrito al azar cerca del paso de Ruta estrecha (sonda temporal, igual a 30, 60 y 120 fps) | Paso libre al empezar: 36/36. Ya tapado: 17/24; en 7 el carrito queda calzado y no pasa en 40 s |
| EditMode y PlayMode | 84/85 (1 omitida) y 300/304 (4 omitidas) |
| Bot 6×5 | 29/30, Ruta estrecha 6/6; en el fallo ganó arrastrando y la prueba exige la correa |
| `net_smoke all` localhost | 20/20 PASS. La tanda anterior corrió con la PC suspendida (8 FAIL, 2 NOT_RUN) y no cuenta |
| LAN, dos PC, internet, jugado por una persona | NOT_RUN |

**El tío atado va apoyado en el carrito (sesión 22, 2026-12-08; `claude/s22-carrito-camioneta` = `a1bf108`, [PR #32](https://github.com/Stefano936/uncle-extraction/pull/32) fusionado en `main` = `c7ace48`):** atado, atravesaba la plataforma y arrastraba por el piso; al entrar a la camioneta se podía enganchar. Ahora va acostado arriba y el carrito cargado se frena solo cuando nadie tiene el asa (`-ueOldStrap` para comparar). Caminar contra el carrito lo sigue empujando; tirar de él es un poco más rápido. Protocolo 2. [Antes/después](https://github.com/Stefano936/uncle-extraction/blob/a1bf108/docs/capturas/sesion22/tio_atado_antes_despues.jpg).

| Prueba (una PC) | Resultado |
| --- | --- |
| `StrappedUncleTests`, 18 | 18 PASS (con `-ueOldStrap`, 13 FAIL) |
| Bar, entrar a la camioneta, 35 posiciones a 30, 60 y 120 fps | 105/105 (antes 104/105; en sondas anteriores 32/35 y 33/35) |
| EditMode y PlayMode | 84/85 (1 omitida) y 318/322 (4 omitidas) |
| Bot 6×5 | 28/30. En ningún fallo se llegó a usar la correa: en uno ganó arrastrando; en el otro quedó agarrado de la manija de la puerta 260 s |
| `net_smoke all` localhost | 20/20 PASS |
| LAN, dos PC, internet, jugado por una persona | NOT_RUN |

**Próxima acción exacta:**
0. PR #29 y #30 (2026-12-07), #31, #32 y #33 (2026-12-08) y #34 y #35 (2026-12-09) fusionados con aprobación de Stefano (`main` = `7dba1b9`, mismo contenido que `fb3dd33`, lo probado). Trello al día; lo que falta de cada tarjeta está en su último comentario. El PR #28 de Mateo tiene que conservar los nombres de los dos lados en `SfxSynth.cs` (`Ids`). GitHub informa el repositorio como **público**; Stefano pidió subir esa rama así.
1. Corrección: en el caso de Ruta estrecha que estaba anotado acá, el tío y el bot estaban los dos del lado de la salida, no uno de cada lado. El carrito trabado en la entrada de la camioneta se trató en el PR #32; que el tío hundido causara los tres atascos viejos del laboratorio es una inferencia. Bot de pruebas ([PR #33](https://github.com/Stefano936/uncle-extraction/pull/33) fusionado, `claude/s22-bot-manija` = `eeec8b4`): suelta la manija de la puerta si la toma en lugar del tío. Una PC: EditMode 84/85 y PlayMode 321/325 (el resto omitidas), bot 29/30, red localhost 20/20; LAN, dos PC e internet NOT_RUN. Con plan de carrito y el tío cerca de la puerta, el bot lo suelta y lo espera junto al carrito en vez de llevarlo a mano ([PR #34](https://github.com/Stefano936/uncle-extraction/pull/34) fusionado el 2026-12-09 con aprobación de Stefano; `main` = `17adc99`). Una PC: prueba nueva 6/6 (3/6 con el bot anterior), EditMode 84/85 y PlayMode 327/331 (el resto omitidas), bot 29/30, red localhost 20/20; LAN, dos PC e internet NOT_RUN. El fallo del bot fue en Ruta estrecha: el tío quedó en la camioneta con la cabeza en la abertura; el bot entraba a acomodarlo, su propio cuerpo en la abertura cambiaba el motivo y salía a cerrar, y después lo buscaba desde el costado, a través de la pared (4 casos en 2.448 intentos guardados). Corregido en [PR #35](https://github.com/Stefano936/uncle-extraction/pull/35) (`claude/s22-bot-camioneta` = `fb3dd33`, fusionado el 2026-12-09 con aprobación de Stefano): prueba nueva `Bot_UncleInVanWithHeadOut_TucksHimIn_AndCloses` 2/2 (0/2 con el bot anterior). Verificación completa del 2026-12-09 sobre `fb3dd33`, en una PC: builds OK, red localhost 20/20 PASS, bot 6×5 30/30, EditMode 84/85 y PlayMode 329/335 (el resto omitidas; la prueba nueva se omite en el laboratorio de cápsula), revisión estática PASS; LAN, dos PC e internet NOT_RUN. La PC estuvo suspendida unos 2 minutos durante PlayMode (14:38 a 14:40) y la suite terminó sin fallas. Visto y descartado: el «trabado» que aparecía al acostar al tío pegado a la pared lateral era el antebrazo dentro de la pared, causado por la colocación de la prueba; en los registros reales «trabado» canceló el cierre solo 2 veces, de forma pasajera. Revisado el 2026-12-09: los 136 rescates del tío «bajo el mapa» en los registros guardados son todos de `Watchdog_RescuesUncleFallenBelowMap_AndReleasesGrabs`, que lo hunde a propósito; los de jugadores aparecen solo con el carrito viejo (antes del PR #30 o con `-ueOldCartGetUp`), ninguno desde ese arreglo. UE-13, captura del cierre en anfitrión e invitado: `-ueShot archivo.png@closed+s` y `-ueShotFaceVan` en `claude/s22-captura-cierre` = `66b7e1c`, junto con lo que se vio en las capturas: la luz de relleno del tío atravesaba las puertas cerradas (mancha blanca en las hojas, `-ueOldFill` para comparar), una luz roja central manchaba las hojas, la rampa brillaba como espejo, «Vista para captura» pisaba «Volver al menú» al 100 % y «Caídas» quedaba separado de su número. Pruebas nuevas `CharacterFill_DoesNotShineThroughTheClosedVanDoors` (falla con `-ueOldFill`) y `Results_ButtonsDoNotOverlap_AndNumbersStayWithTheirLabels`, las dos PASS; [antes/después](docs/capturas/sesion22/cierre_anfitrion_invitado_antes_despues.jpg) (en esa rama). La rama `claude/s23-estetica` de la sesión «Diseño visual» salió de ese commit local, así que UE-13 entró a `main` con el [PR #36](https://github.com/Stefano936/uncle-extraction/pull/36) (`main` = `14f15f3`, 2026-12-09), sin PR propio. Verificación completa de `14f15f3` el 2026-12-09, en una copia propia (`C:/Users/stuff/ue_wt/captura`, con su Library, Builds y registros), una PC: builds OK; red localhost 20/20 PASS con la PC despierta (0 saltos de fotogramas, 5–11 ms; una corrida anterior con la pantalla apagada desde las 16:18:57 iba a 3 fps y se descartó); auditoría de interfaz 15/15 sin problemas; EditMode 84/85; PlayMode 330/338 (7 omitidas) con una falla, `Cart_CrookedInDoorway_StraightPullBringsItThrough("lab_fail_m28")`, que corrió con la PC en reposo (desde las 19:17); el reposo resultó no ser la causa (ver abajo); bot 29/30 (el bot de carrito quedó quieto 200 s en `PhysicsLab_Articulated` con el asa a 1,20 m, en «moviendo el carrito a un lugar abierto»); LAN, dos PC e internet NOT_RUN. `LetGo_ItStops_AndUnstrapping_DoesNotLaunch` falla a veces desde `66b7e1c`: 3/18 en el bar contra 0/15 en `7dba1b9`; en `main` 0/15, pero con máximo 1,9 m/s frente al límite de 2,0. Causa: al desatar, `Unstrap` reactiva de golpe las colisiones entre el tío y las barandas, que están superpuestos, y PhysX los separa de un empujón; la fuerza depende del orden de la escena. La escena del bar no se regeneraba desde el 2026-11-23 y sus 84 componentes físicos no cambiaron. Arreglo en el [PR #38](https://github.com/Stefano936/uncle-extraction/pull/38) (`claude/s24-desatar-suave` = `1f37dc6`, fusionado el 2026-12-10 en `727f70e`): los pares superpuestos chocan recién al separarse y la base del carrito sigue chocando (`-ueOldUnstrap` para comparar). Al desatar, el carrito queda en 0,0 m/s, contra 0,5–1,9 m/s con `-ueOldUnstrap`. Prueba nueva `Unstrap_CartStaysPut_AndEverythingCollidesOnceApart`: 18/18 (0/6 con `-ueOldUnstrap`). Una PC: EditMode 84/85, PlayMode 337/344 (0 fallas, 7 omitidas), bot 30/30, revisión estática PASS; red localhost NOT_RUN (PC en reposo desde las 20:28); LAN, dos PC e internet NOT_RUN. El PR #37 (sesión «Diseño visual») y el #38 se fusionaron el 2026-12-10 a las 02:01 sin la red; `main` = `a753067`. Verificación de `a753067` el 2026-12-11, una PC, en `C:/Users/stuff/ue_wt/captura`: builds OK; red localhost 20/20 PASS con la PC despierta (0 saltos de cuadro); auditoría de interfaz 15/15 sin problemas; EditMode 84/85; PlayMode 336/344 (7 omitidas) con una falla, `lab_fail_m28`; bot 29/30; LAN, dos PC e internet NOT_RUN. Resultados en los PR #37 y #38 y en UE-18. Corrección: el reposo de la PC no explica las fallas de `StuckRecoveryTests.Cart_CrookedInDoorway_StraightPullBringsItThrough("lab_fail_m28")`. El editor por lotes sigue a 1781–2257 fps en reposo y otras corridas en reposo pasaron. En las 20 corridas guardadas del bar el resultado lo decide el armado: con el poste derecho del carrito tocando la pared (`contactos: Cart_Post_R~…` en `[Stuck] armado`) pasa 13/13; sin contacto falla 6/7, porque la hoja de la puerta, a 29 grados, le tapa el asa al jugador de la prueba a 0,55 m. Antes de `14f15f3` (PR #36, que regeneró el bar con 8 colisionadores de ambientación lejos de la puerta) pasó 11/11, siempre con contacto. Que el cambio de orden de la física lo dejara en el límite es una inferencia. La versión del laboratorio pasa siempre. La falla del bot es nueva: en `PhysicsLab`, carrito/Normal, con el tío atado, pasó 263 s alternando entre dos puntos sin ver el asa (`asa sin linea de vision`, mira «nada» o `forearm_r`: el cuerpo del tío la tapa) y la tomó 0,2 s antes de vencer el intento. `ApproachHandle` en `LabAutopilot.cs` solo se corre de costado 0,7 s hacia un lado y después hacia el otro, así que vuelve a los mismos dos puntos. Arreglo del armado en el [PR #39](https://github.com/Stefano936/uncle-extraction/pull/39) (`claude/s25-puerta-armado` = `61a57f3`, fusionado el 2026-12-11 con aprobación de Stefano; `main` = `67a398a`, mismo contenido; solo la prueba): sin contacto, la hoja se sigue cerrando de 29 a 13 grados y tapa el asa desde el punto fijo; ahora el jugador camina al siguiente de cinco puntos hasta tomarla, con las mismas comprobaciones (`UE_OLD_DOORWAY_PLACE=1` para comparar). Una PC: armado anterior 5 fallas en 15 corridas (todas sin contacto, 6 sin contacto); nuevo 21 corridas, 168/168 casos, 4 sin contacto y todas pasan; clase `StuckRecoveryTests` 19/26 (7 omitidas, 0 fallas); `check_project` PASS. Bot que no ve el asa: en el registro, a mitad de su paso al costado apuntaba al asa (QUIETO: `apunta=cart_handle`) pero no la tomaba. Arreglo en el [PR #41](https://github.com/Stefano936/uncle-extraction/pull/41) (`claude/s25-bot-asa` = `17d7c61`, fusionado el 2026-12-11 con aprobación de Stefano; `main` = `b4ab409` = #39 + #41, archivos distintos, no probados juntos; solo bot, `-ueOldHandleApproach` para comparar): si ve el asa al alcance mientras se corre o rodea el carrito, se frena y la toma, y cada paso al costado sin verla es más largo (0,7 a 2,1 s). Prueba nueva `Bot_StrappedCart_HandleComesIntoView_WhileSidestepping_TakesIt` 2/2 (0/2 con el bot anterior). Bot 6×5 30/30 con la PC despierta; `check_project` PASS. El cuerpo del tío tapando el asa no se reprodujo a voluntad. **Siguiente:** el bot quieto en `PhysicsLab_Articulated` (abajo). El PR #40 (sesión «Diseño visual»: cuerpos de los compañeros, arquitectura y luz del bar) está abierto. Queda sin corregir el bot quieto en `PhysicsLab_Articulated` con el asa a 1,20 m. Avisar a la sesión «Diseño visual» antes de usar Unity o puertos: está con `claude/s25-estetica` en la carpeta principal (cuerpos visibles para los compañeros, techo, friso, luz del bar), así que el pendiente de los cuerpos es suyo. UE-15 espera el playtest humano; UE-19, una pasada con dos PC.
2. Probar jugando con una persona las manos (formas por superficie y vista desde el hombro) y si los ataques se leen, incluida la patada.
3. Stefano juega `main` y decide si el escape más rápido (4,2 s en lugar de 8,2 s) queda así o se baja la velocidad de escape.
4. Recorrido jugado por una persona para cerrar UE-16 (fondo del menú hecho en #14).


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

**Qué se puede jugar:** Bar_LastRound solo o en cooperativo de 2 a 4 (internet por Relay con código de sala; red local por IP). Tío articulado de 11 cuerpos con poses de ataque; bar de noche con techo, luces cálidas, neones y calle; camioneta con carrocería propia; carrito con modelo propio; tío con ropa, materiales y gorro de fiesta; vaso señuelo, ayuda para levantarse, extracción con puertas. Interfaz del kit (menú, sala, HUD, pausa, opciones, resultados, errores), EN/es_UY, controles reasignables, opciones guardadas, mando en menús y juego. Sonido sintetizado y subtítulos del tío; sin voz ni música.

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
4. **Revisión humana de la interfaz:** legibilidad y jerarquía a 720p, 21:9 y texto al 150 % (la auditoría automática solo detecta textos fuera de pantalla, cortados o encimados); escribir el código de sala con mando (no hay teclado en pantalla).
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
