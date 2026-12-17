"""Create an OCR payload from a fresh setup-ocr / setup-math staging directory."""
from pathlib import Path
import hashlib
import sys
import zipfile

project = Path(__file__).resolve().parent.parent
stage = Path(sys.argv[1]).resolve()
engine = stage / "OCR Engine"
if not (engine / "math" / "encoder_model.onnx").is_file():
    raise SystemExit("Run both setup scripts in a clean staging directory first.")
if (stage / "Graveyard data").exists():
    raise SystemExit("Never package a gallery directory.")
with zipfile.ZipFile(stage / "engine.zip", "w", zipfile.ZIP_DEFLATED, compresslevel=5) as output:
    for path in sorted(engine.rglob("*")):
        if path.is_symlink():
            raise ValueError("Links are not supported")
        if not path.is_file():
            continue
        name = path.relative_to(engine)
        if name.parts[:2] == ("packages", "bin") or any(
            part in {"tests", "test", "__pycache__", ".git"} for part in name.parts
        ):
            continue
        if path.suffix.lower() in {".pyc", ".pyo", ".pdb", ".log"}:
            continue
        if path.suffix.lower() in {".png", ".bmp", ".jpg", ".jpeg", ".gif", ".db", ".sqlite", ".tiff"}:
            raise ValueError("Unexpected media or database file: " + str(name))
        if path.suffix.lower() == ".exe" and str(name) not in ("python.exe", "pythonw.exe"):
            raise ValueError("Unexpected executable: " + str(name))
        if name.as_posix() in {"reader.py", "formula.py", "detect_math.py"}:
            path = project / name.name
        output.write(path, "OCR Engine/" + name.as_posix())
    notice = stage / "Pix2Text-LICENSE.txt"
    if hashlib.sha256(notice.read_bytes()).hexdigest() != "416a9f7130fa7f1800ab3d766e3e9535a8e8951eee7abbffd2974b8e9947e47b":
        raise ValueError("Unexpected Pix2Text license")
    output.write(notice, "OCR Engine/math/LICENSE.txt")
    output.write(project / "ocr-requirements.txt", "OCR Engine/ocr-requirements.txt")
    print(f"Packaged {len(output.infolist())} runtime files.", flush=True)
