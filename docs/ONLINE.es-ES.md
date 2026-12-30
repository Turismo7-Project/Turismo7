# Turismo7 3.1.0 · Online experimental

[Português](ONLINE.pt-BR.md) · [English](ONLINE.md) · [Español](ONLINE.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Instalación y partidas](GUIA.es-ES.md) · [Imagen y rendimiento](RENDIMIENTO.md) · [Shaders](SHADERS.es-ES.md) · [Online experimental](ONLINE.es-ES.md)

**La conexión del launcher no confirma una sala en GT7. Sigue pendiente la validación entre redes.**

## Dos equipos en redes distintas

1. Ambos jugadores instalan el mismo ZIP de Windows y la misma actualización de GT7. Usen cuentas distintas y mantengan privados los archivos de cuenta, las partidas y los tokens.
2. El anfitrión abre el diagnóstico de red en Online al crear la sesión. La consulta NAT-PMP solo lee la dirección WAN de la puerta de enlace IPv4. Sin respuesta, el resultado es indeterminado. Una WAN en 100.64.0.0/10 sugiere CGNAT y una dirección privada indica posible NAT adicional. Un cortafuegos activo por sí solo no demuestra un bloqueo. El diagnóstico deja los puertos intactos.
3. Prueben Internet automática con IPv6 compatible en ambas redes o IPv4 pública con NAT-PMP. Al alojar la sesión puede solicitarse una apertura temporal con confirmación. El relay local solo sirve para pruebas en el mismo equipo. Si falla la ruta, cambien de anfitrión o usen un relay compartido de confianza.
4. Generen una invitación privada por persona. El invitado entra por invitación, confirma en Cuenta y prueba la conexión. Revisen la latencia. El anfitrión crea una sala abierta y visible en el Lobby de GT7.
5. El invitado quita los filtros, actualiza la lista dentro del juego y repite la prueba de conexión antes de 60 segundos sin cerrar GT7. Salas abiertas cuenta las visibles y abiertas sobre el total activo. Pueden estar llenas. La última búsqueda cuenta las salas de la última página enviada a ese jugador. Si no hay búsqueda reciente, actualicen la lista. Si hay salas abiertas pero la página devuelve cero, revisen región, filtros, versiones y página.
6. El contacto autenticado puede ser local. Recibir una página no confirma que aparezca la sala concreta. Comprueben la entrada, salida de carrera, tráfico y recuperación tras una desconexión. Renueven la invitación si hace falta. Registren hora, ruta y recuentos sin divulgar códigos.

## Relay compartido opcional

No se incluye un servicio público. El operador despliega por separado el Worker de `tools/relay-worker` con Durable Objects, WebSockets y el secreto ACCESS. Puede tener costes. Solo el anfitrión importa un archivo `Turismo7Relay.host` de confianza al configurar el relay. La primera línea contiene `turismo7-pilot.subdominio.workers.dev` con el subdominio real en minúsculas. La segunda contiene ACCESS, de 32 a 128 letras, dígitos, guiones o guiones bajos. Protejan la copia en texto plano. Nunca la suban a Git ni la compartan con invitados. OK solo valida el formato. Seleccionen relay compartido y reinicien la sesión. El modo híbrido puede revelar direcciones con consentimiento. Usen solo relay para evitar el intercambio directo de direcciones.
