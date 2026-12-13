"""ComfyUI HTTP API 클라이언트. 주소는 환경변수 COMFY_URL (기본 http://127.0.0.1:8188)."""
import json
import os
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid

DEFAULT_URL = "http://127.0.0.1:8188"
POLL_SECONDS = 10


def base_url():
    return os.environ.get("COMFY_URL", DEFAULT_URL).rstrip("/")


def _json(req, timeout=60):
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return json.load(r)


def upload_image(path, name):
    """input 폴더로 올린다 (같은 이름이면 덮어쓴다). 반환: ComfyUI 가 쓰는 파일 이름."""
    boundary = uuid.uuid4().hex
    with open(path, "rb") as f:
        data = f.read()
    parts = []
    for k, v in (("overwrite", "true"), ("type", "input")):
        parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="{k}"\r\n\r\n{v}\r\n'.encode())
    parts.append((f'--{boundary}\r\nContent-Disposition: form-data; name="image"; filename="{name}"\r\n'
                  'Content-Type: image/png\r\n\r\n').encode() + data + b"\r\n")
    parts.append(f"--{boundary}--\r\n".encode())
    req = urllib.request.Request(base_url() + "/upload/image", data=b"".join(parts),
                                 headers={"Content-Type": f"multipart/form-data; boundary={boundary}"})
    return _json(req)["name"]


def submit(graph):
    """그래프를 큐에 넣고 prompt_id 를 돌려준다. 검증 오류는 예외로 올린다."""
    body = json.dumps({"prompt": graph, "client_id": "catart"}).encode()
    req = urllib.request.Request(base_url() + "/prompt", data=body, headers={"Content-Type": "application/json"})
    try:
        return _json(req)["prompt_id"]
    except urllib.error.HTTPError as e:
        raise RuntimeError(f"ComfyUI 가 그래프를 거부했다: {e.read().decode(errors='replace')[:2000]}") from e


def wait(prompt_id, timeout=3600, log=print):
    """history 를 POLL_SECONDS 마다 본다. 끝나면 outputs 를 돌려준다."""
    start = time.time()
    lost = 0
    while True:
        try:
            h = _json(urllib.request.Request(f"{base_url()}/history/{prompt_id}")).get(prompt_id)
            lost = 0
        except (urllib.error.URLError, OSError) as e:  # ComfyUI 가 메모리 부족으로 죽으면 여기로 온다
            lost += 1
            if lost >= 3:
                raise RuntimeError(f"ComfyUI 연결이 끊겼다 (죽었을 수 있다. 메모리를 확인하고 다시 띄울 것): {e}") from e
            h = None
        if h:
            status = h.get("status", {})
            if status.get("status_str") == "error":
                raise RuntimeError(f"ComfyUI 실행 오류: {json.dumps(status.get('messages', [])[-1:])[:1500]}")
            if status.get("completed") or h.get("outputs"):
                return h["outputs"]
        if time.time() - start > timeout:
            raise TimeoutError(f"{prompt_id}: {timeout}초 안에 끝나지 않았다")
        log(f"  ... {int(time.time() - start)} s")
        time.sleep(POLL_SECONDS)


def fetch_images(outputs):
    """outputs 의 모든 이미지를 PNG 바이트 목록으로 받는다."""
    result = []
    for node in outputs.values():
        for im in node.get("images", []):
            q = urllib.parse.urlencode({"filename": im["filename"], "subfolder": im.get("subfolder", ""),
                                        "type": im.get("type", "output")})
            with urllib.request.urlopen(f"{base_url()}/view?{q}", timeout=60) as r:
                result.append(r.read())
    return result


def run(graph, log=print):
    """제출 → 대기 → 첫 이미지 바이트."""
    pid = submit(graph)
    log(f"  prompt_id {pid}")
    images = fetch_images(wait(pid, log=log))
    if not images:
        raise RuntimeError("출력 이미지가 없다")
    return images[0]


def preflight(graph, comfy_dir=None):
    """필요한 노드 종류가 있는지, (경로를 알면) 모델 파일이 있는지 본다. 문제 목록을 돌려준다."""
    problems = []
    try:
        info = _json(urllib.request.Request(base_url() + "/object_info"), timeout=60)
    except (urllib.error.URLError, OSError) as e:
        return [f"ComfyUI 에 닿지 않는다 ({base_url()}): {e}"]
    for node in graph.values():
        if node["class_type"] not in info:
            problems.append(f"노드 없음: {node['class_type']}")
    if comfy_dir:
        sub = {"CheckpointLoaderSimple": ("checkpoints", "ckpt_name"), "ControlNetLoader": ("controlnet", "control_net_name"),
               "IPAdapterModelLoader": ("ipadapter", "ipadapter_file"), "CLIPVisionLoader": ("clip_vision", "clip_name")}
        for node in graph.values():
            if node["class_type"] in sub:
                folder, key = sub[node["class_type"]]
                p = os.path.join(comfy_dir, "models", folder, node["inputs"][key])
                if not os.path.exists(p):
                    problems.append(f"모델 파일 없음: models/{folder}/{node['inputs'][key]}")
    return problems
