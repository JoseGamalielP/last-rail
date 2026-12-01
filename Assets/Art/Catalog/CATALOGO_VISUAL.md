# LAST RAIL — Catálogo visual

Este catálogo reúne y prepara el material visual definido en `final rail con bocetos.pptx` antes de integrarlo a las escenas del juego. Las imágenes originales permanecen intactas en `Source`; los recursos nuevos o procesados están en `Generated`; los PNG individuales listos para asignar a objetos de Unity están en `Frames`.

## Estado general

- 5 personajes: Marco, Elena, Rodrigo, granjero/comerciante e ingeniero/tecnólogo.
- 6 enemigos: infectado andante, bandido Cuervo, mutante colosal, jefe El Cuervo, Esporeador y francotirador Cuervo.
- 5 escenarios de referencia: Estación del Mercado, Campos de Trigo, Distrito Ferretero, Estación Central y Génesis.
- 5 tilesets normalizados a una cuadrícula de 16 × 16 celdas, cada celda de 64 × 64 px.
- 8 obstáculos y recogibles propios del juego.
- 6 objetos interactivos.
- Tren Fénix completo y sus 5 módulos separados.
- 7 armas/objetos de combate definidos por la presentación.
- 114 PNG individuales en `Frames`.

## Estructura

```text
Catalog/
├── Source/
│   ├── Characters/      Hojas originales extraídas del PowerPoint
│   ├── Enemies/         Hojas originales extraídas del PowerPoint
│   ├── Scenarios/       Fondos originales de los cinco niveles
│   └── Train/           Composiciones originales del Tren Fénix
├── Generated/
│   ├── Characters/      Esporeador y francotirador Cuervo
│   ├── Interactives/    Atlas de objetos interactivos
│   ├── Obstacles/       Atlas de obstáculos y recogibles
│   ├── Tilesets/        Atlases originales y versiones Normalized64
│   ├── Train/           Tren con transparencia
│   └── Weapons/         Paquetes fuente CC0
└── Frames/
    ├── Characters/      8 poses por personaje
    ├── Enemies/         8 poses por enemigo
    ├── Interactives/    Objetos separados
    ├── ObstaclesAndPickups/
    ├── Train/           Locomotora y cuatro vagones
    └── Weapons/         Selección canónica de siete objetos
```

## Personajes y enemigos

Cada carpeta contiene ocho poses individuales. Las hojas provenientes del PowerPoint fueron limpiadas para quitar títulos, etiquetas y el fondo azul oscuro.

- Personajes: `marco`, `elena`, `rodrigo`, `farmer`, `technologist`.
- Enemigos originales: `infected_walker`, `crow_bandit`, `colossal_mutant`, `the_crow_boss`.
- Enemigos creados para cubrir faltantes de la historia: `spore_enemy`, `crow_sniper`.

Las poses tienen nombres coherentes (`front_idle`, `walk_a`, `attack_a`, `hurt`, `defeated`, etc.) para facilitar la creación posterior de clips de animación.

## Escenarios y tilesets

Los cinco fondos completos están en `Source/Scenarios`. Para construcción por Tilemap existe un atlas por nivel en `Generated/Tilesets/Normalized64`:

- `tileset_level01_market.png`
- `tileset_level02_wheat_fields.png`
- `tileset_level03_hardware_district.png`
- `tileset_level04_central_station.png`
- `tileset_level05_genesis.png`

Las versiones `Normalized64` eliminan las líneas guía del atlas de concepto y empacan las piezas en una cuadrícula exacta de 1024 × 1024 px. Al importarlas en Unity deben cortarse como sprites múltiples de 64 × 64 px, sin separación ni margen.

## Objetos interactivos

En `Frames/Interactives`:

- contenedor de suministros;
- generador;
- mapa de ruta;
- estación de radio;
- banco de trabajo;
- puerta industrial energizada y cerrada.

## Obstáculos y recogibles

En `Frames/ObstaclesAndPickups`:

- barricada de calle;
- escombros de concreto;
- zona de esporas;
- portón bloqueado;
- botiquín;
- bidón de combustible;
- caja de alimentos;
- caja de piezas mecánicas.

## Tren Fénix

`Generated/Train/phoenix_train_transparent.png` contiene el tren completo con transparencia. En `Frames/Train` están separados:

- `locomotive.png`
- `medical_car.png`
- `armory_car.png`
- `passenger_car.png`
- `cargo_car.png`

## Armas y equipo

En `Frames/Weapons`:

- pistola 9 mm;
- rifle de asalto;
- rifle de francotirador;
- escopeta doble;
- granada;
- botella de combustible sin encender;
- ballesta.

La pistola, rifles, escopeta, granada y ballesta provienen de paquetes CC0 de OpenGameArt. Se conservaron los paquetes y sus archivos de licencia en `Generated/Weapons/CC0`. La botella de combustible fue creada específicamente para el estilo visual del proyecto.

Fuentes externas:

- 2D Pixel Weapons, CC0: https://opengameart.org/content/2d-pixel-weapons-0
- 2D Gun Pack, CC0: https://opengameart.org/content/2d-gun-pack
- CC0 Ranged Icons: https://opengameart.org/content/cc0-ranged-icons
- Tiny gun icons, CC0: https://opengameart.org/content/tiny-gun-icons-16x16

## Importación recomendada en Unity

- Tipo de textura: `Sprite (2D and UI)`.
- Filtro: `Point (no filter)`.
- Compresión: `None` para personajes, enemigos y HUD; puede usarse compresión ligera en fondos grandes.
- Mip Maps: desactivados para sprites 2D.
- Tilesets `Normalized64`: modo `Multiple`, celdas de 64 × 64 px.
- Mantener un mismo `Pixels Per Unit` por familia; se recomienda 64 para tilesets y ajustar personajes por altura visual dentro del escenario.

## Herramienta reproducible

`C:\Users\gmen2\LAST RAIL\Tools\Split-ArtCatalog.ps1` vuelve a generar los sprites individuales, los módulos del tren y los cinco tilesets normalizados a partir de los atlas fuente. No modifica escenas ni scripts de jugabilidad.

## Pendiente para la siguiente fase

El material visual está reunido y separado, pero todavía no se ha conectado a prefabs, Animator Controllers, Tilemaps ni escenas. Esa integración debe hacerse en la siguiente fase para poder ajustar escalas, colisiones, orden de capas y animaciones dentro de cada nivel.
