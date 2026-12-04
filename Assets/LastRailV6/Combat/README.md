# Combate e inventario de expedición · Last Rail V6

## Activación en el jugador

1. En el jugador con `PlayerController`, añade **Last Rail → Expedition Ranged Attack**. Unity añade `ExpeditionInventory` y `AudioSource` si faltan. El inventario también puede añadirse y usarse por separado.
2. En **Expedition Inventory**, deja `Capacity = 60` (unidades totales de todos los artículos). Para tener reserva desde el inicio, añade a `Initial Contents` una entrada con `Id = ammo` y `Quantity = 18`. Por defecto la reserva está vacía.
3. Configura los campos de **Expedition Ranged Attack** en el Inspector. Para conservar la configuración, aplica o guarda el componente en el prefab o instancia que decidas habilitar. La implementación no trae ninguna instancia preconfigurada.

| Campos serializados | Uso y valores iniciales |
| --- | --- |
| `shotOrigin`, `hitLayers` | Origen opcional: por defecto, centro del `Collider2D` del jugador; si no existe, posición del jugador. La máscara debe incluir las capas de enemigos **y** cobertura; por defecto excluye `Ignore Raycast`. |
| `range`, `damage`, `shotInterval` | Alcance de 7 unidades de escena, 18 puntos de daño y 0,35 s entre disparos. |
| `ammoId`, `magazineCapacity`, `initialLoaded`, `reloadSeconds` | ID `ammo` (debe coincidir con la reserva), capacidad 6, carga inicial 6 y recarga de 1,1 s. La carga inicial es independiente de la reserva. |
| `showHud`, `hudPosition` | Visible por defecto, en `(20, 122)` del lienzo de referencia de `LastRailUI` (1280 × 720). Ajusta esa posición en cada integración si coincide con otro panel. |
| `audioSource`, `audioVolume` | Fuente del jugador si no se especifica otra; multiplicador 0,65 para `PlayOneShot`. |
| `shotClip`, `impactClip`, `reloadClip` | `Reset` del Inspector propone `switch.wav`, `hit.wav` y `crate.wav`, respectivamente, desde `Assets/LastRailV6/ProductionKit/Audio/`. Si asignas a mano, arrastra esos clips existentes a los mismos campos. |

**J** dispara en la última dirección horizontal del jugador. La consulta de física 2D ignora los colliders del jugador y sus hijos, y los marcados como *Is Trigger*; el primer sólido válido en las capas seleccionadas detiene el ataque. Solo un `EnemyController` activo recibe daño; la cobertura no se destruye con `J`. Un fallo o bloqueo también gasta un cartucho.

**K** inicia la recarga. Al completarla se transfiere únicamente lo que cabe y sigue disponible en reserva, incluida una recarga parcial. No se dispara durante la recarga. La pausa congela el temporizador; perder el control o deshabilitar el componente cancela la recarga sin consumir reserva. **F** sigue a cargo de los controladores y mecanismos existentes.

## Inventario y serialización

`ExpeditionInventory.State` es un inventario de cantidades en memoria. `Count(id)` consulta existencias; `TryAdd(id, cantidad)` y `TryRemove(id, cantidad)` aplican la operación completa o devuelven `false` sin alterar el estado. Los IDs son sensibles a mayúsculas y no admiten espacios en los extremos. Las listas iniciales admiten una entrada positiva por ID; si alguna entrada es inválida o excede la capacidad total, el inventario empieza vacío y avisa en la consola.

El Inspector serializa `capacity` e `initialContents` (array de `id` y `quantity`). Para exportar o restaurar la **reserva** explícitamente desde otro sistema, usa el DTO serializable; no serialices el diccionario interno:

```csharp
using LastRailV6.Combat;
using UnityEngine;

// inventory es una referencia a ExpeditionInventory.
string json = JsonUtility.ToJson(inventory.State.Capture());
var snapshot = JsonUtility.FromJson<ExpeditionInventorySnapshot>(json);
bool restored = inventory.State.TryRestore(snapshot);
```

El JSON tiene forma `{"items":[{"id":"ammo","quantity":18}]}`. La captura es independiente del estado en vivo y está ordenada por ID. `TryRestore` valida todas las entradas y conserva el estado anterior si la lista es inválida. La capacidad la decide el destino; la captura no incluye la carga del arma ni el temporizador.

## Alcance y verificación

- Sin escritura de archivos de guardado, `PlayerPrefs` ni enlaces a la campaña. Al crear otra instancia del jugador (por ejemplo, al reintentar con recarga de escena), se aplica de nuevo la configuración inicial. Los suministros y recuentos de misión siguen siendo independientes.
- El único cambio fuera de esta carpeta es la dirección de mirada que expone `PlayerController`. No se modificaron escenas, controladores de misión ni la IA de `EnemyController`.
- Verificación estática: compilación con Roslyn de los scripts de juego contra las referencias del proyecto, con y sin `UNITY_EDITOR`; comprobación de los tres WAV y sus `AudioImporter`. Unity no se ejecutó. Queda pendiente la prueba en juego del HUD, audio y colisiones con la máscara y origen elegidos en cada escena.
