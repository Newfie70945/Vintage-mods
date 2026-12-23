# Suite 1.2.59 and Optimizer 1.1.16

## WebPanel mod blacklist

Build `ms11-policy63` supports adding and removing forbidden IDs, saving and loading blacklist profiles, editing forbidden fingerprints and release depth, and saving consequence rules on schema 63. The default behavior for older schemas is unchanged. The paired Optimizer recognizes this Suite DLL for OreShield compatibility.

## Install and verify

1. Stop the server. Back up the whole ModConfig folder and your existing mod ZIPs. Extract the outer bundle and replace the Suite ZIP. Update clients using the Suite GUI. If you run Optimizer, replace its ZIP on the server too.
2. Keep `ModConfig/NewfiesServerEssentialsSuite/NewfiesAntiCheat.json` unchanged. Do not lower its schema number. Restart privately. Check `/nsefeatures list` for the build ID and reload the WebPanel.
3. Before admitting players, review your existing enforcement rules. Under Anti-Cheat, add a harmless unused test ID, reload and confirm it was saved. Remove it and check again. A forbidden ID triggers detection. The saved FORBIDDEN_MOD consequence determines whether a player is kicked.
4. The first changed schema 63 policy save creates `backups/NewfiesAntiCheat.before-blacklist-v63.json` beside the active configuration unless that backup already exists. To revert, stop the server and restore your pre-update backup.

## Limits

Only the listed policy sections are writable in schema 63 compatibility mode. The full editor and other anti-cheat configuration controls remain read-only. Unknown settings are not enforced by this build. The server refuses to replace a section with unfamiliar fields or overwrite an externally changed file. Restart to load an external edit. If the section is unsupported, keep the original and report the affected action with a redacted configuration sample.
