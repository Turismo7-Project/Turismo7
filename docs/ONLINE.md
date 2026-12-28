# Turismo7 3.0.0 · Experimental GT7 online play

[Português](GUIA.md) · [English](GUIDE.md) · [Downloads](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.0.0)

**An invite connects you to the server. The host creates the room inside GT7.** Both PCs need Turismo7 3.0.0 and matching GT7 updates. Keep both launchers open. A full race across separate networks still needs validation.

**Which ZIP should I download?** Use the main package for solo play or hosting. Guest is a separate installation for the invited player. The empty `Turismo7-LAN-Guest.txt` file identifies guest mode. Leave it beside the executable. Paste the invite under **Account**. Each player needs their own GT7 files.

## Host · main package

1. Set up **Account** and start hosting under **Online**. For separate networks use **Automatic internet** or a configured shared relay. A local test relay only checks the local setup.
2. Generate a fresh invite for each guest and share it privately. Keep codes out of screenshots and issue reports.
3. Launch GT7 from Turismo7. Under **Multiplayer → Lobby**, create an open, visible room. Check the track, available slots and restrictions. Tell the guest the room name.

## Guest · Guest package

1. Extract the Guest ZIP to a separate folder. Check that `Turismo7-LAN-Guest.txt` is next to `Turismo7.exe`.
2. Paste the invite under **Account**. Select **Test connection** in **Online**.
3. Launch GT7, enter the same lobby, clear filters, refresh the list and select the host’s room.

## Where did the connection stop?

| Symptom | Next step |
| --- | --- |
| Rejected invite or expired session | Confirm hosting is active and request a new invite. |
| No UDP reply | Check the connection mode and app permissions in both firewalls. Keep the firewalls enabled. |
| Connected but no room | Confirm the host created an open, visible room with space available. Clear filters on both PCs. |
| Room visible but race fails to start | Report room entry and race start separately. Include versions, time, network type and messages from both PCs. Redact private information. |

The launcher also includes an **Online guide**.
