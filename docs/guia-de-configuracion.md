# Guía de configuración de Glyph Engine

Abre el panel inferior **Glyph Engine** en Godot. Las vistas **Original** y **Glifos** muestran la fuente y el resultado. La línea de estado indica el tamaño de la cuadrícula, el número de fotogramas o qué ajuste impide convertir la imagen.

## Imagen y conversión

| Control | Qué hace |
| --- | --- |
| **Abrir PNG…** | Carga una imagen estática o una hoja de sprites. La conversión conserva la transparencia. Admite hasta 16 megapíxeles. |
| **Resolución** | Define el número de celdas del lado más largo de la imagen o del fotograma, entre 1 y 256. El otro lado se calcula según la proporción. Una imagen de 1536 × 1024 a resolución 100 produce aproximadamente 100 × 67 glifos. |
| **Densidad** | Ajusta cuánta tinta busca el conversor en cada celda. Va de 0,1 a 2. Un valor alto suele dar glifos más llenos. El tamaño de la cuadrícula sigue dependiendo de la resolución. |
| **Sugerir ajustes** | Prueba combinaciones de resolución y densidad al tamaño actual de la vista previa. En una hoja de sprites analiza hasta tres fotogramas del rango y aplica una combinación a toda la secuencia. Puedes retocar los valores sugeridos. |
| **Hoja de sprites** | Divide el PNG en fotogramas del mismo tamaño. Desactiva esta opción para convertir toda la imagen en un recurso estático. |
| **Guardar recurso…** | Exporta un `.tres` dentro del proyecto Godot. Guarda un `GlyphAsset` para una imagen estática o un `GlyphAnimation` para una hoja de sprites. |

Compara la conversión al tamaño al que se verá en el juego. Una cuadrícula más fina puede perder legibilidad si los trazos terminan siendo demasiado pequeños en pantalla. Empieza con **Sugerir ajustes** y revisa cómo se leen la silueta y los contornos con la escala prevista.

## Corte de la hoja de sprites

| Control | Qué hace |
| --- | --- |
| **Columnas** y **Filas** | Describen la cuadrícula completa. La lectura avanza de izquierda a derecha y luego baja a la fila siguiente. |
| **Margen X / Y** | Ignora píxeles en los bordes exteriores. X se aplica a izquierda y derecha. Y se aplica arriba y abajo. |
| **Separación X / Y** | Ignora los píxeles entre columnas y filas contiguas. Si las celdas están pegadas, deja ambos valores en 0. |
| **Inicio** | Elige el primer fotograma, contando desde 1. En una hoja de 6 columnas, la segunda fila empieza en el fotograma 7. |
| **Cantidad (0 = resto)** | Limita cuántos fotogramas se importan desde **Inicio**. Con 0 se importa el resto de la hoja dentro de los límites del addon. |

Después de descontar márgenes y separaciones, el ancho debe ser divisible por las columnas y el alto por las filas. El addon admite hasta **128 fotogramas útiles** y **un millón de celdas de glifos** por animación.

## Movimiento y vista previa

| Control | Qué hace |
| --- | --- |
| **FPS** | Fija la velocidad de reproducción entre 1 y 60 fotogramas por segundo. La duración del bucle es la cantidad de fotogramas dividida por los FPS. |
| **Estabilidad** | Favorece conservar el glifo del fotograma anterior si sigue encajando con la imagen. Va de 0 a 1. Con 0 se desactiva esa preferencia. Si al subirla se apagan detalles en movimiento, baja el valor y vuelve a comparar. |
| **Pivote X / Y** | Define el anclaje del fotograma. `(0, 0)` es la esquina superior izquierda y `(1, 1)` la inferior derecha. `(0,5; 1)` sitúa el pivote en el centro del borde inferior. Ajusta Y a la altura de los pies si la hoja tiene espacio transparente debajo. |
| **Guía de suelo** | Muestra una línea a la altura del pivote y una marca en su posición, en ambas vistas. Es una ayuda visual del editor. |
| **Pausar / Reproducir** | Detiene o reanuda las dos vistas al mismo tiempo. |
| **Anterior**, **Siguiente** y barra de fotogramas | Pausan la reproducción y permiten examinar la misma pose en ambas vistas. El contador indica el fotograma actual y el total. |

Para reproducir el ejemplo de la caminata del README, usa **6 columnas, 4 filas, Inicio 1, Cantidad 24 y 24 FPS**, con márgenes y separación en 0. La captura usa resolución 100, densidad 2 y estabilidad 0,35. Si preparas varias direcciones para un personaje, comparte los ajustes y el pivote para que su tamaño y su apoyo coincidan al girar.

## Volver a abrir y reimportar

- **Abrir animación…** carga un `GlyphAnimation` que tenga ajustes de importación guardados. Recupera la ruta al PNG, el corte, los ajustes de conversión, los FPS y el pivote. La vista previa se reconstruye desde la fuente.
- **Reimportar y guardar** vuelve a leer el PNG de origen y actualiza el `.tres` en la misma ruta. Úsalo después de actualizar el PNG o de retocar los ajustes de una animación guardada.
- Conserva el PNG en su ruta para poder reimportar. El `.tres` ya guardado incluye el atlas y los datos de los glifos necesarios para mostrarlo en el juego.

## Usar el recurso en una escena

| Nodo y propiedad | Qué hace |
| --- | --- |
| `GlyphRenderer2D` · **Asset** | Dibuja el `GlyphAsset` estático. |
| `GlyphAnimationPlayer2D` · **Animation** | Reproduce en bucle el `GlyphAnimation` asignado y coloca su pivote en el origen del nodo. |
| **Cell Size** | Cambia el tamaño local de cada celda en la escena. La cuadrícula del recurso sigue siendo la misma. |
| `GlyphAnimationPlayer2D` · **Playing** | Activa el avance de la animación. Puedes desactivarlo para mostrar la pose actual sin avanzar. |
