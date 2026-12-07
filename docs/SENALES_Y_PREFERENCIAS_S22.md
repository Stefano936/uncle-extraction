# Señales del agarre, cierre de la camioneta y preferencias · sesión 22

Pruebas en `UnityProject/Assets/Game/Tests`. Todo lo que sigue es presentación o reglas del anfitrión; el protocolo de red no cambió.

## Agarre: estado → señal → prueba (UE-12)

| Estado | Sonido (solo quien lo hace) | Mano y pantalla | Prueba |
| --- | --- | --- | --- |
| Clic con un punto a mano, o sin nada a la vista | `grab_try`, roce de tela | Apretón corto | `BusyPoint_OneRejectionPerPress` |
| Clic hacia un punto a la vista pero lejos | `grab_far`, manotazo al aire | Apretón corto y texto «acercate» | `OutOfReach_SoundsOncePerPress_NeverWhileAiming` |
| Agarre confirmado por el anfitrión | `grab` | La mano toma la forma de la superficie | `BothHandsAtOnce_TwoGrabs_NoFalseRejection` |
| Rechazado (ocupado, lejos, límite) | `grab_reject`, dos golpecitos que bajan | La mano se abre y retrocede; con Reducir movimiento solo se abre. Texto con el motivo | `BusyPoint_OneRejectionPerPress` |
| Tensión alta | `strain`, cada 0,45 a 1,1 s | Muñeca y color del puño | Ya existía |
| Soltada a propósito | `release` | La mano se abre | Ya existía |
| Se pierde (caída, distancia, ataque) | `slip` | La mano se abre | Ya existía |
| El invitado no conoce la causa | `release_neutral` | La mano se abre | Ya existía |

- Una pulsación da una sola respuesta. Antes, mantener el clic sobre un punto ocupado repetía el sonido y el mensaje de red en cada cuadro.
- Las dos manos a la vez: el segundo sonido igual dentro de 50 ms va a la mitad de volumen.
- Mover la mira nunca suena.
- Comparar con lo anterior: `-ueOldGrabFeedback`.

## Cierre de la camioneta (UE-13)

| Momento | Señal | Prueba |
| --- | --- | --- |
| E con algo en el medio | `van_blocked` bajo, una vez por pulsación; el rombo y el motivo ya estaban | `Extraction_NeedsPoseInsideVan_ThenDoorClosedFromOutside` |
| Las hojas se mueven | `door_creak` (Mateo) | Igual |
| El cierre se corta | `van_blocked`; las hojas se reabren; sin remate | `Close_TwoHolders_DoNotAccelerate_AndAbortWhenDoorwayBlocked` |
| Hojas cerradas | `van_close` y `latch`; a los 0,25 s `win_sting`; la camioneta cabecea y las balizas guiñan dos veces; el parte aparece al terminar (1,1 s) | `Finale_OncePerVictory_ThenResults_AndAgainNextRound` |
| Se agota el tiempo con las hojas en movimiento | Las hojas se reabren y la ronda se pierde. Antes el tío quedaba asegurado en una ronda perdida | `Timeout_WhileDoorsAreClosing_DoesNotSecure` |
| Otra ronda durante el cierre | Sin sonido de corte ni remate | `Finale_RestartDuringClosing_IsSilent` |

Con Reducir movimiento no hay cabeceo y la luz queda fija. Comparar: `-ueOldFinale`.

## Variantes de S18 integradas

| Tarjeta | Cambio | Comparar |
| --- | --- | --- |
| UE-31 | Al agarrar, el límite de velocidad baja en 0,18 s. Reagarrar enseguida no da otra rampa (la carga se olvida en 0,6 s) | `-ueOldLoadBrake` |
| UE-32 | Entre dos puntos libres casi empatados la mira conserva el que tenía; lo deja si se ocupa, se aleja o se tapa | `-ueOldAim` |
| UE-33 | Inclinación de la cámara al caer: 40° en vez de 65°; con Reducir movimiento sigue en 12° | `-ueOldFallCam` |

Las mediciones originales están en [INVESTIGACION_AGARRE_S18.md](INVESTIGACION_AGARRE_S18.md).

## Preferencias guardadas (UE-59)

- Se guardan con `PlayerPrefs` (registro de Windows), una clave `ue.*` por opción. Ninguna clave cambió de nombre ni de tipo en la historia del repositorio, así que no hace falta migrar nada.
- Una clave que falta usa el valor de fábrica. Una inválida se corrige sola sin tocar las demás.
- Un control nuevo no puede pisar uno que el jugador ya había elegido: si su tecla de fábrica está ocupada, recibe otra libre.
- Las pruebas guardan y restauran las preferencias del editor, que están separadas de las del juego instalado.
