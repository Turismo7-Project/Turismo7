# Turismo7 3.1.0 · Experimental online

[Português](ONLINE.pt-BR.md) · [English](ONLINE.md) · [Español](ONLINE.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Setup and saves](GUIDE.md) · [Picture and performance](PERFORMANCE.md) · [Shaders](SHADERS.md) · [Experimental online](ONLINE.md)

**Connected in the launcher does not confirm a GT7 room. Cross-network validation is pending.**

## Two computers, two networks

1. Both players install the same Windows ZIP and GT7 update. Use separate accounts. Keep saves, account files and tokens private.
2. The host runs **Online → Host → Network diagnostics**. The read-only NAT-PMP query asks the local IPv4 gateway for its WAN address. No reply means unknown. An address in 100.64.0.0/10 suggests CGNAT. A private WAN suggests another NAT layer. An enabled firewall alone does not indicate a block. This check leaves ports unchanged.
3. Try automatic Internet with compatible IPv6 on both networks or public IPv4 with NAT-PMP. Hosting may request a temporary mapping after confirmation. Local relay is for same-PC tests only. If routing fails, swap hosts or use a trusted shared relay.
4. Generate one private invitation per guest. The guest chooses **Join by invitation**, confirms in Account and tests the connection. Check latency. The host creates a visible open room in the GT7 Lobby.
5. The guest clears filters, refreshes the in-game list and runs **Test connection** again within 60 seconds with GT7 open. Open rooms counts visible, non-closed rooms out of active rooms. They may be full. Last search counts rooms on the last page sent to that player. A missing recent search calls for a refresh. A zero count with open rooms calls for checking region, filters, versions and pagination.
6. Authenticated contact can be local. A returned page does not prove that a specific room appeared. Join, start a race, check traffic and test recovery after a disconnect. Renew the invitation if necessary. Report time, route and counts without codes.

## Optional shared relay

No public service is included. The operator deploys the Worker in `tools/relay-worker` separately with Durable Objects, WebSockets and the ACCESS secret. Costs may apply. On the host only, import a trusted `Turismo7Relay.host` via relay setup. Line one is `turismo7-pilot.subdomain.workers.dev` with the real lowercase subdomain. Line two is ACCESS, 32–128 letters, digits, hyphens or underscores. Protect the plaintext copy. Never commit or share it with guests. OK checks format only. Select shared relay and restart hosting. Hybrid routing may disclose addresses to consenting peers. Use relay only to avoid direct address exchange.
