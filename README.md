# Screenshot Graveyard

A Windows gallery that lets you find a screenshot by a word you remember seeing in it. Choose a picture folder and start browsing while Windows reads the text in the background.

## Build and run

Use a writable directory on 64-bit Windows 10 or 11 with .NET Framework 4.8, Windows PowerShell and Windows OCR support. From the repository directory, run the following in PowerShell.

```powershell
.\build.ps1
& ".\Screenshot Graveyard.exe"
```

The build uses the Windows .NET Framework compiler and local Windows metadata. No package downloads or API keys are needed.

## Browse

- Press **Ctrl+O** to choose a folder, or drag a single folder onto the gallery. Toggle **Include subfolders** to change the scope. Click the current path to revisit a recent folder.
- Press **Ctrl+K** to search filenames, OCR text, notes, albums and colors. The app checks the current folder for changes every 25 seconds while browsing.
- Open a picture to copy recognized text, links or hex colors. Use **←** and **→** to browse, **F** to favorite and **Esc** to return.
- Albums use keyword rules. Change a picture's album in its viewer. Duplicate groups use SHA-256 to identify identical files.
- Select an installed OCR language in Settings and rescan the folder if needed.

Supported formats include PNG, JPEG, BMP, GIF and TIFF. Text recognition can miss small or stylized text.

## Privacy

The app reads pictures in place. It does not move or delete originals. It stores unencrypted previews, recognized text, notes, favorites and paths in the local `Graveyard data` folder next to the executable. Previous folders stay cached when you switch directories. Keep the app in a private, non-synced location. To clear all saved data, close the app and remove that cache folder. This also resets notes and favorites.

Git tracks only the explicitly listed source, artwork and build files. Keep backups and personal images outside the repository.
