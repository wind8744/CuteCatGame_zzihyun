"""시험: 위로 밀치기의 세 시안 (Trial_ShoveBack.png).

python trial_shove_back.py  →  행 = 고양이, 열 = 두 팔을 V 로 든 것 (처음 것, Old_*_ShoveBack_V.png) · 한쪽 앞발을 내지르는 것 (고른 것) ·
두 앞발을 좁게 모은 것. 오른쪽은 같은 것의 실제 크기 (1170 화면의 절반).
"""
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(HERE))
import poses as P  # noqa: E402

if __name__ == "__main__":
    cats = list(P.CATS)
    c1, k = 300, .7175
    c2 = round(256 * k)
    w = Image.new("RGBA", (c1 * 3 + c2 * 3 + 40, c1 * len(cats)), "#aaa7b1")
    for j, cat in enumerate(cats):
        two = P.shove_back(cat, "two")[0].render()
        two.save(os.path.join(HERE, f"Old_{cat}_ShoveBack_Two.png"))
        ims = (Image.open(os.path.join(HERE, f"Old_{cat}_ShoveBack_V.png")).convert("RGBA"), P.shove_back(cat, "one")[0].render(), two)
        for i, im in enumerate(ims):
            w.alpha_composite(im.resize((c1, c1), Image.LANCZOS), (i * c1, j * c1))
            w.alpha_composite(im.resize((c2, c2), Image.LANCZOS), (c1 * 3 + 40 + i * c2, j * c1 + 70))
    w.convert("RGB").save(os.path.join(HERE, "Trial_ShoveBack.png"))
