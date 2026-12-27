# AtlanticRPC

AtlanticRPC connects Helium to Discord desktop on Windows. It shows **Browsing Movies** while you browse Atlantic and shares the title and playback progress when you watch a movie or episode. Matching TMDB records supply the poster and release year.

## Daily use

1. Open Discord desktop and keep activity sharing enabled.
2. Open Helium with the Atlantic Presence extension enabled.
3. Visit [Atlantic](https://atlantic.bz/) in a regular tab and start playback.

Helium launches `MoviePresence.exe` automatically. You can skip the setup scripts and executables after restarting Windows. No startup entry is needed.

Playing videos take priority over browsing tabs. Pausing removes the running timer. Seeking updates the timestamps. Close all Atlantic tabs to clear the activity and disconnect the helper.

## First-time setup

Skip this section if the integration already works.

1. Keep the project in a permanent folder. The current location is `C:\Users\Mock\Documents\AtlanticRPC`.
2. Run `Register.cmd` under the Windows account you use for Helium. It registers the path to `host.json` for the current user.
3. Run `Setup-TMDB.cmd` and paste a [TMDB v3 API key](https://www.themoviedb.org/settings/api) into the hidden prompt. Press Enter and wait for the saved confirmation. Setup checks the key against movie 843.
4. In Helium, open `chrome://extensions`, enable **Developer mode**, select **Load unpacked**, and choose the project's `extension` folder.
5. Open Discord desktop, refresh any existing Atlantic tabs, and start a video. Hover over the pinned extension icon to check its status.

If you move the project, run `Register.cmd` from the new location and load the extension from its new folder.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| No activity | Check Discord desktop and activity sharing. Reload the extension, then refresh the Atlantic tab. |
| Native host missing | Run `Register.cmd` again. Check that `host.json` and `MoviePresence.exe` are in the same folder. |
| Default app icon or missing year | Hover over the extension icon. **No poster sent** means the helper had no artwork to send. Read the line above it for the lookup result. |
| TMDB 401 or unreadable key | Run `Setup-TMDB.cmd` again under your current Windows account. |
| Timeout or rate limit | Wait for the automatic retry shown in the tooltip. |
| No unique TV match | The helper skipped an uncertain match to avoid showing the wrong series poster. |
| No progress bar | Start or resume playback. The extension needs access to the video and its duration. |

## Privacy

Discord can show your viewing activity to others according to your activity settings. The helper sends movie or series IDs to TMDB and may search by series title. The key is encrypted for your Windows account in `%LOCALAPPDATA%\MoviePresence\tmdb.bin`. Keep the key and that file private.

## Development

- `extension/presence.js` reads the page title and video timing.
- `extension/worker.js` selects the active tab and communicates with the helper.
- `AtlanticRPC.cs` handles native messaging and Discord RPC.
- `Metadata.cs` handles TMDB lookups and key storage.

Run these commands in PowerShell from the project folder. Node.js is needed for the JavaScript tests. The build uses the 64-bit .NET Framework C# compiler.

```powershell
node test-movies.js
node test-retry.js
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /r:System.Web.Extensions.dll /r:System.Security.dll /main:Test /out:TestMetadata.exe AtlanticRPC.cs Metadata.cs TestMetadata.cs
if ($LASTEXITCODE -eq 0) { .\TestMetadata.exe }
.\Build.cmd
```

After a successful build, close all Atlantic tabs and replace `MoviePresence.exe` with `MoviePresence.new.exe`. The registered host uses `MoviePresence.exe`. The older `AtlanticRPC.exe` copy is unused by Helium. After editing extension files, reload Atlantic Presence in `chrome://extensions` and refresh the site.

## Credits

This product uses the TMDB API but is not endorsed or certified by TMDB.
