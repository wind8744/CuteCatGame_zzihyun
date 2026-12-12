"""NUnit 결과 XML 에서 합계와 실패한 테스트만 뽑는다. 쓰는 법: failures.py <results.xml>"""
import sys
import xml.etree.ElementTree as ET

root = ET.parse(sys.argv[1]).getroot()
run = root if root.tag == "test-run" else root.find("test-run")
a = run.attrib
print(f"합계 {a.get('total')} · 통과 {a.get('passed')} · 실패 {a.get('failed')} · 건너뜀 {a.get('skipped')} · {float(a.get('duration', 0)):.0f}초")
for case in run.iter("test-case"):
    if case.get("result") != "Failed":
        continue
    msg = (case.findtext("failure/message") or "").strip().splitlines()
    trace = (case.findtext("failure/stack-trace") or "").strip().splitlines()
    print(f"\n실패: {case.get('fullname')}")
    for line in msg[:6]:
        print(f"  {line}")
    for line in trace[:3]:
        print(f"    {line.strip()}")
