# Turismo7 3.1.0 RC2 · Guía de validación

**Pruebas locales en Windows x64.** La versión pública sigue siendo la 3.0.0. Esta candidata aún requiere validación práctica.

## Instalación y recuperación

1. Extrae el paquete completo en una carpeta nueva con permisos de escritura. Mantén separadas las instalaciones anteriores. Compara el resultado de Get-FileHash del ZIP con el archivo SHA-256 externo.
2. Usa Windows x64 y un controlador actualizado con Vulkan 1.3 y soporte de presentación. El relay local requiere .NET 10 x64. DLSS requiere hardware NVIDIA compatible y los componentes disponibles. No se garantiza una cantidad mínima de VRAM ni una tasa de fotogramas.
3. Abre Turismo7.exe, selecciona Español de España e indica la carpeta de tu copia legítima de GT7 en Instalación. Espera a que termine la preparación y revisa la versión detectada. La referencia local es CUSA24769 1.73. El paquete no contiene juego, credenciales, partidas ni cachés personales.
4. Para usar tu progreso, cierra el juego y los lanzadores. Guarda una copia externa de user/savedata. Copia únicamente la carpeta del título correspondiente a user/savedata en la instalación vacía. Nunca sobrescribas progresos más recientes. Comprueba identidad, garaje y créditos. Restaura solo con el juego cerrado y tras verificar la copia.

## Ajustes e imagen

Empieza con Automático en Vista general. En equipos modestos prueba Rendimiento o Equilibrado. Compara Calidad, Ultra, Fidelidad y Fidelidad+ por separado. Personalizado permite ajustes individuales. Comprueba Imagen tras aplicar los cambios. Se conserva Fidelidad. Fidelidad+ requiere comparación visual y puede aumentar el uso de VRAM. No se han verificado trazado de rayos, equivalencia con PS5 Pro ni un motor TGE independiente.

Comprueba resolución y proporción. En 2560 × 1080 prueba resolución nativa sin reconstrucción y después FSR y DLSS si son compatibles. Los menús pueden usar un panel 16:9. Comprueba textos, bordes, HUD, espejos y regreso de las recompensas. Compara las altas luces SDR al sol y en túneles. Para HDR revisa Windows, pantalla y juego. Guarda perfiles de teclado, mando, volante y gráficos. Exporta Todos los ajustes a JSON, cambia un valor, importa y reinicia. Comprueba pedales, cambio y ejes tras reconectar el volante.

## Shaders, rendimiento y Benchmark

Mantén la caché automática. El primer inicio puede compilar más pipelines. El catálogo no garantiza la cobertura de todos los coches y circuitos. Evita copiar cachés entre GPU o controladores. Registra el primer inicio y repite sin vaciar la caché. Cambia un parámetro cada vez. Se retiró la traducción experimental de lecturas dinámicas del shader 0xcc0cbf1a tras fallos de GPU. Falta identificar la instrucción causante.

Inicia el monitor opcional antes del juego con el comando siguiente. Usa -Hardware para muestras adicionales de CPU y motores de GPU cada tres segundos o -Last tras cerrar para analizar el último CSV. Ctrl+C detiene el monitor. Los registros locales pueden contener rutas e identificadores. Elimina los datos privados antes de compartirlos.

El informe de launcher/Benchmark mide fotogramas distintos del juego sin contar los generados. Separa sesión completa y carrera. Un asterisco indica una posible demostración. El monitor guarda P50, P95, P99, 1% Low y 0,1% Low en logs/Homologacao. Los dos últimos usan la media de los tiempos más lentos. Los picos incluyen pausas. La memoria registrada por Vulkan no mide el uso total de la GPU. Compara eventos, clima, cámara, equipo, piloto, controlador y caché equivalentes.

## Online, contenido y asistencia

En Online, aloja una partida y crea una invitación privada. El invitado debe usar la misma RC y versión del juego y unirse mediante invitación. Mantén el código en privado. Comprueba conexión y latencia, abre el lobby del juego, crea una sala y confirma su visibilidad en el otro PC. Retira filtros incompatibles. Prueba entrada, salida de carrera, tráfico, reconexión y cierre. La conexión del lanzador no confirma la visibilidad de la sala. Falta probar entre redes.

La tienda no disponible devuelve una cancelación. No se generan compras, autorizaciones ni créditos de pago. Usa Power Pack solo con contenido autorizado. Sophy requiere tus propios archivos compatibles. Faltan pruebas de Sophy 3.0 y del progreso de Power Pack. Ante pantalla negra, fallo de shaders o pérdida del dispositivo, conserva stdout.log, stderr.log, setup.log y CSV antes de reiniciar. Anota circuito, coche, hora y última acción.

## Novedades y límites

Paquete unificado de Windows e invitado, perfiles portátiles, mejoras de persistencia, Benchmark, tres idiomas y recuperación de sesión. RC2 protege los perfiles, reduce la frecuencia de escritura de telemetría y analiza picos. Juego, servicios, periféricos físicos y rendimiento aún requieren validación. Consulta AUTHORS.md, LICENSE, THIRD_PARTY_NOTICES.md y licenses para créditos y licencias.

```powershell
powershell.exe -NoProfile -File .\tools\validation\Monitor-RC.ps1
```

## RC2

El perfil Automático limita los hilos de precarga según CPU y memoria local de GPU. El informe incluye P50, P95, P99, 0,1% Low y picos superiores a 100 ms. Con -Hardware, la memoria dedicada del proceso depende de los contadores de Windows. Los campos vacíos indican datos no disponibles.
