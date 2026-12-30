# Turismo7 3.1.0 · Instalación y partidas

[Português](GUIA.md) · [English](GUIDE.md) · [Español](GUIA.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Instalación y partidas](GUIA.es-ES.md) · [Imagen y rendimiento](RENDIMIENTO.md) · [Shaders](SHADERS.es-ES.md) · [Online experimental](ONLINE.es-ES.md)

[Turismo7-3.1.0-Windows-x64.zip](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.0/Turismo7-3.1.0-Windows-x64.zip) · [SHA-256](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.0/Turismo7-SHA256.txt)

```powershell
Get-FileHash .\Turismo7-3.1.0-Windows-x64.zip -Algorithm SHA256
```

`659eef812c0ab45178f0abee80c35f236b3f9bb11f94609000de841095ef6c51`

## Instalación y recuperación

1. Extrae el paquete completo en una carpeta nueva con permisos de escritura. Mantén separadas las instalaciones anteriores. Compara el resultado de Get-FileHash del ZIP con el archivo SHA-256 externo.
2. Usa Windows x64 y un controlador actualizado con Vulkan 1.3 y soporte de presentación. El relay local requiere .NET 10 x64. DLSS requiere hardware NVIDIA compatible y los componentes disponibles. No se garantiza una cantidad mínima de VRAM ni una tasa de fotogramas.
3. Abre Turismo7.exe, selecciona Español de España e indica la carpeta de tu copia legítima de GT7 en Instalación. Espera a que termine la preparación y revisa la versión detectada. La referencia local es CUSA24769 1.73. El paquete no contiene juego, credenciales, partidas ni cachés personales.
4. Para usar tu progreso, cierra el juego y los lanzadores. Guarda una copia externa de user/savedata. Copia únicamente la carpeta del título correspondiente a user/savedata en la instalación vacía. Nunca sobrescribas progresos más recientes. Comprueba identidad, garaje y créditos. Restaura solo con el juego cerrado y tras verificar la copia.


Guarda perfiles de gráficos, mando, teclado y volante por separado o exporta **Todos los ajustes** en un JSON. Exporta los ajustes actuales antes de importar. Reinicia y verifica ejes, pedales, cambio y resolución. Guarda la partida por separado.

## Primer inicio

En **F2 → Instalación**, selecciona tus archivos de GT7 (CUSA24769 o CUSA24767, actualización 1.71 o 1.73), módulos del sistema y fuentes. Completa la preparación y pulsa Play. Deja desactivado el menú de depuración. En **About → Launcher language** elige español, portugués o inglés. El idioma del juego se configura aparte. Abre el gestor de cámaras con F4. Con solo `trophy00.trp` puedes jugar sin trofeos.

## Actualizar y recuperar

Cierra GT7 y selecciona el ZIP y la suma de la misma versión en las actualizaciones del launcher. Comprueba la copia de seguridad en `update/zip-…/player-data/`. Volver a la versión anterior conserva el progreso actual. Si el launcher no arranca, usa `update/Turismo7-Recovery.exe` si está disponible.

## Online, contenido y asistencia

En Online, aloja una partida y crea una invitación privada. El invitado debe usar la misma versión de Turismo7 y versión del juego y unirse mediante invitación. Mantén el código en privado. Comprueba conexión y latencia, abre el lobby del juego, crea una sala y confirma su visibilidad en el otro PC. Retira filtros incompatibles. Prueba entrada, salida de carrera, tráfico, reconexión y cierre. La conexión del lanzador no confirma la visibilidad de la sala. Falta probar entre redes.

La tienda no disponible devuelve una cancelación. No se generan compras, autorizaciones ni créditos de pago. Usa Power Pack solo con contenido autorizado. Sophy requiere tus propios archivos compatibles. Faltan pruebas de Sophy 3.0 y del progreso de Power Pack. Ante pantalla negra, fallo de shaders o pérdida del dispositivo, conserva stdout.log, stderr.log, setup.log y CSV antes de reiniciar. Anota circuito, coche, hora y última acción.
