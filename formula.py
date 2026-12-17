"""Offline, single-equation Pix2Text-MFR 1.5 worker. Emits plain text only."""
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import struct
import sys

os.environ["OPENBLAS_NUM_THREADS"] = "1"

def offline(event, args):
    if event in ("socket.connect", "socket.getaddrinfo", "socket.sendto"):
        raise PermissionError("Network disabled")

sys.addaudithook(offline)
reply = sys.stdout.buffer
sys.stdout = sys.stderr
import numpy as np
import onnxruntime as ort
from PIL import Image, ImageOps

ort.disable_telemetry_events()
folder = Path(__file__).resolve().parent / "math"
def verify(name, expected):
    path = folder / name
    with path.open("rb") as f:
        if hashlib.file_digest(f,"sha256").hexdigest() != expected:
            raise ValueError("Formula model checksum mismatch")
    return str(path)

opts = ort.SessionOptions()
opts.intra_op_num_threads = 3
opts.inter_op_num_threads = 1
opts.add_session_config_entry("session.intra_op.allow_spinning","0")
def session(name, digest):
    return ort.InferenceSession(verify(name,digest), opts, providers=["CPUExecutionProvider"])

encoder = session("encoder_model.onnx","080a3f660f08bc9ebcacdd96e34be6b6400f8c7e62d7cd0dd8251badc37f610b")
decoder = session("decoder_model.onnx","917deb98e91a0453c5f234f58a0f32f9fb037de8527c7eb4ed394daf9e692f2a")
with open(verify("tokenizer.json","4ffbeb2143e6a38324bb6111b7a8109530d38a076a8439aa5777535f0a32758a"), encoding="utf-8") as f:
    vocab = {idx:token for token,idx in json.load(f)["model"]["vocab"].items()}

# Reverse the ByteLevel vocabulary mapping. The encoder consumes pixels,
# so no tokenizer library or separate text encoding step is needed.
literal = [*range(33,127),*range(161,173),*range(174,256)]
byte_map = {chr(i):i for i in literal}
byte_map.update({chr(i+256):b for i,b in enumerate(x for x in range(256) if x not in literal)})

def latex(ids):
    encoded = "".join(vocab[i] for i in ids)
    text = bytes(byte_map[c] for c in encoded).decode("utf-8").strip()
    # Compact token spacing, keeping command boundaries and prose intact.
    text = re.sub(r"\\operatorname(\*?)\s*\{\s*([a-zA-Z ]+)\s*\}",
                  lambda m:r"\operatorname"+m[1]+"{"+m[2].replace(" ","")+"}",text)
    if not re.search(r"\\(?:text|mbox|begin|verb|hspace)",text):
        # Remove optional kerning outside prose. Keep a delimiter between a
        # control word and a following letter so that \pi x never becomes \pix.
        text = re.sub(r"(?<!\\)\\[!, ]"," ",text)
        tokens = re.findall(r"\\[a-zA-Z]+|\\.|[^\s]",text)
        result = []
        for i,part in enumerate(tokens):
            if i and part[0].isalpha() and re.fullmatch(r"\\[a-zA-Z]+",tokens[i-1]):
                result.append(" ")
            result.append(part)
        return "".join(result)
    text = re.sub(r"(?<!\\) +(?=[{}^_=+\-(),])","",text)
    text = re.sub(r"(?<=[{^_=+\-(]) +","",text)
    return text

def recognize(frame,limit=256):
    image = Image.fromarray(frame[:,:,::-1])
    gray = np.asarray(image.convert("L"))
    if int(gray.max())-int(gray.min()) < 12:
        return ""
    if np.median(gray)<128:
        image = ImageOps.invert(image)
    image = ImageOps.expand(image, border=7, fill="white")
    image = image.resize((384,384),Image.Resampling.BICUBIC)
    pixels = np.asarray(image,dtype=np.float32)/127.5-1
    state = encoder.run(None,{"pixel_values":pixels.transpose(2,0,1)[None]})[0]
    ids = [1]
    for _ in range(limit):
        logits = decoder.run(None,{"input_ids":np.array([ids],np.int64),
                                   "encoder_hidden_states":state})[0]
        choice = int(logits[0,-1].argmax())
        if choice == 2:
            return latex(ids[1:])
        if choice<5:
            return ""
        ids.append(choice)
    return ""

def serve(read=recognize):
    pipe = sys.stdin.buffer
    while header := pipe.read(8):
        w,h = struct.unpack("<II",header)
        if not (0<w<=3200 and 0<h<=3200):
            break
        buf = pipe.read(w*h*3)
        if len(buf)!=w*h*3:
            break
        try:
            tex = read(np.frombuffer(buf,np.uint8).reshape(h,w,3))
            reply.write(b"OK:"+base64.b64encode(tex.encode("utf8"))+b"\n")
        except Exception:
            reply.write(b"ERROR\n")
        reply.flush()

if __name__=="__main__":
    serve()
