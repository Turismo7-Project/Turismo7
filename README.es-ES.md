<p align="center"><img src="assets/turismo7/wordmark.png" alt="Turismo7" width="540"></p>

# Turismo7 3.1.6

[Português](README.pt-BR.md) · [English](README.md) · [Español](README.es-ES.md) · [Docs](docs/README.md) · [3.1.6](docs/RELEASE-3.1.6.md)

![Turismo7 · Launcher](assets/turismo7/launcher-3.1.0.png)

[Instalación y partidas](docs/GUIA.es-ES.md) · [Imagen y rendimiento](docs/RENDIMIENTO.md) · [Shaders](docs/SHADERS.es-ES.md) · [Online experimental](docs/ONLINE.es-ES.md)

**[Descargar Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.6/Turismo7-3.1.6-Windows-x64.zip)** · [SHA-256](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.6/Turismo7-SHA256.txt) · [Versión estable](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.6)

**Novedades de la versión 3.1.6** · Personaliza **Overlay T7** y usa Ctrl + F8 para alternar su visibilidad. Ctrl + F busca ajustes en Pantalla y Gráficos. Compara perfiles, exporta informes y configura el archivo de copias automáticas. La RV sigue siendo experimental.

**Novedades de la versión 3.1.5** · Pequeñas correcciones y mejor ajuste del tamaño de los controles. El contador de FPS ahora se llama **Overlay T7**. Gráficos agrupa los retrovisores del monitor, las partículas y un selector Vulkan de tres modos que conserva las preferencias anteriores. La RV sigue siendo experimental.

**Novedades de la versión 3.1.4** · Barra horizontal de Turismo7 con opacidad ajustable y temperatura de CPU mediante LibreHardwareMonitor u OpenHardwareMonitor, comparación de sesiones, sombras de mayor alcance, copias verificadas y calibración de pedales. La RV de OpenXR es experimental y se activa en Pantalla. Los retrovisores ampliados y la resolución adaptativa de partículas en el monitor también son experimentales.

**Novedades de la versión 3.1.3** · Ajusta la nitidez de texturas por perfil y los reflejos de pista y coches por separado en Personalizado. Las opciones experimentales de Vulkan y NVIDIA están desactivadas por defecto. Se conserva el volante T7 con diagramas opcionales por modelo.

**Graphics+** reúne los controles de imagen y rendimiento en la pestaña Gráficos. Empieza con **Equilibrado** o elige **Personalizado** para ajustar cada efecto.

**Un único ZIP de Windows x64** reúne los modos individual, anfitrión e invitado. Comprueba la suma SHA-256 y extrae el paquete en una carpeta nueva. Abre Turismo7.exe y selecciona tu propia instalación de GT7. No se incluyen el juego ni cachés personales.

- **Imagen y rendimiento.** Rendimiento, Equilibrado, Fidelidad, Ultra y Personalizado controlan sombras, reflejos y público. Equilibrado y Fidelidad usan MLAA a resolución nativa. La actualización corrige el recorte ultrapanorámico en Fidelidad y ajusta la caché y el filtrado de texturas.
- **Benchmark.** FPS del juego, mínimos del 1 % y 0,1 %, tiempos por fotograma, percentiles y picos. Excluye los fotogramas generados y señala posibles secuencias de demostración.
- **Perfiles y progreso.** Exportación conjunta de mando, teclado, volante y gráficos, restauración, protección de perfiles al actualizar y mejoras de persistencia en GT Auto.
- **Launcher.** Fondo panorámico T7, inicio transparente y cambio entre español, portugués e inglés.
- **Online experimental.** Invitaciones privadas, reconexión, diagnóstico de red y última búsqueda por jugador. No incluye relay público. Falta validar la visibilidad de salas y las carreras entre redes distintas.

**Límites.** Las pruebas locales y el transporte simulado no validan toda la API en el juego. Los diagnósticos de 0xcc0cbf1a y 0x40d317f7 no confirman una solución definitiva. No se garantizan mejoras de FPS ni compatibilidad universal con Sophy 3.0 y Power Pack.

## Primera carrera

1. Usa Windows x64 y un controlador Vulkan 1.3 actualizado. En F2 abre Instalación, configura el juego y comprueba la versión detectada.
2. Selecciona Equilibrado en Gráficos. Para comparar el rendimiento, usa el mismo circuito, cámara y clima.
3. Guarda los controles, comprueba los pedales y pulsa Play. La primera carga puede preparar más shaders. Abre el gestor de cámaras con F4.

## AMD y NVIDIA

Prueba primero la resolución nativa y después FSR con los componentes compatibles. DLSS requiere una GeForce RTX compatible. Mide el rendimiento sin generación de fotogramas antes de comparar métodos.

## Actualización y soporte

Guarda perfiles de gráficos, mando, teclado y volante por separado o exporta **Todos los ajustes** en un JSON. Exporta los ajustes actuales antes de importar. Reinicia y verifica ejes, pedales, cambio y resolución. Guarda la partida por separado. Con el juego cerrado, copia `user/savedata` antes de actualizar. Si falla una carrera, conserva los registros y el CSV e indica GPU, controlador, versión de GT7, coche y circuito. Elimina datos privados.

[ms-fastt](https://github.com/ms-fastt) · [YouTube](https://www.youtube.com/@Turismo7Project) · [Discord](https://discord.gg/NHk2HPk5xw) · [Contribuir](CONTRIBUTING.md) · [Autores](AUTHORS.md) · [Licencia](LICENSE) · [Avisos](THIRD_PARTY_NOTICES.md)
