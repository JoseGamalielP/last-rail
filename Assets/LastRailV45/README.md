# Regresión visual V45

La utilidad comprueba las escenas guardadas del Mercado, Campos de Trigo, Barrio de Hardware, Central, Génesis, Tren Fénix y Menú Principal. La auditoría abre copias de vista previa; no guarda escenas ni toca la jerarquía abierta. La captura carga copias en Play y restaura la escena de arranque de Play al terminar.

## Comandos

- **`LAST RAIL > V45 > Validar estructura`**: auditoría sin entrar en Play. Comprueba Build Settings, cámaras, scripts faltantes y componentes esperados por tipo de escena. En estaciones valida jugador, seguimiento de cámara, terreno, interiores, parallax y misión; en tren, el controlador y sus referencias.
- **`LAST RAIL > V45 > Capturar regresión en Play`**: primero genera la auditoría; si pasa, entra y sale de Play automáticamente. Antes de ejecutarlo, selecciona **Game > 1280×720** como resolución fija. Deja la pestaña Game visible y enfocada, sin pulsar teclas ni mover el ratón sobre la vista durante la captura. Puedes cancelar con Stop.

En PowerShell, desde la raíz del proyecto:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe'
$project = (Get-Location).Path

# Solo estructura: devuelve un código distinto de cero si falla la auditoría.
& $unity -batchmode -nographics -quit -projectPath $project -executeMethod LastRailV45Regression.ValidateStructure -logFile "$project\V45-Estructura.log"

# Captura gráfica: usa la resolución de Game ya configurada. Deja abierto el editor al terminar.
& $unity -projectPath $project -executeMethod LastRailV45Regression.CapturePlay -logFile "$project\V45-Play.log"
```

Si el proyecto ya está abierto, usa los comandos de menú en ese editor.

## Evidencias

Cada ejecución escribe en `Verificacion_V45/<fecha-UTC>-estructura/` o `Verificacion_V45/<fecha-UTC>-play/`, fuera de `Assets`. `Estructura.tsv` registra la auditoría. `Play.tsv` registra coordenadas, PNG y estado final; una ejecución completa sin fallos produce **27 PNG** de 1280×720, con el HUD de Game:

| Etiqueta | Puntos | Qué acredita |
| --- | --- | --- |
| `ENCUADRE_NATIVO` | Aparición de cada estación, portada del menú y tren detenido | Encuadre al cargar la escena |
| `NAVEGACION` | Avance de al menos 2 unidades con `D` desde la aparición de cada estación | Respuesta local del jugador con física y seguimiento de cámara; si no llega, registra `FAIL` y sigue con las tomas visuales |
| `CAMARA_POSICIONADA` | 25%, 50% y 75% del recorrido horizontal útil de la cámara de cada estación | Comparación visual a posiciones equivalentes; solo se mueve la cámara, no el jugador |

Las escenas se cargan directamente para obtener puntos comparables. La ejecución no inicia una partida, no interactúa con el menú o tren y no prueba transiciones, misiones ni una ruta completa. La captura no modifica el guardado de campaña.
