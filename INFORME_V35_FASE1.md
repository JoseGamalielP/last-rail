# LAST RAIL 3.5.0 · Introducción cinematográfica

**Resultado:** Nueva partida conserva la confirmación de sobrescritura, guarda el estado inicial y abre `IntroduccionCinematica`. Comenzar y Omitir confirmado cargan Mercado sin volver a inicializar la campaña. Si el proceso termina durante la introducción, Continuar restaura el punto inicial en Mercado.

## Arte y edición

`historia/` contiene nueve PNG de 1672 × 941, todos con controles y narración impresos. Los sufijos de archivo **no** son el orden narrativo. Correspondencia verificada visualmente:

| Pantalla | Archivo original, sufijo | Ilustración |
|---|---|---|
| 01 | -1 | Convoy completo en la estación |
| 02 | -7 | Ciudad a oscuras y subestación |
| 03 | -5 | Refugio urbano e infectados |
| 04 | -3 | Vías, viaducto y colonias |
| 05 | -9 | Tren Fénix sobre el puente |
| 06 | -6 | Marco en la cabina |
| 07 | -4 | Cinco destinos ilustrados |
| 08 | -8 | Marco ante el mapa y los suministros |
| 09 | -2 | Llegada al Mercado |

Se recuperaron franjas panorámicas libres de interfaz y se reencuadraron los dos retratos para conservar los rostros. El fondo de borde a borde y la ventanilla central usan la misma ilustración; la segunda conserva su proporción y mantiene visible el convoy. No se recuperaron píxeles del paisaje que estaban ocultos tras el diseño original. En el mapa se conservan las ilustraciones de las estaciones; vía, marcadores y etiquetas se componen por separado.

Se extrajeron insignia, flechas, remache, placas y texturas de los botones. Los interiores de los marcos se reconstruyeron con muestras limpias; la esquina narrativa tapada por Continuar se reconstruyó por simetría. Los controles utilizan nueve cortes y tintes de Unity para sus estados. La tipografía dinámica es LiberationSans SDF, no la fuente impresa del concepto. Se verificaron los glifos `áéíóúñ¿` en el atlas. No se incorporó audio; `onSlideShown` queda disponible en el Inspector.

## Archivos

- `Assets/Scenes/IntroduccionCinematica.unity`: cámara, Canvas, Input System, botones y confirmación editables.
- `Assets/LastRailV35/Art/Cinematics/01.png` a `09.png`; `Art/UI/{Insignia,Primario,Secundario,Panel,Placa,Flecha,Remache}.png`.
- `Assets/LastRailV35/Data/Introduccion.asset`: textos, ilustraciones, tiempos, zoom, desplazamientos y visibilidad por pantalla.
- `Assets/LastRailV35/Prefabs/MapaFerroviario.prefab`: cinco estaciones con estados bloqueada, disponible, actual y completada.
- `Assets/Scripts/Cinematics/{CinematicController,CinematicSequence,CampaignRouteMap}.cs`; `Assets/Editor/LastRailV35CinematicBuilder.cs` y `LastRailV35CinematicProbe.cs`.
- Modificados: `LastRailCampaign.cs` (destino de Nueva partida), `ProjectSettings/EditorBuildSettings.asset` (escena añadida), `ProjectSettings/ProjectSettings.asset` (versión), `LastRailV34Probe.cs` (salida separada de la regresión).
- Respaldo comprobado antes de editar: `../Respaldo_pre_V35.zip`. La comparación binaria con el respaldo conservó los originales de `historia`, los personajes y las siete escenas anteriores.

## Verificación

- **Play Mode, Unity 6000.3.23f1:** compilación y prueba final con salida 0. Se enviaron eventos de teclado y ratón sintéticos al Input System. Se verificaron raycasts y recepción de `Button.onClick`, escritura/completado, retroceso, las nueve páginas, contador, visibilidad del mapa, pulsaciones durante transición, cancelar y confirmar omisión, Comenzar, continuar y confirmar sobrescritura. El EventSystem recibe puntero; el controlador procesa el teclado sin duplicar Submit. Registro: `Verificacion_V35/pruebas.txt`.
- **Visual:** `Verificacion_V35/01.jpg` a `09.jpg` son capturas de la cámara con el Canvas durante Play a 1920 × 1080. `08-1366.jpg` y `08-4x3.jpg` muestran la página de narración larga a 1366 × 768 y 1024 × 768. Son renderizados de Unity, no pruebas en monitores físicos. La composición se centra y conserva proporciones en 4:3.
- **Persistencia entre procesos:** una ejecución salió desde la introducción con un guardado válido; una segunda pulsó Continuar desde el menú, entró directamente a Mercado, completó las cinco estaciones y obtuvo el final Héroe. Registros: `Verificacion_V35/Regresion/seed1.tsv` y `campaign1.tsv`. Se utilizó la clave QA aislada de V3.4.
- **Incidencias:** el primer batch encontró el editor abierto. Durante la validación, algunas pulsaciones sintéticas demasiado breves no se registraron consistentemente; se comprobó después la recepción efectiva de cada clic. No se generó ni se probó un ejecutable Windows independiente.

## Prueba manual

Abrir `MenuPrincipal.unity` en Play y seleccionar Nueva partida. Si existe progreso, confirmar su sustitución sólo si se desea reemplazarlo. Espacio/Enter completan la narración o avanzan; las flechas navegan; Escape abre la confirmación de omisión. En la novena página, Comenzar conduce al Mercado. Para cambiar el contenido editar `Introduccion.asset`; para cambiar el diseño, abrir la escena. El comando `Tools > LAST RAIL > V3.5 > Preparar introducción` conserva una escena ya existente. La validación batch se repite con `-batchmode -force-d3d11 -lr34QA -executeMethod LastRailV35CinematicProbe.Run` sin `-quit`.
