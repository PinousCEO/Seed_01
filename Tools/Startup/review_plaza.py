"""Compare the roof proportions of a saved, unobstructed plaza with the original art."""
import argparse
import os
from pathlib import Path
import sys

os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")
os.environ.setdefault("MKL_NUM_THREADS", "1")
import numpy as np
from PIL import Image


ART = Path(__file__).resolve().parents[2] / "Codex_01/Assets/SevenBells/Content/Plaza/PlazaSpring.png"


def normalize(rows):
    centered = rows - rows.mean(axis=1, keepdims=True)
    return centered / np.maximum(1, np.linalg.norm(centered, axis=1, keepdims=True))


def measure(frame, area=None):
    x, y, w, h = area or (0, 0, *frame.size)
    if min(x, y) < 0 or w < 240 or h < w or x + w > frame.width or y + h > frame.height:
        raise ValueError("Expected a portrait plaza frame at least 240 pixels wide")
    with Image.open(ART) as painting:
        # The old projection stretched the first 278 source rows separately.
        roofs = np.asarray(painting.convert("L"), dtype=np.float32)[:278]
    # Sample the central roofs, away from shortcuts. Match scan lines independently
    # so the wallet, drifting smoke or a partly restored town can obscure some rows.
    xx = np.linspace(.307 * w, .765 * w, 144).astype(int)
    yy = np.arange(0, min(h, w), max(1, round(w / 440)))
    pixels = np.asarray(frame.convert("L"), dtype=np.float32)
    sample = normalize(pixels[(y + yy)[:, None], x + xx])

    def match(zoom):
        sx = zoom * w / roofs.shape[1]
        u = (xx + .5 - w / 2) / sx + (roofs.shape[1] - 1) / 2
        i = u.astype(int)
        source = roofs[:, i] + (roofs[:, i + 1] - roofs[:, i]) * (u - i).astype(np.float32)
        similarity = sample @ normalize(source).T
        best = similarity.max(axis=1)
        return np.maximum(best - .72, 0).sum(), zoom, best, similarity.argmax(axis=1)

    _, peak, _, _ = max(map(match, np.arange(.95, 1.21, .01)), key=lambda r: r[0])
    _, zoom, score, rows = max(map(match, peak + np.arange(-10, 11) * .001), key=lambda r: r[0])
    keep = score >= .84
    for attempt in range(2):
        if keep.sum() < 20 or np.ptp(rows[keep]) < 100:
            raise ValueError("Too few matching rows to verify the roof. Check the frame manually.")
        sy, offset = np.polyfit(rows[keep], yy[keep], 1)
        if attempt == 0:
            keep &= np.abs(rows * sy + offset - yy) < max(3, w * .006)
    sx = zoom * w / roofs.shape[1]
    return sx, sy, int(keep.sum())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("saved", type=Path)
    parser.add_argument("--area", nargs=4, type=int, metavar=("X", "Y", "WIDTH", "HEIGHT"),
                        help="Measure one full portrait panel of a comparison sheet")
    args = parser.parse_args()
    try:
        with Image.open(args.saved) as frame:
            sx, sy, count = measure(frame, args.area)
    except (ValueError, OSError) as error:
        sys.exit(str(error))
    print(f"{args.saved.name} roof: x={sx:.4f}, y={sy:.4f}, y/x={sy/sx:.3f} ({count} matched rows)")
    if abs(sy / sx - 1) > .02:
        sys.exit("FAIL roof proportions differ by more than 2%")
    print("PASS roof proportions")
