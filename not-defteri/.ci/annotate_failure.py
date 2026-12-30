"""Gradle günlüğündeki ve test raporlarındaki hataları GitHub açıklamasına dönüştürür."""
import glob
import re
import sys
import xml.etree.ElementTree as ElementTree

MAX_LENGTH = 12_000


def annotate(title: str, lines: list[str]) -> None:
    if not lines:
        return
    message = "\n".join(lines)[:MAX_LENGTH]
    escaped = message.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")
    print(f"::error title={title}::{escaped}")


def main(log_path: str) -> None:
    with open(log_path, encoding="utf-8", errors="replace") as log:
        lines = [line.rstrip() for line in log]
    compiler = [re.sub(r"file://\S*?/not-defteri/", "", line) for line in lines if line.startswith("e: ")]
    annotate("Derleyici", list(dict.fromkeys(compiler)))

    reasons: list[str] = []
    for index, line in enumerate(lines):
        if line.startswith("* What went wrong"):
            reasons += [part for part in lines[index + 1:index + 25] if part and not part.startswith("* Try")]
    annotate("Gradle", reasons)

    failures: list[str] = []
    for path in glob.glob("**/build/**/TEST-*.xml", recursive=True):
        for case in ElementTree.parse(path).getroot().iter("testcase"):
            for failure in list(case.findall("failure")) + list(case.findall("error")):
                failures.append(f"{case.get('classname')}.{case.get('name')}: {(failure.text or '')[:900]}")
    annotate("Testler", failures)

    lint: list[str] = []
    for path in glob.glob("app/build/reports/lint-results-*.xml"):
        for issue in ElementTree.parse(path).getroot().iter("issue"):
            if issue.get("severity") in ("Error", "Fatal"):
                location = issue.find("location")
                place = f"{location.get('file')}:{location.get('line')}" if location is not None else ""
                lint.append(f"{issue.get('id')}: {issue.get('message')} {place}")
    annotate("Lint", lint)


def annotate_device(instrument_path: str, crash_path: str) -> None:
    with open(instrument_path, encoding="utf-8", errors="replace") as log:
        output = [line.rstrip() for line in log]
    # Yığın izinin yalnızca ileti ve uygulamaya ait satırları işe yarar.
    useful = [line for line in output if re.search(r"INSTRUMENTATION_STATUS: (stack|test)=|notdefteri|Exception|Error|^Caused|FAILURES", line)]
    annotate("Emulator", list(dict.fromkeys(useful)))
    with open(crash_path, encoding="utf-8", errors="replace") as log:
        annotate("Cokme", [line.rstrip()[31:] for line in log][:80])


if __name__ == "__main__":
    if sys.argv[1] == "--device":
        annotate_device(sys.argv[2], sys.argv[3])
    else:
        main(sys.argv[1])
