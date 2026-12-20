# Suite 1.2.57 • ms11-panel-kits7

This update targets Vintage Story 1.22.7. It updates Suite 1.2.57 and Optimizer 1.1.14. The seven-mod bundle includes AntiCheat Client 1.1.30, ChatGuard 2.1.7, Discord Link 1.0.17, Player List 1.1.4 and MOTD 2.1.8. The first four companions received version updates only. MOTD retains its previous build version.

## Revision 7

- Load the full anti-cheat configuration before editing. The server rejects outdated saves with HTTP 409. Copy your draft before reloading, then merge your edits into the current settings.
- Reload the WebPanel after upgrading. Scripts posting to `/api/anticheat/full-config` must send the `revision` returned by GET alongside `json`. This applies only to full replacements.
- The editor preserves changes made during a save, warns before discarding a draft and clears the editor on sign-out. A confirmed save returns the server-normalized values directly.
- Replace Suite and Optimizer together. Other module ZIPs are unchanged from revision 6.

## Revision 6

- Live updates preserve edited client scan fields and refresh the remaining values. Logout and page navigation warn about pending changes.
- Client scan timers require whole numbers within the displayed limits. The panel blocks duplicate submissions and keeps changes made during a save.
- If a save is unconfirmed after 30 seconds, check the server audit history before retrying. Drafts stay in the current page until sign-out or reload.
- Replace Suite and Optimizer together. The other five ZIPs are unchanged from revision 5.

## Revision 5

- A delayed refresh can no longer replace newly saved enforcement rules with an older copy. Edits made while saving stay marked as unsaved.
- After 30 seconds without confirmation, Save Rules unlocks and retains edits. Check server rules and audit history before resubmitting. The server may have already applied the change.
- Applying actions to online players requires a fresh selection for each attempt. The panel never retries automatically.
- Replace Suite and Optimizer together. The other five ZIPs are unchanged from revision 4.

## Revision 4

- Retry keeps unsaved enforcement edits when a connection check fails. A confirmed session expiry still clears the draft. Background connection checks time out after ten seconds.
- Save Rules blocks duplicate submissions and requires server confirmation. If a save is unconfirmed, check the saved rules and audit history before applying actions again.
- Logout prompts before discarding rule edits and warns if the server did not confirm sign-out. Late API responses from a previous session are ignored.
- Optimizer recognizes the revised Suite DLL. Companion ZIPs are unchanged from revision 3.

## Installation

1. Back up the current mod ZIPs, configuration and world. Stop the server and exit the game before replacing any ZIP.
2. Extract the outer archive. Replace the previous Suite ZIP on the server and on clients that run the Suite GUI. Remove the old 1.2.56 ZIP.
3. If you run Optimizer 1.1.13, replace its ZIP on the server with the paired 1.1.14 ZIP. It remains optional. The repository build implements its own barrel checks and adaptive budget. Full parity with the separately built public 1.1.12 has not been established.
4. If updating AntiCheat Client, coordinate the server and player upgrade to 1.1.30. Servers requiring an exact version may deny older clients. If approved-build locking is active, enroll the new trusted client hash before rollout. Retain your previous trusted build for rollback.
5. Restart, reload the browser page and confirm version 1.2.57 and build suffix ms11-panel-kits7. Keep the previous pair for rollback.

## Client build verification

For servers already using the approved-build lock, the AntiCheat Client 1.1.30 DLL in this bundle has SHA-256 `713bdab72889cf6e8a195814589b7acdeff32cd30e0078fd2c86a19685c97818`. Verify the installed file before adding its hash under Client Build Integrity. Other builds may differ.

## Latest corrections

- Late diagnostic download responses from a previous session no longer interrupt a new login.
- The WebPanel requests confirmation before leaving with unsaved enforcement edits or replacing those edits through Quick Setup. Browsers may suppress the leave prompt without prior interaction. Save Rules is still required.
- A forbidden ID rule scoped to gimap also covers gimapcore. The editor warns before replacing an existing disruptive ID action with logging only.

## WebPanel and Optimizer improvements

- The WebPanel checks listener health every 30 seconds. It retries socket failures and restores the working endpoint after a failed address or port change. It keeps password and bind restrictions in place.
- The in-game WebPanel skips redundant redraws for unchanged successful responses. Only admin commands rebuild the online player picker.
- Anti-Cheat shows the saved ID rule next to each blacklist entry and preserves unsaved rules through background refreshes. ID rules and fingerprint rules are separate. Unsaved edits do not affect connected players.
- Copy package and content hashes from the blacklist or approved fingerprints. If clipboard permission is blocked, the browser offers manual copying.
- Optimizer checks persistent and temporary attributes of both barrel stacks. Changes trigger native recipe checks. Snapshots exceeding 4 KiB fall back to native scans. External mod state still relies on periodic rescans.
- Adaptive block scheduling is opt-in under Optimizations → Blocks, chunks and saves. Enable the block budget and choose a ceiling above its base. The additional allowance is bounded by half the previous interval’s headroom against the server’s configured tick interval. The fixed budget is used if that interval is unavailable. One expensive callback can exceed the soft limit. The native queue fallback remains in place above 8,192 items.

## Checks after upgrading

- **WebPanel** — Test the configured local URL from the server host. The default is http://127.0.0.1:9465/ when the listener uses loopback. If the page cannot load, check startup messages containing [WebDashboard] for bind errors, a port conflict or a missing password. If local access works, check the proxy, public URL and HTTPS. Secure cookies require HTTPS. Keep authentication enabled.
- **Login** — The page now checks that the browser returns a valid session before opening the dashboard. An earlier session request should no longer reset the new login. Check that the dashboard remains open after refreshing.
- **In-game settings** — Open Shift+L and switch between Login Protection and WebPanel. The settings pages defer rebuilding until the button handler returns. If rendering fails, the dialog should close and record details in client-main.log. The original crash has not been reproduced in a live game.
- **Starter kit** — The Suite's own kit provider now preserves the saved item's age across storage. A fresh template should give fresh food even after many in-game days. Food still ages normally after delivery. If the saved food was already stale, recreate the kit from fresh items with /setstarterkit. Existing items and other kit providers are unaffected.
- **Forbidden mod IDs** — A blacklist detects a mod. The saved consequence rules determine what happens. Under Anti-Cheat → Enforcement, review existing FORBIDDEN_MOD rules. To disconnect matching users, set the existing ID rule to Kick or add Forbidden ID → Kick, review the rule list and Save Rules. Leave immediate application off unless intending to act on connected players. This affects every listed ID. The gimap rule also matches gimapcore. ID matching depends on the client reporting its inventory.
- **ModDB** — The official releases of Nutrient Level Color Tooltip 2.0.0 and Silent Plate Armor 1.0.0 passed exact-version verification. Old negative cache entries are retired on upgrade. If a trusted private variant still requires approval, review its source and use Anti-Cheat → Client Mods → Approve Mod ZIP Fingerprint. Approval is scoped to the ID, version and normalized content hash. Keep strict verification enabled.

## Test scope

The release checks exercise the real HTTP parser and routes over loopback, browser session recovery, package metadata parsing, blacklist findings and saved item clocks. They do not reproduce the original server configuration, the in-game graphical crash or a live multiplayer join.
