# Server Essentials Suite 1.2.60 · Server Optimizer 1.1.17

Vintage Story 1.22.7 · Suite build `ms11-settings64`

## Before starting

1. Stop the server and exit the game. Back up the current Mods folder, ModConfig folder and world.
2. Check the active file at `ModConfig/NewfiesServerEssentialsSuite/NewfiesAntiCheat.json`. The migration reads this file. If you previously moved the original aside and let the server generate defaults, compare the two first. Keep copies of both and put the desired file at the active path while stopped. Do not edit its schema number.
3. Extract the outer download. Replace the Suite ZIP on the server and clients using the in-game admin GUI. Replace Optimizer on the server if installed. Remove duplicate old ZIPs. Refresh the WebPanel after restarting.

## First start

- Schema 62 and 63 files upgrade automatically to schema 64. The Suite verifies a byte-for-byte copy in the adjacent `backups` directory before writing the upgrade. Look for `NewfiesAntiCheat.pre-migration-v63-to-v64-*.json` or the corresponding v62 filename.
- Check server-main.log for the migration result. Run `/nsefeatures list` to confirm the loaded build, WebDashboard listener and anti-cheat schema 64. The schema line only appears when the anti-cheat module is present.
- Check client scan settings, approved builds, blocked IDs, profiles and consequences before admitting players. Test a setting privately, save it and check it after restart. Changing a blacklist does not automatically set a kick rule.
- All recognized anti-cheat settings are editable again through their usual controls. Use the module control for Enabled. The advanced JSON editor exposes known fields. SchemaVersion is managed by the Suite.
- Unknown fields are retained on disk. The Suite cannot enforce settings it does not understand. If changing a nested section would erase unfamiliar fields, the save is refused. If the file changes externally, restart before applying edits.
- A newer unsupported schema or an invalid import can stop startup. Keep the original and review the first configuration error. Never force a downgrade by editing the version number.

## Rollback

Stop the server. Save a copy of the schema 64 file, restore the previous mod ZIPs and matching pre-upgrade configuration, then restart. Older builds may refuse schema 64. Restoring the backup also reverts edits made after the upgrade.

## Package contents

Optimizer 1.1.17 recognizes the new Suite assembly for OreShield compatibility. No optimization settings changed. The full bundle also includes unchanged AntiCheat Client 1.1.30, ChatGuard 2.1.7, Discord Link 1.0.17, Community MOTD 2.1.8 and Player List 1.1.4. Keep existing companion installations unless you need to update them. If enforcing exact client versions or approved builds, coordinate the client and server rollout.
