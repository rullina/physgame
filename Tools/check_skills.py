"""Offline checks for the repository skill library. Does not run imported helpers."""

import ast
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SKILLS = ROOT / ".agents" / "skills"


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def check_links(path, body):
    for href in re.findall(r"\]\(([^)\n]*)\)", body):
        if href.startswith(("http:", "https:", "mailto:")):
            continue
        relative, _, anchor = href.partition("#")
        target = (path.parent / relative).resolve() if relative else path
        require(target.is_relative_to(ROOT) and target.exists(), f"{path.name}: broken {href}")
        if anchor and target.suffix == ".md":
            headers = re.findall(r"^#+ (.+)$", target.read_text("utf-8"), re.M)
            anchors = {re.sub(r"[^\w -]", "", h.lower()).replace(" ", "-") for h in headers}
            require(anchor in anchors, f"{path.name}: missing section {anchor}")


def main():
    rules = (ROOT / "AGENTS.md").read_text("utf-8")
    routes = set(re.findall(r"\]\(\.agents/skills/([\w-]+)/SKILL\.md\)", rules))
    names = set()
    for path in SKILLS.glob("*/SKILL.md"):
        body = path.read_text("utf-8")
        parts = body.split("---", 2)
        require(len(parts) == 3 and not parts[0], f"{path}: missing metadata")
        fields = dict(re.findall(r"^([\w-]+):\s*(.+)$", parts[1], re.M))
        name = fields.get("name", "").strip("\"'")
        require(name == path.parent.name and name not in names, f"{path}: bad or duplicate name")
        require(fields.get("description", "").strip(), f"{path}: missing description")
        names.add(name)
    require(routes == names and names, f"Skill routing mismatch: {routes ^ names}")
    for name in ("unity-pipeline", "unity-cli", "fix-3d-physics-collisions", "analyze-profiler-captures"):
        for file in ("LICENSE.md", "SECURITY.md"):
            require((SKILLS / name / file).is_file(), f"{name}: missing {file}")
    for name, file in (("gh-fix-ci", "LICENSE.txt"), ("playwright", "NOTICE.txt"),
                       ("playwright", "LICENSE.txt"), ("systematic-debugging", "LICENSE")):
        require((SKILLS / name / file).is_file(), f"{name}: missing {file}")
    for path in SKILLS.rglob("*.py"):
        ast.parse(path.read_text("utf-8"), filename=str(path))
    documents = [*ROOT.glob("*.md"), *(ROOT / "Docs").rglob("*.md"),
                 *(ROOT / ".github").rglob("*.md"), *SKILLS.rglob("*.md")]
    for path in documents:
        body = path.read_text("utf-8")
        check_links(path, body)
        require("\N{REPLACEMENT CHARACTER}" not in body, f"{path.name}: invalid text encoding")
    print(f"PASS: {len(names)} routed skills, {len(documents)} Markdown files, notices and Python syntax")


if __name__ == "__main__":
    main()
