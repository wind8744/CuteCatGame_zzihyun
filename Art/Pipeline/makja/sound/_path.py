"""공통 소리 파이프라인(Art/Pipeline/sound) 을 가져올 수 있게 한다. 이 폴더의 모듈은 다른 것보다 먼저 이것을 가져온다."""
import sys
from pathlib import Path

SHARED = Path(__file__).resolve().parents[2] / "sound"
if str(SHARED) not in sys.path:
    sys.path.insert(0, str(SHARED))
