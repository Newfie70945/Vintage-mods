# Integrations recovery — Suite 1.2.58 and Optimizer 1.1.15

**Private recovery build only.** Back up the whole ModConfig folder before testing. Keep the server closed to players. When NewfiesAntiCheat.json has schema 63, this build loads only settings understood by schema 62 in memory and blocks writes to that file. Unknown protection settings may be inactive. Do not lower the schema number, remove the file or disable anti-cheat. Use the build that wrote schema 63 for full compatibility if available.

Build `ms11-channel2` sends console replies to the server log. Run `/nsefeatures list` and look for the line containing **Module startup**, **Admin GUI** and **WebDashboard**. If startup did not complete, check the first exception near that stage in server-main.log. Feature settings alone cannot confirm a running listener.

Test build for Vintage Story 1.22.7. Stop the server and exit the game. Back up the existing ZIPs. Replace the Suite on the server and every client running the administration GUI. Keep only one copy in each Mods folder. Replace Optimizer on the server if installed. Leave existing configuration files intact.

1. Restart the server and reconnect. Run `/nsefeatures list` as an in-game administrator with `controlserver`. Check both saved and pending changes.
2. If disabled, use `/nsefeatures ingamegui on` for the in-game GUI or `/nsefeatures webdashboard on` for the web service. Restart the server after changing either feature.
3. Check `/serverutils web status`. If the feature is active but the listener is stopped, run `/serverutils web on` and read the returned error. Keep authentication enabled for remote access.
4. If commands are silent, check server-main.log for the loaded Suite version, startup exceptions, [ServerEssentials] and [WebDashboard]. Remove secrets and private addresses before sharing logs.

The client now skips disconnected requests and warns in chat. If a connection drops during an action, check the result before retrying. The fix does not start a missing server module or bypass disabled features.
