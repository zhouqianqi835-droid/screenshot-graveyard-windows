"""Screenshot Graveyard's offline OCR worker. Only pixel buffers cross the pipe."""
import base64
import hashlib
import os
from pathlib import Path
import struct
import sys

os.environ["OPENBLAS_NUM_THREADS"] = "1"
os.environ["OMP_NUM_THREADS"] = "2"
os.environ["OPENCV_OPENCL_RUNTIME"] = "disabled"

def offline(event, args):
    if event in {"socket.connect", "socket.getaddrinfo", "socket.sendto"}:
        raise PermissionError("Network disabled in the local OCR worker")

sys.addaudithook(offline)
reply = sys.stdout.buffer
sys.stdout = sys.stderr
import cv2
import numpy as np
import onnxruntime as ort
from rapidocr import RapidOCR

ort.disable_telemetry_events()
cv2.setNumThreads(1)
models = Path(__file__).resolve().parent / "packages" / "rapidocr" / "models"
def model(name, digest):
    path = models / ("PP-OCRv6_" + name + "_small.onnx")
    if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
        raise RuntimeError("Missing or damaged local OCR model")
    return str(path)

engine = RapidOCR(params={
    "Global.use_cls": False,
    "Global.log_level": "error",
    "Global.text_score": 0.63,
    "Global.max_side_len": 3200,
    "EngineConfig.onnxruntime.intra_op_num_threads": 3,
    "EngineConfig.onnxruntime.inter_op_num_threads": 1,
    "Det.limit_type": "max",
    "Det.limit_side_len": 1536,
    "Det.model_path": model("det","090f04abcd9d9a7498bc4ebf677e4cb9bdce1fe4197ddb7e529f1ef44e1ff94f"),
    "Rec.model_path": model("rec","6f327246b50388f3c176ae304bd95767ea6dc0c9ae92153ef8cbe210b3c14884"),
})

def read_text(frame):
    h, w = frame.shape[:2]
    if max(h,w) < 1152:
        k = min(2.0, 1152 / max(h,w))
        frame = cv2.resize(frame, None, fx=k, fy=k, interpolation=cv2.INTER_CUBIC)
    result = engine(frame, use_cls=False)
    return "\n".join(t.strip() for t in (result.txts or ()) if t.strip())

def serve():
    source = sys.stdin.buffer
    while header := source.read(8):
        w, h = struct.unpack("<II", header)
        if not (0 < w <= 3200 and 0 < h <= 3200):
            break
        data = source.read(w*h*3)
        if len(data) != w*h*3:
            break
        try:
            text = read_text(np.frombuffer(data, np.uint8).reshape(h,w,3))
            reply.write(b"OK:" + base64.b64encode(text.encode("utf8")) + b"\n")
        except Exception:
            reply.write(b"ERROR\n")
        reply.flush()

if __name__ == "__main__":
    serve()

