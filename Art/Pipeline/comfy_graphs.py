"""spec.json 으로 ComfyUI API 형식 그래프를 만든다. 모든 노드에 _meta.title 이 있다."""


def compose(common, tags):
    """프롬프트 = 태그 + 화풍 + 품질. S0 에서 쓴 순서 그대로다."""
    return f"{tags}, {common['style']}, {common['quality']}"


def _node(class_type, title, inputs):
    return {"class_type": class_type, "inputs": inputs, "_meta": {"title": title}}


def _base(common, text):
    """체크포인트 + 긍정/부정 프롬프트."""
    return {
        "1": _node("CheckpointLoaderSimple", "Load Animagine checkpoint", {"ckpt_name": common["checkpoint"]}),
        "2": _node("CLIPTextEncode", "Positive prompt", {"clip": ["1", 1], "text": text}),
        "3": _node("CLIPTextEncode", "Negative prompt", {"clip": ["1", 1], "text": common["negative"]}),
    }


def _sampler(common, seed, model, latent, denoise):
    return _node("KSampler", "Sample", {
        "model": model, "positive": ["2", 0], "negative": ["3", 0], "latent_image": latent,
        "seed": seed, "steps": common["steps"], "cfg": common["cfg"],
        "sampler_name": common["sampler"], "scheduler": common["scheduler"], "denoise": denoise})


def _output(images):
    return _node("PreviewImage", "Output image", {"images": images})


def txt2img(common, tags, seed, width=None, height=None):
    """기준 그림, 자세 초안, 소품: 프롬프트만으로 한 장. width/height 가 없으면 common["size"] 정사각형."""
    g = _base(common, compose(common, tags))
    size = common["size"]
    g["4"] = _node("EmptyLatentImage", "Empty latent",
                   {"width": width or size, "height": height or size, "batch_size": 1})
    g["5"] = _sampler(common, seed, ["1", 0], ["4", 0], 1.0)
    g["6"] = _node("VAEDecode", "Decode", {"samples": ["5", 0], "vae": ["1", 2]})
    g["7"] = _output(["6", 0])
    return g


def pose(common, tags, seed, ip_weight, ref_image, silhouette_image):
    """자세 그림: IP-Adapter 로 얼굴·털을, ControlNet(스크리블)으로 자세를 맞춘다.

    ref_image, silhouette_image 는 ComfyUI input 에 올린 파일 이름이다."""
    ip, cn = common["ip_adapter"], common["controlnet"]
    g = txt2img(common, tags, seed)
    g["20"] = _node("IPAdapterModelLoader", "Load IP-Adapter", {"ipadapter_file": ip["model"]})
    g["21"] = _node("CLIPVisionLoader", "Load CLIP vision", {"clip_name": ip["clip_vision"]})
    g["22"] = _node("LoadImage", "Reference face image", {"image": ref_image})
    g["23"] = _node("IPAdapterAdvanced", "Apply IP-Adapter (face and fur)", {
        "model": ["1", 0], "ipadapter": ["20", 0], "image": ["22", 0], "clip_vision": ["21", 0],
        "weight": ip_weight, "weight_type": ip["weight_type"], "combine_embeds": ip["combine_embeds"],
        "start_at": ip["start_at"], "end_at": ip["end_at"], "embeds_scaling": ip["embeds_scaling"]})
    g["30"] = _node("ControlNetLoader", "Load ControlNet union", {"control_net_name": cn["model"]})
    g["31"] = _node("SetUnionControlNetType", "Union type scribble", {"control_net": ["30", 0], "type": cn["type"]})
    g["32"] = _node("LoadImage", "Silhouette outline image", {"image": silhouette_image})
    g["33"] = _node("ControlNetApplyAdvanced", "Apply ControlNet (pose)", {
        "positive": ["2", 0], "negative": ["3", 0], "control_net": ["31", 0], "image": ["32", 0],
        "strength": cn["strength"], "start_percent": cn["start_percent"], "end_percent": cn["end_percent"]})
    g["5"]["inputs"].update({"model": ["23", 0], "positive": ["33", 0], "negative": ["33", 1]})
    return g


def face(common, tags, seed, base_image, mask_image):
    """표정: 기준 그림의 얼굴 타원만 다시 그리고(마스크 인페인트) 나머지는 원본을 합성한다."""
    fi = common["face_inpaint"]
    g = _base(common, compose(common, tags))
    g["10"] = _node("LoadImage", "Base image", {"image": base_image})
    g["11"] = _node("LoadImageMask", "Face mask", {"image": mask_image, "channel": "red"})
    g["12"] = _node("VAEEncode", "Encode base", {"pixels": ["10", 0], "vae": ["1", 2]})
    g["13"] = _node("SetLatentNoiseMask", "Mask latent to face", {"samples": ["12", 0], "mask": ["11", 0]})
    g["5"] = _sampler(common, seed, ["1", 0], ["13", 0], fi["denoise"])
    g["6"] = _node("VAEDecode", "Decode", {"samples": ["5", 0], "vae": ["1", 2]})
    g["14"] = _node("ImageCompositeMasked", "Paste face over base", {
        "destination": ["10", 0], "source": ["6", 0], "x": 0, "y": 0, "resize_source": False, "mask": ["11", 0]})
    g["7"] = _output(["14", 0])
    return g
