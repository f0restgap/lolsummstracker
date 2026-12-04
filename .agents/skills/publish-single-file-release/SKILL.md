---
name: publish-single-file-release
description: 'Build the runnable single-file Gankable.exe distribution with dotnet publish and verify it actually launches. Use when the user asks to publish, build a release, make a distributable exe, or produce the single-file build under dist/.'
license: MIT
compatibility: Requires the .NET 11 SDK on Windows; publishing targets win-x64.
metadata:
  author: f0restgap
  version: "1.0"
---

# Publish Single-File Release

Publish one self-contained `Gankable.exe` into `dist/` and prove it runs.

## Before publishing

Read `<Version>` from [src/LoLSummTracker.App/LoLSummTracker.App.csproj](src/LoLSummTracker.App/LoLSummTracker.App.csproj) — that value names the output folder. Do not bump it; versioning is a separate decision.

`dist/` is git-ignored, so never stage the output.

## Publish

Run from the repository root:

```powershell
dotnet publish src/LoLSummTracker.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:PublishReadyToRun=true `
  -p:DebugType=none -p:SatelliteResourceLanguages=en `
  -o dist/Gankable-<version>-win-x64-single
```

Every flag earns its place:

| Flag | Why |
| --- | --- |
| `IncludeAllContentForSelfExtract=true` | **Mandatory.** Without it the exe starts and dies instantly (see Troubleshooting). |
| `EnableCompressionInSingleFile=true` | ~173 MB of runtime compresses to ~76 MB. |
| `PublishReadyToRun=true` | Cuts warm start to under a second. |
| `DebugType=none` | Keeps PDBs out of the shipped artifact. |
| `SatelliteResourceLanguages=en` | The UI is English-only; dropping satellite locales saves ~17 MB. |
| `--self-contained true` + `-r win-x64` | The target machine needs no .NET install. |

Expect warning `NETSDK1244` about `IncludeAllContentForSelfExtract` using the legacy extraction mode. That warning is correct and accepted — see Troubleshooting for why the modern in-memory mode cannot work here.

## Verify the artifact

1. Confirm the folder holds exactly one file:

```powershell
Get-ChildItem dist\Gankable-<version>-win-x64-single -Recurse -File |
  Select-Object Name, @{n='MB'; e={[math]::Round($_.Length/1MB, 2)}}
```

Expect `Gankable.exe`, roughly 76 MB, nothing else.

2. Launch it from a directory that is **not** its own, to prove it needs no working directory:

```powershell
$log = Join-Path $env:APPDATA 'LoLSummTracker\diagnostics.log'
$before = (Get-Content $log).Count
$p = Start-Process -FilePath 'dist\Gankable-<version>-win-x64-single\Gankable.exe' `
  -ArgumentList '--mock' -WorkingDirectory 'C:\' -PassThru
Start-Sleep -Seconds 8
"exited: $($p.HasExited)"
Get-Content $log | Select-Object -Skip $before
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }
```

Pass means: still running, and the new log lines show `start: source=mock` followed by `match: status=InMatch ... failure='none'`. Then stop it — it is a tray app with no main window and will otherwise linger.

3. Check the shipped exe carries the icon and metadata. Use `PrivateExtractIcons`, which is the path Explorer uses:

```powershell
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class IconProbe {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern uint PrivateExtractIcons(string file, int index, int cx, int cy, IntPtr[] icons, uint[] ids, uint count, uint flags);
    [DllImport("user32.dll")]
    public static extern bool DestroyIcon(IntPtr h);
}
"@
Add-Type -AssemblyName System.Drawing
$exe = 'dist\Gankable-<version>-win-x64-single\Gankable.exe'
(Get-Item $exe).VersionInfo | Select-Object ProductName, FileVersion, ProductVersion
foreach ($s in 16, 256) {
    $h = New-Object IntPtr[] 1; $ids = New-Object uint32[] 1
    [void][IconProbe]::PrivateExtractIcons($exe, 0, $s, $s, $h, $ids, 1, 0)
    $ico = [System.Drawing.Icon]::FromHandle($h[0]); $bmp = $ico.ToBitmap()
    "$s -> $($bmp.Width)x$($bmp.Height) cornerAlpha=$($bmp.GetPixel(0,0).A)"
    $bmp.Dispose(); $ico.Dispose(); [void][IconProbe]::DestroyIcon($h[0])
}
```

Pass means `ProductName` is `Gankable`, `ProductVersion` carries the release version plus a commit SHA, and `cornerAlpha` is `0` at both sizes.

4. Scan the diagnostics log for icon load failures — it should contain no `app icon load failed` line.

## Troubleshooting

**The exe exits immediately, exit code `-532462766` (`0xE0434352`)** — check the Application event log for `.NET Runtime`. If it names `DirectWriteForwarder.dll` with `System.BadImageFormatException`, the publish was missing `-p:IncludeAllContentForSelfExtract=true`. WPF cannot load that assembly from the in-memory bundle, so the modern default single-file mode is unusable for this app; the extraction flag is the documented workaround, hence the `NETSDK1244` warning.

**`Icon.ToBitmap()` renders garbage** — that is a pre-existing .NET GDI+ limitation with PNG-compressed icon entries, not a broken asset. It affects the previous icon too. Verify icons with `PrivateExtractIcons` or `DrawIconEx` instead, and do not "fix" the icon because of it.

**First launch feels slow** — expected. The first run extracts the runtime to `%TEMP%\.net\Gankable` (~165 MB, ~250 files) and takes 2–3 s; later launches reuse it and start in under a second. Never delete that folder as part of a publish.

## Folder-build alternative

Only when the user does not want a single file: drop `PublishSingleFile`, `IncludeAllContentForSelfExtract`, and `EnableCompressionInSingleFile`, and publish to `dist/Gankable-<version>-win-x64`. That yields ~261 files and ~161 MB with no temp extraction.
