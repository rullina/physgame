"""Package the current numbered desktop exercises as a single offline HTML file."""
from html import unescape
from pathlib import Path
import json
import re

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parent / "EGE"
OUTPUT = HERE / "Physics Arcade.html"
TOPICS = {
    14: "Projectile motion", 15: "Circular motion", 16: "Momentum and energy",
    17: "Spring oscillations", 18: "Ideal gases", 19: "DC circuits",
    20: "Magnetic fields", 21: "Thin lenses", 22: "Photoelectric effect",
    23: "Radioactive decay", 24: "Measurement uncertainty",
}


def read_game(path):
    n = int(path.stem)
    source = path.read_text(encoding="utf-8-sig")
    title = re.search(r"<title[^>]*>(.*?)</title>", source, re.I | re.S)
    if not title or "</html>" not in source.lower():
        raise ValueError(f"Incomplete game in {path.name}")
    external = re.search(
        r"""\b(?:localStorage|sessionStorage|document\.cookie)\b|\bfetch\s*\(|@import\s|"""
        r"""<(?:script|img|audio|video|source|link)\b[^>]*\b(?:src|href)\s*=\s*["'](?!data:|#)""",
        source, re.I)
    if external:
        raise ValueError(f"Check offline resource or storage use in {path.name} at {external[0]}")
    name, _, topic = unescape(title[1]).partition("·")
    topic = re.sub(r"\b" + str(n) + r"\b", "", topic).strip(" —/-")
    # Match source references and preset IDs, excluding SVG colors.
    ids = list(dict.fromkeys(re.findall(
        r"""(?:qid=|FIPI[ ·#]+|\b(?:qid|id|source)\s*:\s*["'])([A-Fa-f0-9]{6})\b""", source, re.I)))
    if not ids:
        raise ValueError(f"Missing FIPI references in {path.name}")
    return dict(number=n, name=name.strip(), topic=TOPICS.get(n, topic), ids=ids, html=source)


SHELL = r"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Physics Arcade</title>
<style>
*{box-sizing:border-box}
:root{color-scheme:dark;font:15px/1.25 'Segoe UI',system-ui,sans-serif;background:#0c1722;color:#fdf4dc}
body{margin:0;height:100vh;display:grid;grid-template-rows:48px minmax(0,1fr);overflow:hidden}
header{display:grid;grid-template-columns:1fr minmax(450px,650px) 1fr;align-items:center;gap:14px;
 padding:0 18px;background:#0d1b28;border-bottom:1px solid #294358}
.brand,.status,nav,button{display:flex;align-items:center;gap:9px;white-space:nowrap}
.brand{font-size:15px;font-weight:700;letter-spacing:-.18px}
.status{justify-self:end;font-size:13px;color:#bed2df;font-variant-numeric:tabular-nums}
.status strong{font-weight:650;color:#73e7cd}
button,select{font:inherit;color:inherit;cursor:pointer;height:34px;border-radius:7px;border:1px solid #38566a;background:#162a3a}
button{flex:none;font-size:13px;font-weight:600;padding:0 11px;gap:6px}
button svg{width:15px;height:15px;color:#76eacf}
button:hover,select:hover{background:#213d50;border-color:#72e6cc}
:focus-visible{outline:2px solid #ffc769;outline-offset:2px}
nav{gap:7px;min-width:0}
select{flex:1;min-width:0;width:100%;font-weight:600;font-size:14px;padding:0 10px}
option{background:#142a39;color:#fff6e6}
main{min-height:0;min-width:0}
iframe{display:block;width:100%;height:100%;border:0;background:#101e2c}
@media(max-width:1090px){header{grid-template-columns:auto 1fr auto;padding:0 10px}.totals{display:none}}
@media(max-width:850px){header{grid-template-columns:auto minmax(0,1fr)}.status,.brand span,button span{display:none}}
</style>
</head>
<body>
<header>
 <div class="brand">
  <svg width="27" height="27" viewBox="0 0 30 30" aria-hidden="true">
   <g fill="none" stroke="#73e7cd" stroke-width="1.5" transform="rotate(-35 15 15)">
    <ellipse cx="15" cy="15" rx="14" ry="6"/><ellipse cx="15" cy="15" rx="6" ry="14"/>
   </g><circle cx="15" cy="15" r="3.2" fill="#ffc769"/>
  </svg><span>Physics Arcade</span>
 </div>
 <nav aria-label="Switch games">
  <button id="prev" type="button" aria-label="Previous game">
   <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M10 3 5 8l5 5" fill="none" stroke="currentColor" stroke-width="2"/></svg><span>Previous</span>
  </button>
  <select id="game" aria-label="Choose a game and topic"></select>
  <button id="next" type="button" aria-label="Next game"><span>Next</span>
   <svg viewBox="0 0 16 16" aria-hidden="true"><path d="m6 3 5 5-5 5" fill="none" stroke="currentColor" stroke-width="2"/></svg>
  </button>
 </nav>
 <div class="status"><span class="totals" id="totals"></span><strong id="count"></strong></div>
</header>
<main id="stage"></main>
<script id="archive" type="application/json">__GAMES__</script>
<script>
(() => {
 'use strict';
 const byId = id => document.getElementById(id);
 const games = JSON.parse(byId('archive').textContent);
 const menu = byId('game');
 const words = n => n===1 ? '1 problem' : n+' problems';
 const total = new Set(games.flatMap(g=>g.ids.map(id=>id.toUpperCase()))).size;
 byId('totals').textContent=words(total)+'  ·';
 let current=-1;
 for(const game of games){
   const label = game.number+'   '+game.name+(game.topic?'  ·  '+game.topic:'');
   const option = new Option(label,game.number);
   option.title=words(game.ids.length)+'  ·  '+game.ids.join(', ');
   menu.add(option);
 }
 function mount(){
   const index=Math.max(0,games.findIndex(game=>String(game.number)===location.hash.slice(1)));
   if(index===current)return;
   current=index;
   const game=games[index];
   menu.selectedIndex=index;
   menu.title='FIPI '+game.ids.join(', ')+'  ·  '+words(game.ids.length);
   document.title=game.name+' · Physics Arcade';
   byId('count').textContent='Game '+(index+1)+' of '+games.length;
   const frame=document.createElement('iframe');
   frame.title=game.name+' · '+game.topic;
   frame.addEventListener('load',()=>{if(frame.isConnected)frame.contentWindow.focus()},{once:true});
   frame.srcdoc=game.html;
   byId('stage').replaceChildren(frame);
 }
 function go(index){
   const target=games[(index+games.length)%games.length];
   location.hash=String(target.number);
 }
 menu.addEventListener('change',()=>go(menu.selectedIndex));
 byId('prev').onclick=()=>go(current-1);
 byId('next').onclick=()=>go(current+1);
 window.addEventListener('hashchange',mount);
 mount();
})();
</script>
</body>
</html>
"""


def main():
    sources = [path for path in SOURCE.glob("*.html") if path.stem.isdigit()]
    games = [read_game(path) for path in sorted(sources, key=lambda p: int(p.stem))]
    if not games:
        raise ValueError("No games found")
    ids = [code.upper() for game in games for code in game["ids"]]
    if len(set(ids)) != len(ids):
        raise ValueError("Duplicate FIPI source ID. Check the individual games.")
    # Neutralize closing script tags in nested pages while preserving all Unicode text.
    payload = json.dumps(games, ensure_ascii=False, separators=(",", ":")).replace("<", r"\u003c")
    built = SHELL.replace("__GAMES__", payload)
    embedded = re.search(r'<script id="archive" type="application/json">(.*?)</script>', built, re.S)
    assert json.loads(embedded[1]) == games
    OUTPUT.write_text(built, encoding="utf-8", newline="\n")
    print(f"{len(games)} games, {len(ids)} problems, {OUTPUT.stat().st_size} bytes")
    for game in games:
        print(game["number"], game["name"], game["topic"], *game["ids"])
    missing = sorted({*range(14, 25), *range(31, 37)} - {g["number"] for g in games})
    if missing:
        print("Pending", *missing)


if __name__ == "__main__":
    main()
