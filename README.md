# Simulacro de incendio FICCT

Simulacro de incendio jugable en primera persona ambientado en un edificio de la FICCT.
Suena la alarma, se corta la luz, el fuego y el humo se propagan, y el jugador tiene que
rescatar a personas atrapadas, cumplir misiones y llegar al punto de encuentro antes de que se acabe el tiempo.

Proyecto del 2.º parcial: la base construida en clase (simulacro de evacuación) ampliada etapa por etapa.

- **Motor:** Unity 6000.4.9f1 (URP 17.4)
- **Escena:** `Assets/Scenes/Escenario.unity`
- **Paquetes clave:** Input System, AI Navigation (NavMesh), Shader Graph, ProBuilder, TextMesh Pro

## Descargas

| Qué | Dónde |
|---|---|
| Juego para Windows (zip) | [Releases del repositorio](https://github.com/MelissaSanchez20/simulacro-incendio-ficct/releases/latest) → `SimulacroFICCT_Windows.zip` |
| Video de una partida completa (2 min) | [SimulacroFICCT_Video.mp4](https://github.com/MelissaSanchez20/simulacro-incendio-ficct/releases/download/v1.0/SimulacroFICCT_Video.mp4) (en el Release v1.0) |

Para jugar: descargar el zip, hacer clic derecho → **Extraer todo…** y abrir `SimulacroFICCT.exe`
desde la carpeta extraída (no funciona abriéndolo directamente dentro del zip).

## Cómo jugar

1. Abrir el proyecto con Unity 6000.4.9f1 y la escena `Assets/Scenes/Escenario.unity`.
2. Pulsar Play (o ejecutar la build de Windows).
3. A los 5 segundos empieza la emergencia: alarma, luces rojas, corte de luz, fuego y humo.

### Build de Windows

- En Unity: menú **FICCT > Build Windows** (`Assets/Editor/BuildWindows.cs`). Genera
  `Builds/Windows/SimulacroFICCT.exe` y abre la carpeta.
- Para jugar sin Unity se necesita **toda** la carpeta `Builds/Windows` (el .exe solo no funciona).
- La carpeta `Builds/` no se sube al repositorio (está en `.gitignore`).

### Controles

| Tecla | Acción |
|---|---|
| W A S D | Moverse |
| Ratón | Mirar |
| Shift izquierdo | Correr |
| Ctrl | Agacharse (se respira menos humo) |
| E | Interactuar: pedir a una persona que te siga, activar el pulsador de alarma, recoger un extintor |
| Clic izquierdo (mantener) | Usar el extintor |
| R | Reiniciar (en la pantalla de resultados) |

### Objetivo

- **Victoria:** llegar vivo al punto de encuentro (el patio, al este del edificio) después de rescatar
  al menos a **3 personas** atrapadas.
- **Derrota:** morir por el fuego o el humo, llegar al patio sin los rescates o pasar **6 minutos** desde la alarma.

Al terminar aparece la **pantalla de resultados** con el tiempo, las personas a salvo, los rescates,
las misiones extra cumplidas y si el simulacro salió bien o mal. Se reinicia con R o con el botón.

## Misiones

| Misión | Dónde | Cómo |
|---|---|---|
| Rescatar 3 personas (obligatoria) | Piso 2, Aula 3 (desorientada, amarilla); piso 3, Aula 4; piso 4, Aula 2 y Laboratorio (heridas, naranjas) | Acercarse, mirarla y pulsar **E**: te sigue. Queda rescatada al llegar cerca de una salida. |
| Activar el pulsador de alarma (extra) | Planta baja, pasillo, pared norte junto a la escalera | Mirarlo de cerca y pulsar **E** (después de la alarma). |
| Revisar que el Aula 4 del piso 4 quede vacía (extra) | Piso 4, Aula 4 | Entrar al aula después de la alarma. |

La lista de misiones aparece arriba a la derecha desde que suena la alarma.

### Oficina del decano y puntaje

La planta baja tiene un cuarto nuevo: la **oficina del decano** (Decanato), un anexo pegado a la fachada
norte al que se entra por el Aula 3 (cartel "DECANATO" sobre la puerta).

Algunas personas valen puntos al rescatarlas, es decir, al guiarlas con **E** hasta una salida. Llevan un cartel
flotante con su nombre y sus puntos, que se pone verde cuando quedan rescatadas:

| Persona | Dónde | Aspecto | Puntos |
|---|---|---|---|
| Decano | Planta baja, oficina del decano (desorientado) | Docente de piel morena, traje oscuro y corbata roja | **100** |
| Docente | Piso 3, Aula 2 (desorientado) | Camisa azul | 50 |
| Docente | Piso 4, Aula 3 (herido, camina despacio) | Camisa verde | 50 |
| Estudiantes atrapados | Las 4 personas heridas o desorientadas de la tabla de arriba | | 25 c/u |

Todas las personas son monigotes con cabeza, pelo, brazos, manos y pantalón, con distintos tonos de piel y
colores de ropa. Las paredes exteriores del edificio tienen ventanas rectangulares de vidrio (no se puede
salir por ellas).

El puntaje (máximo 300) se ve en la lista de misiones y en la pantalla de resultados. No cambia la condición
de victoria: los monigotes con puntaje también cuentan para los 3 rescates obligatorios.

## Qué pasa durante la partida

| Momento | Evento |
|---|---|
| 0 s | Las 27 personas hacen su rutina: clases en las aulas, gente caminando por los pasillos, el decano en su oficina. |
| 5 s | **Alarma.** Luces rojas, corte de luz, señales de salida en modo emergencia, se encienden 2 fuegos (Aula 1 y Laboratorio). La gente evacúa. |
| ~25 s | El fuego se propaga a otro foco del Aula 1 y del Laboratorio. El humo empieza a pasar a la escalera. |
| 25 s | **Derrumbe** frente a la salida principal: la señal se pone roja y la gente recalcula su ruta hacia la salida de emergencia. |
| ~50 s | El fuego llega al pasillo y al Laboratorio del piso 2. El humo sube piso por piso. |
| 6 min | Se acaba el tiempo. |

## Dónde está cada requerimiento

### 1. Ambiente FICCT
| Requerimiento | Implementación |
|---|---|
| Edificio de 4 pisos, aulas, laboratorio, escalera | Objetos `PlantaBaja` y `PisosSuperiores` (generados con `Assets/Editor/GeneradorPlantaBaja.cs` y `GeneradorPisosSuperiores.cs`). 5 recintos por piso (Aula 1–4 y Laboratorio) + pasillo + escalera de 3 tramos. |
| Patio como punto de encuentro | `PuntoEncuentro` (45, 0, 6), en el patio al este. |
| 2 salidas, una de emergencia | Salida principal (oeste, x = 0) y salida de emergencia (este, x = 36), con `SalidasEvacuacion`. |
| Colisiones y límites | Paredes con colliders, `LimiteEscenario.cs` devuelve al jugador si sale del área. |

### 2. Personas
| Requerimiento | Implementación |
|---|---|
| 20+ personas con NavMesh en distintas aulas y pisos | 27 personas (`Personas` + `PersonasEdificio/Piso_1..4` + `PersonasEdificio/Especiales`), `NavMeshAgent` + `PersonaEvacuando.cs`. Generadas con `GeneradorPersonas.cs` y `GeneradorOficinaDecano.cs`. |
| Actividad previa a la alarma | `PersonaEvacuando`: rutina "en clase" (puntos dentro del aula) o "caminante" (pasillo → aula → pasillo → otra aula). |
| Evacúan al sonar la alarma | `GestorEmergencia.cs`: cada persona se registra sola y el gestor le ordena `Evacuar()`. |
| Velocidad y ruta variadas | Velocidad de rutina y de evacuación al azar, tiempo de reacción distinto, salida elegida por longitud real del camino en el NavMesh (70 % la más cercana) y un lugar distinto en el patio. |
| Persona desorientada | `Persona_P2_4_Aula3` (`desorientada` en `PersonaEvacuando`): no evacúa, gira en el lugar y se pinta de amarillo hasta que el jugador la guía con E (`InteraccionJugador.cs`). |

### 3. Misiones
| Requerimiento | Implementación |
|---|---|
| Salvar 3+ personas (E, te siguen) | Personas heridas (`herida` en `PersonaEvacuando`) + la desorientada. `PersonaEvacuando.SeguirA()`, `InteraccionJugador.cs`. |
| Misión extra | `PulsadorAlarma.cs` (pulsador) y `RevisarAula.cs` (revisar aula vacía), administradas por `GestorMisiones.cs` (lista en el HUD). |
| Pantalla de resultados | `PantallaResultados.cs` (`Emergencia/Resultados` + panel `HUD/PantallaResultados`). |

### 4. Nuevas implementaciones
| Requerimiento | Implementación |
|---|---|
| a) Extintor | `ExtintorRecogible.cs` (se recoge con E), `Extintor.cs` (clic izquierdo: `Physics.SphereCastAll` desde la cámara + partículas `ChorroExtintor`). `Fuego.RecibirExtintor()`: los fuegos pequeños (Aula 1, pasillo) se apagan; los grandes (Laboratorio, `grande = true`) no. |
| b) Propagación de fuego y humo + daño por humo | `Fuego.cs`: corrutina `Propagar()` que enciende a sus `vecinos`. `ZonaHumo.cs`: corrutina `Llenar()` por zona (pisos y escalera) que pasa el humo a sus vecinas. `HumoAmbiente.cs`: niebla según el humo de la zona. `DanoPorHumo.cs`: daño mayor de pie que agachado (`ControladorPrimeraPersona.EstaAgachado`). |
| c) Ruta bloqueada con NavMeshObstacle | `RutaBloqueada.cs` (`RutaBloqueada_SalidaPrincipal`): activa un `NavMeshObstacle` con Carve y un collider. `PersonaEvacuando` detecta el camino incompleto y elige otra salida. |
| d) Señales con Shader Graph + corte de luces | `Assets/Shaders/SG_SenalSalida.shadergraph` (Unlit: Color × Intensidad × parpadeo con Time/Sine), `SenalSalida.cs` (estados Normal / Emergencia / Bloqueada con `MaterialPropertyBlock`), `SenalesEdificio.cs`. `LucesEdificio.cs` corta las luces normales; `LucesAlarma.cs` deja solo las rojas de emergencia. |

## Estructura de los scripts

```
Assets/Scripts/
  ControladorPrimeraPersona.cs   movimiento, cámara, correr y agacharse
  InteraccionJugador.cs          tecla E (personas, pulsador, extintores)
  LimiteEscenario.cs             devuelve al jugador si sale del área
  Emergencia/
    GestorEmergencia.cs          inicia la emergencia y avisa a todos
    PersonaEvacuando.cs          rutina, evacuación, desorientada/herida, seguir al jugador, puntos
    EtiquetaPersona.cs           cartel flotante con nombre y puntos
    Fuego.cs, ZonaHumo.cs        fuego y humo con propagación
    HumoAmbiente.cs, DanoPorHumo.cs
    LucesEdificio.cs, LucesAlarma.cs
    SenalSalida.cs, SenalesEdificio.cs
    GestorMisiones.cs, PulsadorAlarma.cs, RevisarAula.cs
    Extintor.cs, ExtintorRecogible.cs
    RutaBloqueada.cs
    SaludJugador.cs, PantallaResultados.cs
Assets/Editor/                    herramientas del menú FICCT (no entran en la build)
Assets/Shaders/                   Shader Graph de las señales
```

### Herramientas de editor (menú FICCT)

La escena ya está armada y guardada. Estos menús sirven para regenerar partes de ella; ninguno duplica
objetos si se usa dos veces.

| Menú | Qué hace |
|---|---|
| Generar planta baja / Generar pisos superiores | Arma el edificio con los prefabs modulares de 6 m. |
| Generar luces / Conectar corte de luz | Luces normales y de emergencia; conecta el corte al evento de la alarma. |
| Generar señales | Material del Shader Graph y señales en los 4 pisos. |
| Generar personas | 20 personas nuevas, rutinas y salidas. |
| Configurar persona desorientada | Persona desorientada + interacción con E. |
| Generar misiones | Personas heridas, pulsador, zona del aula y lista del HUD. |
| Generar propagación | Fuegos vecinos, zonas de humo y daño por humo. |
| Generar extintor | Fuegos grandes, extintores, chorro y texto del HUD. |
| Generar ruta bloqueada | Derrumbe frente a la salida principal. |
| Generar pantalla de resultados | Panel de resultados y fin de partida. |
| Generar oficina del decano | Oficina del decano, decano y docentes con puntaje, carteles y Bake del NavMesh. |
| Mejorar personas | Convierte las cápsulas en monigotes (cabeza, pelo, brazos, manos, pantalón) con colores variados. |
| Generar ventanas | Ventanas rectangulares con vidrio en todas las paredes exteriores (2 por tramo de 6 m). |
| Aplicar balance | Aplica los valores de dificultad (ver abajo). |
| Build Windows | Genera el ejecutable en `Builds/Windows/`. |

## Balance

Los valores principales están en `Assets/Editor/AplicarBalance.cs` (menú **FICCT > Aplicar balance**)
y en el Inspector de cada objeto:

| Valor | Dónde | Actual |
|---|---|---|
| Daño por humo de pie (agachado: ×0.25) | `Jugador` → `DanoPorHumo` | 3.5 /s |
| Daño del fuego | `Jugador` → `SaludJugador` | 20 /s |
| Velocidad de las personas heridas al seguir | `PersonaEvacuando` (heridas) | 2.6 m/s |
| Tiempo límite | `Emergencia/Resultados` → `PantallaResultados` | 360 s |
| Rescates necesarios | `Emergencia/Misiones` → `GestorMisiones` | 3 |
| Llenado del humo | `Humo_Piso_N`, `Humo_Escalera` → `ZonaHumo` | 45 s (piso 1), 60 s (pisos 2–4), 30 s (escalera) |
| Propagación del fuego | Cada `Fuego` → `segundosParaPropagar` | 20–30 s (±25 %) |
| Derrumbe | `RutaBloqueada_SalidaPrincipal` | 20 s después de la alarma |
| Carga del extintor | `Jugador` → `Extintor` | 15 s de chorro |
