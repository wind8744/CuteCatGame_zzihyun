"""캡처에 색각 흉내를 씌운다 (M1 §4 접근성). 원본, 적색약맹(protan), 녹색약맹(deutan), 청색약맹(tritan)을 나란히 붙인다.

쓰는 법: python3 art_review_color.py <나올 그림.png> <한 장의 높이> <캡처.png>...

행렬은 Machado, Oliveira, Fernandes (2009) 의 심한 정도 1.0 이고, 선형 RGB 에서 곱한다.
"""
import sys

import numpy as np
from PIL import Image

GAP = 8
SIMULATIONS = (
    ((0.152286, 1.052583, -0.204868), (0.114503, 0.786281, 0.099216), (-0.003882, -0.048116, 1.051998)),
    ((0.367322, 0.860646, -0.227968), (0.280085, 0.672501, 0.047413), (-0.011820, 0.042940, 0.968881)),
    ((1.255528, -0.076749, -0.178779), (-0.078411, 0.930809, 0.147602), (0.004733, 0.691367, 0.303900)),
)


def simulate(image, matrix):
    srgb = np.asarray(image, dtype=np.float64) / 255.0
    linear = np.where(srgb <= 0.04045, srgb / 12.92, ((srgb + 0.055) / 1.055) ** 2.4)
    seen = np.clip(linear @ np.array(matrix).T, 0.0, 1.0)
    out = np.where(seen <= 0.0031308, seen * 12.92, 1.055 * seen ** (1 / 2.4) - 0.055)
    return Image.fromarray(np.round(out * 255.0).astype(np.uint8))


def main():
    out, height, files = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
    rows = []
    for name in files:
        image = Image.open(name).convert("RGB")
        image = image.resize((round(image.width * height / image.height), height), Image.LANCZOS)
        rows.append([image] + [simulate(image, matrix) for matrix in SIMULATIONS])
    width = max(sum(i.width + GAP for i in row) for row in rows)
    sheet = Image.new("RGB", (width, len(rows) * (height + GAP)), (60, 60, 60))
    for r, row in enumerate(rows):
        x = 0
        for image in row:
            sheet.paste(image, (x, r * (height + GAP)))
            x += image.width + GAP
    sheet.save(out)


if __name__ == "__main__":
    main()
