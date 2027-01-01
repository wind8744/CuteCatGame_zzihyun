"""page.html 에 sim.js 와 고양이 그림을 넣어 파일 하나로 만든다:  python3 build.py OUT.html"""
import base64, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art")
NAMES = {k: f"Busts/SPR_Bust_{k}" for k in ("Cheese", "CheeseGlad", "Mochi", "MochiGlad")}
NAMES.update({"ReachCheese": "Paws/SPR_Paw_ReachCheese", "ReachMochi": "Paws/SPR_Paw_ReachMochi"})
images = {k: "data:image/png;base64," + base64.b64encode(open(os.path.join(ART, v + ".png"), "rb").read()).decode() for k, v in NAMES.items()}
page = open(os.path.join(HERE, "page.html"), encoding="utf-8").read()
page = page.replace("/*SIM*/", open(os.path.join(HERE, "sim.js"), encoding="utf-8").read()).replace("/*IMAGES*/{}", json.dumps(images))
open(sys.argv[1], "w", encoding="utf-8").write(page)
