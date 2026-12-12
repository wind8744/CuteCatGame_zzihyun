"""spec.json 에서 그림을 만든다 (ComfyUI 필요). 결과 원본 PNG 는 --out 아래에 쌓인다.

  python generate.py ref Hero                          기준 그림
  python generate.py pose Hero --fur cheese_tabby --pose stand
  python generate.py face Hero --fur white --expr happy
  python generate.py prop tree
  python generate.py cutout --out DIR  → postprocess.py 를 쓴다

환경변수: COMFY_URL (기본 http://127.0.0.1:8188), COMFY_DIR (ComfyUI 폴더. 모델 파일 확인용, 없어도 된다).
이미 있는 파일은 다시 만들지 않는다 (--force 로 덮어쓴다)."""
import argparse
import json
import os
import sys

import comfy_client as cc
import comfy_graphs as cg
import postprocess as pp
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_OUT = os.path.normpath(os.path.join(HERE, "..", "Cats"))


def load_spec():
    with open(os.path.join(HERE, "spec.json"), encoding="utf-8") as f:
        return json.load(f)


class Runner:
    def __init__(self, spec, out, force=False, comfy_dir=None):
        self.spec, self.common, self.out = spec, spec["common"], out
        self.force, self.comfy_dir = force, comfy_dir or os.environ.get("COMFY_DIR")

    def _run(self, graph, dst, what):
        """이미 있으면 건너뛴다. 아니면 제출하고 기다려 dst 에 쓴다."""
        if os.path.exists(dst) and not self.force:
            print(f"있음, 건너뜀: {dst}")
            return dst
        problems = cc.preflight(graph, self.comfy_dir)
        if problems:
            raise SystemExit("사전 점검 실패:\n  " + "\n  ".join(problems))
        print(f"{what} → {dst}")
        data = cc.run(graph)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        with open(dst, "wb") as f:
            f.write(data)
        return dst

    def _cat(self, name):
        cat = self.spec["cats"].get(name)
        if cat is None:
            raise SystemExit(f"spec 에 없는 고양이: {name}")
        if cat.get("status") == "placeholder":
            print(f"주의: {name} 은 자리표시자다. spec.json 을 먼저 채울 것")
        return cat

    def ref(self, name):
        cat = self._cat(name)
        g = cg.txt2img(self.common, cat["reference"]["tags"], cat["reference"]["seed"])
        return self._run(g, os.path.join(self.out, name, "ref.png"), f"{name} 기준 그림")

    def _upload_ref(self, name, cat):
        ref = self.ref(name)
        crop = os.path.join(self.out, name, "ref_crop.png")
        Image.open(ref).convert("RGB").crop(tuple(cat["ref_crop"])).save(crop)
        return cc.upload_image(crop, f"catart_{name}_ref.png"), ref

    def pose(self, name, fur, pose):
        cat = self._cat(name)
        fur = fur or cat["default_fur"]
        f, p = cat["furs"][fur], dict(cat["poses"][pose])
        p.update(p.get("fur_overrides", {}).get(fur, {}))  # 다시 뽑기: 털마다 시드만 바꾼다
        ref_name, ref_path = self._upload_ref(name, cat)
        if p["silhouette"] == "reference":
            sil_src = ref_path
        else:  # 흰 털 기본 프롬프트로 자세 초안을 한 장 만들고 그 외곽선을 쓴다
            white = cat["furs"].get("white", {"coat": "white cat"})["coat"]
            tags = cat["pose_template"].format(coat=white, pose=p["tags"])
            sil_src = self._run(cg.txt2img(self.common, tags, p["draft_seed"]),
                                os.path.join(self.out, name, f"draft_{pose}_{p['draft_seed']}.png"), f"{name} 자세 초안 {pose}")
        sc = self.common["silhouette"]
        sil = pp.silhouette(sil_src, sc["color_distance"], sc["erode_iterations"])
        sil_path = os.path.join(self.out, name, f"sil_{fur}_{pose}.png")
        sil.save(sil_path)
        sil_name = cc.upload_image(sil_path, f"catart_{name}_sil_{fur}_{pose}.png")
        tags = cat["pose_template"].format(coat=f["coat"], pose=p["tags"])
        weight = p.get("ip_weight", f.get("ip_weight", self.common["ip_adapter"]["weight"]))
        g = cg.pose(self.common, tags, p["seed"], weight, ref_name, sil_name)
        return self._run(g, os.path.join(self.out, name, f"{fur}_{pose}.png"), f"{name} {fur} {pose} (IP {weight})")

    def face(self, name, fur, expr, base=None):
        cat = self._cat(name)
        fur = fur or "white"
        e, fi = cat["expressions"][expr], self.common["face_inpaint"]
        base = base or self.ref(name)
        mask = os.path.join(self.out, name, "face_mask.png")
        os.makedirs(os.path.dirname(mask), exist_ok=True)
        pp.face_mask(self.common["size"], fi["mask_ellipse"], fi["mask_blur"]).save(mask)
        base_name = cc.upload_image(base, f"catart_{name}_face_base.png")
        mask_name = cc.upload_image(mask, "catart_face_mask.png")
        tags = cat["face_template"].format(coat=cat["furs"][fur]["coat"], face=e["face"])
        g = cg.face(self.common, tags, e["seed"], base_name, mask_name)
        return self._run(g, os.path.join(self.out, name, f"{fur}_face_{expr}.png"), f"{name} {fur} 표정 {expr}")

    def prop(self, name):
        item = self.spec["props"]["items"][name]
        tags = item["tags"]
        g = cg.txt2img(self.common, tags, item["seed"])
        return self._run(g, os.path.join(self.out, "props", f"{name}.png"), f"소품 {name}")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("kind", choices=["ref", "pose", "face", "prop"])
    ap.add_argument("name", help="고양이 이름(Hero) 또는 소품 이름(tree)")
    ap.add_argument("--fur", help="털 이름. all 이면 전부")
    ap.add_argument("--pose", help="자세 이름. all 이면 전부")
    ap.add_argument("--expr", help="표정 이름. all 이면 전부")
    ap.add_argument("--base", help="표정을 그릴 바탕 PNG (기본: 기준 그림)")
    ap.add_argument("--out", default=DEFAULT_OUT, help="원본을 모을 폴더 (기본 Art/Cats)")
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--comfy-dir", help="ComfyUI 폴더 (기본 환경변수 COMFY_DIR)")
    a = ap.parse_args(argv)
    spec = load_spec()
    r = Runner(spec, a.out, a.force, a.comfy_dir)
    if a.kind == "prop":
        return r.prop(a.name)
    cat = spec["cats"].get(a.name, {})

    def pick(value, table, default=None):
        if value == "all":
            return list(table)
        return [value or default]

    if a.kind == "ref":
        r.ref(a.name)
    elif a.kind == "pose":
        for fur in pick(a.fur, cat.get("furs", {}), cat.get("default_fur")):
            for pose in pick(a.pose, cat.get("poses", {}), "stand"):
                r.pose(a.name, fur, pose)
    else:
        for fur in pick(a.fur, cat.get("furs", {}), "white"):
            for expr in pick(a.expr, cat.get("expressions", {})):
                r.face(a.name, fur, expr, a.base)


if __name__ == "__main__":
    sys.exit(main())
