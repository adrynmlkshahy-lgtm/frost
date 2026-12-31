# FROST CLIENT

A Minecraft: Java Edition launcher for Windows 10/11 x64 (C#, .NET 10, WPF, CmlLib.Core).

> **Status:** no EXE is included. The source was written on Linux, which cannot build WPF.
> The non-UI code was compile-checked against the library sources (the MSAL sign-in add-on was stubbed).
> The UI has not been compiled or run. Your first build is its first real test.

## Get the EXE

**Option A – GitHub (nothing to install)**
1. Create a repository and upload the contents of this folder (keep the hidden `.github` folder).
2. Open **Actions → Build FROST CLIENT → Run workflow**.
3. Download the `FrostClient-win-x64` artifact and run `FrostClient.exe`.

**Option B – on your PC**
1. `winget install Microsoft.DotNet.SDK.10` (Visual Studio is not needed).
2. In this folder: `powershell -ExecutionPolicy Bypass -File .\build.ps1`
3. Run `dist\FrostClient.exe`.

The EXE is self-contained, so the PC that runs it needs no .NET install. It is unsigned,
so SmartScreen may warn on first start.

## Playing before your app ID is approved

While no client ID is set, **PLAY** writes a `FROST CLIENT` profile (version, memory, resolution, game
directory) into the official Minecraft Launcher and opens it. Sign-in and launch happen there. You need
that launcher installed, opened at least once, closed when you press PLAY, and an account that owns the game.
The previous profile file is kept as `*.frost-backup`. Fullscreen is not passed on, and Fabric or Forge
profiles installed only in the FROST game directory are not visible to the official launcher.

## For direct launch: Microsoft sign-in setup

Third-party launchers need their own app ID, approved by Mojang.

1. In the Azure portal (Microsoft Entra ID → App registrations) create a registration.
   - Account types: include **personal Microsoft accounts**.
   - Platform **Mobile and desktop applications**, redirect URI `http://localhost`.
   - Authentication → **Allow public client flows**: Yes.
2. Request Minecraft API access for that ID: https://aka.ms/mce-reviewappid
   Review is manual. Until approval, sign-in fails with HTTP 403.
3. Paste the Application (client) ID into **Settings → Azure client ID**, or set
   `DefaultClientId` in `src/FrostClient/Branding/AppInfo.cs` before building.

The account must own Java Edition. There is no offline or cracked mode, and no game files are bundled.

## Where things are stored

| What | Where |
|---|---|
| Settings, log, account session | `%LOCALAPPDATA%\FrostClient` |
| Game files (default) | `%APPDATA%\.frostclient` |

`accounts.json` holds session tokens in plain text. Do not share it. **Sign out** deletes it.

## Behaviour notes

- Java: the runtime Mojang specifies for each version is downloaded automatically. A custom path overrides it.
- Interrupted downloads: files are verified by hash and only missing or damaged ones are fetched again.
- Launching needs an internet connection to refresh the session.
- Mods: the launcher manages the `mods` folder but does not install Fabric or Forge. Install one into the
  game directory and it appears in the version list.

## Layout

`Branding` names and IDs · `Core` settings, errors, log, languages · `Auth` sign-in ·
`Minecraft` versions, download, launch · `UI` windows, theme (all colours in `Theme.xaml`), animations.

## First-run checklist

Window looks right and resizes/maximizes · version list loads · settings save and persist ·
sign in and out · first download, cancel, resume · game starts · game exit is reported.

The bundled background is the screenshot you supplied. It appears to come from a commercial game,
so replace it with art you have rights to before distributing the launcher.
