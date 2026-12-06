# ASCII Engine Godot

Glyph Engine es un addon C# para Godot 4.4.1 .NET. Convierte PNG transparentes y hojas de sprites en recursos de glifos y los dibuja con instancias 2D.

## Vista previa

![Ciclo de caminata con los sprites originales a la izquierda y el render de Glyph Engine a la derecha](docs/glyph-walk-comparison.gif)

Ciclo de 24 fotogramas convertido y dibujado en Godot 4.4.1 .NET. El modelo base es de Quaternius y se distribuye bajo CC0 1.0. [Universal Base Characters](https://quaternius.com/packs/universalbasecharacters.html)

## Instalación

1. Clona este repositorio privado con tu cuenta de GitHub.
2. Copia la carpeta `addons/glyph_engine` a la raíz del proyecto Godot .NET que lo va a usar.
3. En el `.csproj` del proyecto anfitrión, activa `<ImplicitUsings>enable</ImplicitUsings>` si todavía no está activo. Compila el proyecto antes de activar **Glyph Engine** en **Proyecto → Ajustes del proyecto → Plugins**.
4. Abre **Glyph Engine** en el panel inferior del editor.

## Uso

- Para una imagen estática, abre un PNG, ajusta resolución y densidad o pulsa **Sugerir ajustes**, y guarda un `.tres`. Asigna el recurso a **Asset** en un nodo `GlyphRenderer2D`.
- Para una animación, activa **Hoja de sprites** e indica columnas, filas, márgenes y separación. La lectura avanza de izquierda a derecha por filas. Puedes elegir un rango, ajustar FPS, estabilidad y pivote, y comparar ambas vistas con la barra de fotogramas.
- Guarda la animación como `.tres` y asígnala a **Animation** en un nodo `GlyphAnimationPlayer2D`. Usa **Abrir animación…** y **Reimportar y guardar** para actualizarla tras editar el PNG original.
- Los recursos guardados incluyen su atlas y se pueden ejecutar sin el PNG de origen. Si vas a reimportarlos, mantén el PNG en su ruta original.

## Licencia y créditos

Glyph Engine se distribuye bajo la [licencia MIT](LICENSE). Al redistribuir el addon o partes sustanciales de su código, incluye el aviso de copyright de Bruno (`bruno51194`) y el texto de la licencia. La carpeta `addons/glyph_engine` lleva su propia copia de `LICENSE` para que el aviso acompañe al addon cuando se instale en otro proyecto.

Si usas Glyph Engine para crear recursos, se agradece esta mención en los créditos, la documentación o la página del proyecto.

> Creado con Glyph Engine para Godot, de Bruno (bruno51194).
