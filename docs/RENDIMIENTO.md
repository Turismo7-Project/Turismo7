# Turismo7 3.1.0 · Imagen y rendimiento

[Português](DESEMPENHO.md) · [English](PERFORMANCE.md) · [Español](RENDIMIENTO.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Instalación y partidas](GUIA.es-ES.md) · [Imagen y rendimiento](RENDIMIENTO.md) · [Shaders](SHADERS.es-ES.md) · [Online experimental](ONLINE.es-ES.md)

## Ajustes e imagen

Empieza con Automático en Vista general. En equipos modestos prueba Rendimiento o Equilibrado. Compara Calidad, Ultra, Fidelidad y Fidelidad+ por separado. Personalizado permite ajustes individuales. Comprueba Imagen tras aplicar los cambios. Se conserva Fidelidad. Fidelidad+ requiere comparación visual y puede aumentar el uso de VRAM. No se han verificado trazado de rayos, equivalencia con PS5 Pro ni un motor TGE independiente.

Comprueba resolución y proporción. En 2560 × 1080 prueba resolución nativa sin reconstrucción y después FSR y DLSS si son compatibles. Los menús pueden usar un panel 16:9. Comprueba textos, bordes, HUD, espejos y regreso de las recompensas. Compara las altas luces SDR al sol y en túneles. Para HDR revisa Windows, pantalla y juego. Guarda perfiles de teclado, mando, volante y gráficos. Exporta Todos los ajustes a JSON, cambia un valor, importa y reinicia. Comprueba pedales, cambio y ejes tras reconectar el volante.


## Shaders, rendimiento y Benchmark

Mantén la caché automática. El primer inicio puede compilar más pipelines. El catálogo no garantiza la cobertura de todos los coches y circuitos. Evita copiar cachés entre GPU o controladores. Registra el primer inicio y repite sin vaciar la caché. Cambia un parámetro cada vez. Se retiró la traducción experimental de lecturas dinámicas del shader 0xcc0cbf1a tras fallos de GPU. Falta identificar la instrucción causante.

Inicia el monitor opcional antes del juego con el comando siguiente. Usa -Hardware para muestras adicionales de CPU y motores de GPU cada tres segundos o -Last tras cerrar para analizar el último CSV. Ctrl+C detiene el monitor. Los registros locales pueden contener rutas e identificadores. Elimina los datos privados antes de compartirlos.

El informe de launcher/Benchmark mide fotogramas distintos del juego sin contar los generados. Separa sesión completa y carrera. Un asterisco indica una posible demostración. El monitor guarda P50, P95, P99, 1% Low y 0,1% Low en logs/Homologacao. Los dos últimos usan la media de los tiempos más lentos. Los picos incluyen pausas. La memoria registrada por Vulkan no mide el uso total de la GPU. Compara eventos, clima, cámara, equipo, piloto, controlador y caché equivalentes.


Ejecuta el monitor desde la carpeta del programa antes de GT7. Compara dos sesiones con el mismo circuito, clima, cámara, límite de FPS y caché ya preparada.

```powershell
powershell.exe -NoProfile -File .\tools\validation\Monitor-RC.ps1
```

Usa `-Last` para el último informe y `-Hardware` para contadores opcionales. Un campo vacío indica datos no disponibles. Con FPS medios similares, busca un 1% Low mayor y un P99 en ms menor.

## Elegir el perfil

Para equipos modestos prueba Rendimiento y luego Equilibrado. Fidelidad conserva el aspecto de referencia. Compara Fidelidad+ en lluvia y de noche. Cambia una opción cada vez en Personalizado. Comprueba las sombras lejanas, el filtrado del asfalto y los reflejos con el mismo coche y cámara.

En AMD y NVIDIA empieza con Vulkan 1.3 y resolución nativa. FSR requiere sus componentes según el modo. DLSS Super Resolution requiere una RTX compatible. Compara la nitidez a la misma resolución de salida. Mide primero sin generación de fotogramas. Calibra HDR por separado.
