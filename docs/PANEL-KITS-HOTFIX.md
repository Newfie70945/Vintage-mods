# Suite 1.2.56 • ms11-panel-kits2

This preview targets Vintage Story 1.22.7. It updates Suite 1.2.56 and Optimizer 1.1.13. The five companion ZIPs have not changed since the previous refresh.

## Installation

1. Back up the current mod ZIPs, configuration and world. Stop the server and exit the game before replacing any ZIP.
2. Extract the outer archive. Replace the previous Suite ZIP on the server and on clients that run the Suite GUI. Both builds use the same version number. Remove duplicate copies.
3. If you already run the repository Optimizer preview, replace its ZIP on the server with the paired 1.1.13 ZIP. It remains optional. The repository build implements its own barrel checks and adaptive budget. Full parity with the separately built public 1.1.12 has not been established.
4. Restart, reload the browser page and confirm the build suffix ms11-panel-kits2. Keep the previous pair for rollback.

## Changes since the first hotfix

- The WebPanel checks listener health every 30 seconds. It retries socket failures and restores the working endpoint after a failed address or port change. It keeps password and bind restrictions in place.
- The in-game WebPanel skips redundant redraws for unchanged successful responses. Only admin commands rebuild the online player picker.
- Anti-Cheat shows the saved ID rule next to each blacklist entry and preserves unsaved rules through background refreshes. ID rules and fingerprint rules are separate. Unsaved edits do not affect connected players.
- Copy package and content hashes from the blacklist or approved fingerprints. If clipboard permission is blocked, the browser offers manual copying.
- Optimizer checks persistent and temporary attributes of both barrel stacks. Changes trigger native recipe checks. Snapshots exceeding 4 KiB fall back to native scans. External mod state still relies on periodic rescans.
- Adaptive block scheduling is opt-in under Optimizations → Blocks, chunks and saves. Enable the block budget and choose a ceiling above its base. The additional allowance is bounded by half the previous interval’s headroom against 30 TPS. One expensive callback can exceed the soft limit. The native queue fallback remains in place above 8,192 items.

## Checks after upgrading

- **WebPanel** — Test the configured local URL from the server host. The default is http://127.0.0.1:9465/ when the listener uses loopback. If the page cannot load, check startup messages containing [WebDashboard] for bind errors, a port conflict or a missing password. If local access works, check the proxy, public URL and HTTPS. Secure cookies require HTTPS. Keep authentication enabled.
- **Login** — The page now checks that the browser returns a valid session before opening the dashboard. An earlier session request should no longer reset the new login. Check that the dashboard remains open after refreshing.
- **In-game settings** — Open Shift+L and switch between Login Protection and WebPanel. The settings pages defer rebuilding until the button handler returns. If rendering fails, the dialog should close and record details in client-main.log. The original crash has not been reproduced in a live game.
- **Starter kit** — The Suite's own kit provider now preserves the saved item's age across storage. A fresh template should give fresh food even after many in-game days. Food still ages normally after delivery. If the saved food was already stale, recreate the kit from fresh items with /setstarterkit. Existing items and other kit providers are unaffected.
- **Forbidden mod IDs** — A blacklist detects a mod. The saved consequence rules determine what happens. Under Anti-Cheat → Enforcement, review existing FORBIDDEN_MOD rules. To disconnect matching users, set the existing ID rule to Kick or add Forbidden ID → Kick, review the rule list and Save Rules. Leave immediate application off unless intending to act on connected players. This affects every listed ID. The gimap rule also matches gimapcore. ID matching depends on the client reporting its inventory.
- **ModDB** — The official releases of Nutrient Level Color Tooltip 2.0.0 and Silent Plate Armor 1.0.0 passed exact-version verification. Old negative cache entries are retired on upgrade. If a trusted private variant still requires approval, review its source and use Anti-Cheat → Client Mods → Approve Mod ZIP Fingerprint. Approval is scoped to the ID, version and normalized content hash. Keep strict verification enabled.

## Test scope

The release checks exercise the real HTTP parser and routes over loopback, browser session recovery, package metadata parsing, blacklist findings and saved item clocks. They do not reproduce the original server configuration, the in-game graphical crash or a live multiplayer join.
