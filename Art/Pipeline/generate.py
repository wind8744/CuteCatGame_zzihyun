"""spec.json 에서 그림을 만든다 (ComfyUI 필요). 결과 원본 PNG 는 --out 아래에 쌓인다.

  python generate.py ref Hero                          기준 그림
  python generate.py pose Hero --fur cheese_tabby --pose stand
  python generate.py face Hero --fur white --expr happy
  python generate.py prop tree
  python generate.py village tree                     마을 그림 (spec 의 village.items) → Art/Village/tree.png
  python generate.py village all
  python generate.py creature Chicken                 목장 동물·펫의 몸 (spec 의 creatures.items) → Art/Creatures/Chicken.png
  python generate.py creature all
오려 내기(배경 지우기)는 이 스크립트의 일이 아니다. postprocess.py 를 쓴다.

환경변수: COMFY_URL (기본 http://127.0.0.1:8188), COMFY_DIR (ComfyUI 폴더. 모델 파일 확인용, 없어도 된다).
이미 있는 파일은 다시 만들지 않는다 (--force 로 덮어쓴다)."""
import argparse
import json
import os
import sys

import comfy_client as cc
import comfy_graphs as cg
import postprocess as pp
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_OUT = os.path.normpath(os.path.join(HERE, "..", "Cats"))
VILLAGE_OUT = os.path.normpath(os.path.join(HERE, "..", "Village"))
CREATURES_OUT = os.path.normpath(os.path.join(HERE, "..", "Creatures"))


def load_spec():
    with open(os.path.join(HERE, "spec.json"), encoding="utf-8") as f:
        return json.load(f)


def pose_common(common, p):
    """자세별 덮어쓰기: negative_extra (부정어 추가), ip_end_at (IP-Adapter 를 진행의 앞부분에만)."""
    c = dict(common)
    if p.get("negative_extra"):
        c["negative"] = common["negative"] + ", " + p["negative_extra"]
    if "ip_end_at" in p:
        c["ip_adapter"] = dict(common["ip_adapter"], end_at=p["ip_end_at"])
    return c


def pose_tags(cat, coat, p, pose_tags_text):
    """pose_template 을 채우고 drop_tags 에 든 조각(예: 잠 자세의 'big round eyes')을 뺀다."""
    tags = cat["pose_template"].format(coat=coat, pose=pose_tags_text)
    drop = set(p.get("drop_tags", []))
    return ", ".join(t for t in (x.strip() for x in tags.split(",")) if t not in drop) if drop else tags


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
        common = pose_common(self.common, p)
        if p.get("base") == "stand":  # 서기 그림을 그대로 바탕으로 얼굴만 다시 그린다 (슬픔: 몸이 서기와 같다)
            return self.inpaint(name, cat, f["coat"], fur, pose, os.path.join(self.out, name, f"{fur}_stand.png"),
                                p["inpaint"])
        if p.get("ip_ref", cat.get("ip_ref")) == "stand" and pose != "stand":
            # 그 털의 서기 그림을 IP-Adapter 에 넣는다. 흰 기준 그림보다 털 색·무늬·눈이 서기와 같아진다 (S3d)
            crop = os.path.join(self.out, name, f"ipref_{fur}.png")
            Image.open(os.path.join(self.out, name, f"{fur}_stand.png")).convert("RGB") \
                .crop(tuple(cat.get("stand_crop", cat["ref_crop"]))).save(crop)
            ref_name = cc.upload_image(crop, f"catart_{name}_ipref_{fur}.png")
        if p["silhouette"] == "reference":
            sil_src = ref_path
        elif p["silhouette"] == "file":  # 다른 고양이의 잘 된 자세 초안을 빌린다 (out 기준 경로, S3d)
            sil_src = os.path.join(self.out, p["silhouette_file"])
        else:  # 흰 털 기본 프롬프트로 자세 초안을 한 장 만들고 그 외곽선을 쓴다
            white = cat["furs"].get("white", {"coat": "white cat"})["coat"]
            tags = pose_tags(cat, white, p, p.get("draft_tags", p["tags"]))
            sil_src = self._run(cg.txt2img(common, tags, p["draft_seed"]),
                                os.path.join(self.out, name, f"draft_{pose}_{p['draft_seed']}.png"), f"{name} 자세 초안 {pose}")
        sc = self.common["silhouette"]
        sil = pp.silhouette(sil_src, sc["color_distance"], sc["erode_iterations"], p.get("silhouette_min_component_ratio"))
        sil_path = os.path.join(self.out, name, f"sil_{fur}_{pose}.png")
        sil.save(sil_path)
        sil_name = cc.upload_image(sil_path, f"catart_{name}_sil_{fur}_{pose}.png")
        tags = pose_tags(cat, f["coat"], p, p["tags"])
        weight = p.get("ip_weight", f.get("stand_ip_weight") if p.get("ip_ref", cat.get("ip_ref")) == "stand"
                       and pose != "stand" else None) or f.get("ip_weight", self.common["ip_adapter"]["weight"])
        g = cg.pose(common, tags, p["seed"], weight, ref_name, sil_name)
        inp = p.get("inpaint")
        dst = os.path.join(self.out, name, f"{fur}_{pose}{'_base' if inp else ''}.png")
        out = self._run(g, dst, f"{name} {fur} {pose} (IP {weight})")
        if inp:  # 자세 그림의 일부(감은 눈 등)만 다시 그린다. 결과가 <털>_<자세>.png
            out = self.inpaint(name, cat, f["coat"], fur, pose, out, inp)
        return out

    def inpaint(self, name, cat, coat, fur, pose, base, inp):
        """base 그림에서 inp["ellipses"] (1024 기준 타원들) 만 inp["tags"] 로 다시 그리고 나머지는 원본을 붙인다."""
        fi = self.common["face_inpaint"]
        mask = os.path.join(self.out, name, f"mask_{fur}_{pose}.png")
        pp.face_mask(self.common["size"], inp["ellipses"], inp.get("mask_blur", fi["mask_blur"])).save(mask)
        if inp.get("prefill"):  # 지울 것(뜬 눈)이 다시 비치지 않게 타원을 털 색으로 먼저 칠한다
            im = Image.open(base).convert("RGB")
            d = ImageDraw.Draw(im)
            for e in inp["ellipses"]:
                d.ellipse(tuple(e), fill=tuple(inp["prefill"]))
            for a in inp.get("prefill_arcs", []):  # 감은 눈 밑그림: 상자 (x0,y0,x1,y1) 아래쪽 반원 호
                d.arc(tuple(a), 0, 180, fill=tuple(inp.get("arc_color", [40, 30, 30])), width=inp.get("arc_width", 6))
            base = os.path.join(self.out, name, f"prefill_{fur}_{pose}.png")
            im.save(base)
        base_name = cc.upload_image(base, f"catart_{name}_{fur}_{pose}_base.png")
        mask_name = cc.upload_image(mask, f"catart_{name}_{fur}_{pose}_mask.png")
        common = dict(self.common, negative=self.common["negative"] + ", " + inp["negative_extra"]) \
            if inp.get("negative_extra") else self.common
        common = dict(common, face_inpaint=dict(fi, denoise=inp.get("denoise", fi["denoise"])))
        tags = inp.get("template", cat["face_template"]).format(coat=coat, face=inp["tags"])
        g = cg.face(common, tags, inp["seed"], base_name, mask_name)
        return self._run(g, os.path.join(self.out, name, f"{fur}_{pose}.png"), f"{name} {fur} {pose} 인페인트")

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

    def village(self, name):
        """마을 그림 하나. 항목의 style(texture/prop)이 common.style 을 바꾸고 negative_extra 를 더한다.
        inpaint 가 있으면 다른 항목(base)의 그림에서 rects/ellipses 만 다시 그린다 (닫힌 부스)."""
        v = self.spec["village"]
        item = v["items"][name]
        common = dict(self.common, style=v["styles"][item.get("style", "prop")])
        extra = ", ".join(x for x in (v.get("negative_extra"), item.get("negative_extra")) if x)
        if extra:
            common["negative"] = common["negative"] + ", " + extra
        dst = os.path.join(self.out, f"{name}.png")
        inp = item.get("inpaint")
        if inp:
            base = self.village(inp["base"])
            w, h = Image.open(base).size
            mask_im = Image.new("L", (w, h), 0)
            d = ImageDraw.Draw(mask_im)
            for r in inp.get("rects", []):
                d.rectangle(tuple(r), fill=255)
            for e in inp.get("ellipses", []):
                d.ellipse(tuple(e), fill=255)
            mask = os.path.join(self.out, f"mask_{name}.png")
            mask_im.filter(ImageFilter.GaussianBlur(inp.get("mask_blur", 8))).convert("RGB").save(mask)
            base_name = cc.upload_image(base, f"village_{name}_base.png")
            mask_name = cc.upload_image(mask, f"village_{name}_mask.png")
            common["face_inpaint"] = dict(common["face_inpaint"], denoise=inp.get("denoise", 0.9))
            g = cg.face(common, item["tags"], item["seed"], base_name, mask_name)
        else:
            g = cg.txt2img(common, item["tags"], item["seed"], item.get("width"), item.get("height"))
        return self._run(g, dst, f"마을 {name} (시드 {item['seed']})")

    def creature(self, name):
        """목장 동물·펫의 몸 한 장. 프롬프트만으로 그린다 (화풍은 고양이와 같은 common.style). 겉선·눈·표정은 make_creatures.py 가 그린다."""
        item = self.spec["creatures"]["items"][name]
        common = dict(self.common)
        if item.get("negative_extra"):
            common["negative"] = common["negative"] + ", " + item["negative_extra"]
        g = cg.txt2img(common, item["tags"], item["seed"])
        return self._run(g, os.path.join(self.out, f"{name}.png"), f"동물 {name} (시드 {item['seed']})")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("kind", choices=["ref", "pose", "face", "prop", "village", "creature"])
    ap.add_argument("name", help="고양이 이름(Hero) 또는 소품 이름(tree)")
    ap.add_argument("--fur", help="털 이름. all 이면 전부")
    ap.add_argument("--pose", help="자세 이름. all 이면 전부")
    ap.add_argument("--expr", help="표정 이름. all 이면 전부")
    ap.add_argument("--base", help="표정을 그릴 바탕 PNG (기본: 기준 그림)")
    ap.add_argument("--out", help="원본을 모을 폴더 (기본 Art/Cats, village 는 Art/Village, creature 는 Art/Creatures)")
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--comfy-dir", help="ComfyUI 폴더 (기본 환경변수 COMFY_DIR)")
    a = ap.parse_args(argv)
    spec = load_spec()
    default_out = {"village": VILLAGE_OUT, "creature": CREATURES_OUT}.get(a.kind, DEFAULT_OUT)
    r = Runner(spec, a.out or default_out, a.force, a.comfy_dir)
    if a.kind == "creature":
        items = spec["creatures"]["items"]
        for n in (list(items) if a.name == "all" else a.name.split(",")):
            if a.name == "all" and items[n].get("procedural"):
                print(f"코드로 그리는 종, 건너뜀: {n} (make_creatures.py)")   # 이름을 직접 주면 다시 시도해 볼 수 있다
                continue
            r.creature(n)
        return 0
    if a.kind == "village":
        for n in (list(spec["village"]["items"]) if a.name == "all" else a.name.split(",")):
            r.village(n)
        return 0
    if a.kind == "prop":
        r.prop(a.name)
        return 0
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
