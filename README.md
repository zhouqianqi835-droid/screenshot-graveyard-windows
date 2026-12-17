# Screenshot Graveyard

A Windows gallery that lets you find a screenshot by a word you remember seeing in it. Choose a picture folder and start browsing while Windows reads the text in the background.

**[Download Screenshot Graveyard for Windows x64](https://github.com/zhouqianqi835-droid/screenshot-graveyard-windows/releases/latest/download/Screenshot-Graveyard-Windows-x64.exe)** (305 MB) · [Release notes and checksum](https://github.com/zhouqianqi835-droid/screenshot-graveyard-windows/releases/latest)

1. Save the EXE somewhere you want to keep it and double-click it. Use the same file to open the app again.
2. On first launch, allow about 510 MB of extra space for the app and offline models under `%LOCALAPPDATA%\Screenshot Graveyard`. The gallery cache grows separately.
3. Press **Ctrl+O** or drop a picture folder onto the gallery. You can browse while the app indexes your images in place.

The download includes the Python runtime, enhanced text recognition and equation models. You can skip all build and setup scripts. No API key or administrator access is required.

Use Windows 10 or 11 x64 with .NET Framework 4.8 and Windows OCR support. The EXE is unsigned, so Windows SmartScreen may show a warning. If the Microsoft C++ runtime is missing, the launcher offers to download about 2 MB from PyPI into the app folder and verifies its SHA-256 checksum. You can decline and use Windows OCR.

> **Draw Math is experimental.** Handwriting recognition, equation search and the box editor can misread symbols or miss matches. Check the preview before searching or copying LaTeX.

## Build from source (optional)

Use a writable directory on 64-bit Windows 10 or 11 with .NET Framework 4.8, Windows PowerShell and Windows OCR support. From the repository directory, run the following in PowerShell.

```powershell
.\build.ps1
& ".\Screenshot Graveyard.exe"
```

The build uses the Windows .NET Framework compiler and local Windows metadata. The first build downloads WpfMath and XamlMath.Shared 2.1.0 from NuGet and checks their SHA-256 hashes. Keep both DLLs and Math-Licenses.md beside the executable. The equation preview runs offline and needs no API key.

### Add higher-accuracy OCR to a source build

For the local second pass, install [uv](https://github.com/astral-sh/uv) and run **.\setup-ocr.ps1** from the repository once. This downloads a private copy of the Python runtime and pinned packages, including [RapidOCR](https://github.com/RapidAI/RapidOCR) and the [PP-OCRv6 Small models](https://github.com/PaddlePaddle/PaddleOCR). Keep the resulting **OCR Engine** directory beside the executable. The worker verifies both model hashes before use. The gallery still runs using Windows alone if this directory is missing.

Windows OCR provides the first result. The second pass starts automatically in the background and prioritizes the open screenshot, then pictures with no text. Use Settings to pause it after the current image. A large collection can take a while. Progress is saved locally and resumes next time. Both transcripts are searchable. When both exist, the viewer lets you switch between them.

The worker runs on the CPU and receives pixels over a local pipe. It needs no network connection at runtime. Its Python audit hook rejects outgoing socket connections and ONNX Runtime telemetry is disabled. Both text versions live in the same private cache.

### Add equation recognition to a source build

After the OCR setup, run **.\setup-math.ps1** once to add [Pix2Text-MFR 1.5](https://huggingface.co/breezedeus/pix2text-mfr-1.5) and [Pix2Text-MFD 1.5](https://huggingface.co/breezedeus/pix2text-mfd-1.5) from the [Pix2Text project](https://github.com/breezedeus/Pix2Text). This installs approximately 200 MB of models. If you previously installed the manual equation reader, run the math setup again to add the detector.

### Package a single EXE

With uv installed, run this from the repository in PowerShell. The script builds the app and fetches the runtime and models in a fresh directory. Keep personal files out of the staging directory.

```powershell
$stage = Join-Path $env:TEMP ("graveyard-" + [guid]::NewGuid())
.\release\package.ps1 -Stage $stage
```

Run `Screenshot-Graveyard-Windows-x64.exe --verify` from an empty writable folder to test extraction, window layout and recognition on synthetic text and math. The test leaves a `check-*` directory with the extracted app and its test report.

## Read a formula

Open a picture and press **M** or click **Read equation**. Drag around one printed equation, including its limits, fraction bars and exponents. Use **100%** for small symbols. Choose **Read whole image** only if the picture already contains just one equation.

Review and correct the LaTeX before copying. Use **Save** to attach a searchable equation to this screenshot, then select another region to capture more. Saved LaTeX is editable and stored in the same local cache as OCR text. Press **Esc** to return. The app treats the result as plain text. It does not execute any TeX commands. The model can misread handwriting, low-resolution symbols and multiline expressions.

## Draw Math (experimental)

Click **Draw math** or press **Ctrl+M**. Draw a symbol with a mouse or pen, then pause briefly. Choose the intended symbol from the suggestions and press **Search gallery**. For example, if you draw a tall S, you can choose ∫ to find equations containing an integral, including double and contour integrals. Common symbols are also available on the empty pad.

The pad has 158 built-in characters, including uppercase and lowercase Latin letters, Greek letters, digits, arrows, set notation, logic and calculus. It compares pen paths and overall shape against built-in examples. Similar symbols such as ψ and Ψ can be ambiguous. Choose a suggestion or open **Symbols** to browse the full list. **Back to pen** restores your drawing.

For mixed expressions such as **A = πr²**, leave a small gap between characters. The pad groups strokes from left to right and uses their positions to identify powers and subscripts. Tap a character below the pad to correct just that part. **Read whole** tries the full equation model instead. **Restore parts** brings back the earlier reading. Touching strokes, dense formulas, fractions and stacked limits can still be misread.

Use **+ Next part** to keep the current prediction and continue on a fresh pad. You can combine handwriting with **Symbols** or type directly in **Edit LaTeX**. The preview updates as you type. **Copy LaTeX** copies the entire expression. The optional words field narrows math results to screenshots containing every word you enter. For example, draw **A = πr²** and enter **area circle**.

Run **.\build.ps1 -TestInk** to check mixed handwriting, rendering, matching and box editing. These tests run without the OCR models or a personal gallery.

### Edit an equation in boxes

Open **Draw math** and click **Edit boxes** or the equation preview. The pad reopens the current math search. **Paste LaTeX** loads a copied formula into the editor. In the screenshot viewer, click the line you want to change and choose **Edit line in boxes** for saved equations or **Edit a copy in boxes** for automatic detections. Editing a detection saves a separate equation and preserves the detected text.

Click a box to type directly into it. Blue marks the active box and yellow marks empty slots. Tab and Shift+Tab move between boxes. **Select parent** expands the selection, for example from a single term to the numerator. Use the toolbar to wrap the selection in a fraction, root, power, subscript, integral, sum, product or limit. An integral has separate slots for both bounds, its integrand and the integration variable.

Check the live preview, then apply the draft or press Esc to discard it. Use Ctrl+Z and Ctrl+Y to undo and redo edits. While the window stays open, the editor remembers the last edited slot for common structures. This preference contains no equation values. The editor handles a subset of LaTeX. For unusual macros or layouts use **Whole equation** to edit the source.

Review ambiguous symbols such as x and Greek chi. Click **Search gallery** to search all pictures in the selected folder. You can also type a query such as `math:x^2+y^2` directly. The matcher tolerates some spacing, superscript and formatting differences. It does not solve equations or prove algebraic equivalence.

After the initial folder scan, automatic math indexing checks study pictures first. It detects up to six regions per image, reads each using the local formula model, and stores detected equations separately from saved ones. Expect missed symbols, particularly for handwriting, and occasional false matches. Use **Settings** to check progress or pause math indexing. The manual equation tool and drawing pad remain available while indexing is paused.

Drawing strokes are processed in memory and discarded when you close the pad. Search includes saved equations, automatically detected formulas, text and notes. The app stores automatic detections in its private local cache alongside other OCR text.

## Browse

- Press **Ctrl+O** to choose a folder, or drag a single folder onto the gallery. Toggle **Include subfolders** to change the scope. Click the current path to revisit a recent folder.
- Press **Ctrl+K** to search filenames, OCR text, notes, albums and colors. The app checks the current folder for changes every 25 seconds while browsing.
- Open a picture to copy recognized text, links or hex colors. Use **←** and **→** to browse, **F** to favorite and **Esc** to return.
- Albums use keyword rules. Change a picture's album in its viewer. Duplicate groups use SHA-256 to identify identical files.
- Select an installed OCR language in Settings and rescan the folder if needed.

Supported formats include PNG, JPEG, BMP, GIF and TIFF. Text recognition can miss small or stylized text.

## Privacy

The app reads pictures in place. It does not move or delete originals. It stores unencrypted previews, recognized text, notes, favorites and paths in `%LOCALAPPDATA%\Screenshot Graveyard\Graveyard data`. A source build keeps its own `Graveyard data` beside the executable. Use **Settings → Open data folder** to find the active cache.

Previous folders stay cached when you switch directories. Keep the cache private. To clear all saved data, close the app and remove that cache folder. This also resets notes and favorites. To remove the packaged app as well, delete the downloaded EXE and the extracted `app-*` directory under `%LOCALAPPDATA%\Screenshot Graveyard`.

Git tracks only the explicitly listed source, artwork and build files. Keep backups and personal images outside the repository.
