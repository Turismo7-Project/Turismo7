# Turismo7 3.1.0 · Shaders

[Português](SHADERS.pt-BR.md) · [English](SHADERS.md) · [Español](SHADERS.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Instalación y partidas](GUIA.es-ES.md) · [Imagen y rendimiento](RENDIMIENTO.md) · [Shaders](SHADERS.es-ES.md) · [Online experimental](ONLINE.es-ES.md)

El modo Automático limita las tareas simultáneas de precarga según la CPU y la memoria local de la GPU. Evita transferir cachés entre controladores.

Un shader es un programa de la GPU. Un pipeline combina programas y estado gráfico. Llegar a 661/661 durante la traducción solo completa esa etapa.

## Modos de preparación

- **Automático** reutiliza resultados compatibles y prepara entradas nuevas.
- **Todos los pipelines conocidos** revisa los registros existentes al arrancar. Puede tardar más.
- **Bajo demanda** omite la preparación inicial. Puede haber pausas al ver efectos nuevos.
- **Completo en el menú** requiere pulsar Iniciar en el launcher desde el menú del juego. Pausa antes de correr.
- **Catálogo de vehículos y circuitos** es experimental. Espera en el mapa mundial sin seleccionar coches. Minimizar pausa nuevas cargas. Entrar en carrera durante el análisis puede bloquear el juego. Espera, cierra GT7 y vuelve a Automático antes de correr.

Ningún modo cubre todas las combinaciones. Compara dos arranques antes de reconstruir la caché. Si se detiene siempre en el mismo punto, guarda los registros, etapa, contador, GPU y controlador antes de reiniciar. Reconstruye la caché con GT7 cerrado. Los avisos siguen el idioma del launcher.
