from __future__ import annotations

import html
import json
from pathlib import Path

from PIL import Image

import build_ascii_improved as ascii_builder


ROOT = Path(__file__).resolve().parent
ORIGINALS_DIR = ROOT / "originals"
IMAGEGEN_DIR = ROOT / "imagegen"
OUT_DIR = ROOT / "ascii_compare"
REVIEW_HTML = OUT_DIR / "compare.html"
REVIEW_JSON = OUT_DIR / "compare_pack.json"
REVIEW_JS = OUT_DIR / "compare_pack.js"

SIZES = [(140, 70), (160, 80)]
KINDS = [
    ("comfyui", "ComfyUI", ORIGINALS_DIR),
    ("imagegen", "Imagegen", IMAGEGEN_DIR),
]


def is_source_png(path: Path) -> bool:
    name = path.stem.lower()
    if path.suffix.lower() != ".png":
        return False
    if "candidate" in name or "contact_sheet" in name:
        return False
    return True


def source_id(path: Path) -> str:
    stem = path.stem
    marker = "_backup_"
    if marker in stem:
        return stem.split(marker, 1)[0]
    return stem


def source_paths(kind_id: str, directory: Path) -> list[Path]:
    paths = [path for path in sorted(directory.glob("*.png")) if is_source_png(path)]
    if kind_id == "comfyui":
        keep_dir = directory / "Keep"
        if keep_dir.exists():
            paths.extend(path for path in sorted(keep_dir.glob("*.png")) if is_source_png(path))
    return paths


def relative(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()


def build_image_entry(kind_id: str, label: str, source: Path | None, enemy_id: str) -> dict | None:
    if source is None or not source.exists():
        return None

    image = Image.open(source)
    width, height = image.size
    output_id = f"{kind_id}_{enemy_id}"
    out_dir = OUT_DIR / kind_id / enemy_id / "improved"
    out_dir.mkdir(parents=True, exist_ok=True)

    variants: dict[str, dict] = {}
    for columns, rows in SIZES:
        for truecolor in (False, True):
            prepared = ascii_builder.fit_on_white(image, columns, rows)
            chars, codes, colors = ascii_builder.build_cells(prepared, columns, rows, truecolor)
            suffix = f"{columns}x{rows}"
            mode = "ansi24" if truecolor else "ansi8"
            key = f"{mode}_{suffix}"
            txt_path = out_dir / f"{output_id}_mono_edge_{suffix}.txt"
            ans_path = out_dir / f"{output_id}_{mode}_edge_{suffix}.ans"
            html_path = out_dir / f"{output_id}_{mode}_edge_{suffix}.html"
            txt_path.write_text("\n".join(chars) + "\n", encoding="utf-8")
            ascii_builder.write_ansi(ans_path, chars, codes, colors)
            ascii_builder.write_html(html_path, f"{label} {enemy_id} {mode.upper()} {suffix}", chars, colors)
            variants[key] = {
                "chars": chars,
                "colors": colors,
                "txt": relative(txt_path),
                "ans": relative(ans_path),
                "html": relative(html_path),
            }

    return {
        "kind": kind_id,
        "label": label,
        "source": relative(source),
        "width": width,
        "height": height,
        "variants": variants,
    }


def build_pack() -> dict:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    ids: set[str] = set()
    sources: dict[str, dict[str, Path]] = {}
    for kind_id, _label, directory in KINDS:
        by_id: dict[str, Path] = {}
        for path in source_paths(kind_id, directory):
            enemy_id = source_id(path)
            current = by_id.get(enemy_id)
            if current is None or ("_backup_" in current.stem and "_backup_" not in path.stem):
                by_id[enemy_id] = path
        sources[kind_id] = by_id
        ids.update(by_id)

    enemies: list[dict] = []
    for enemy_id in sorted(ids):
        entries: dict[str, dict | None] = {}
        for kind_id, label, _directory in KINDS:
            entries[kind_id] = build_image_entry(kind_id, label, sources[kind_id].get(enemy_id), enemy_id)
        enemies.append({"id": enemy_id, "entries": entries})

    return {
        "sizes": [f"{columns}x{rows}" for columns, rows in SIZES],
        "modes": ["ansi24", "ansi8"],
        "kinds": [{"id": kind_id, "label": label} for kind_id, label, _directory in KINDS],
        "enemies": enemies,
    }


def write_review_html() -> None:
    REVIEW_HTML.write_text(
        """<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Match3 Enemy ASCII Compare</title>
<style>
:root{color-scheme:dark;--bg:#0f1115;--panel:#171a20;--line:#2a303a;--text:#eceff4;--muted:#9aa3b2;--accent:#69d2e7}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--text);font-family:Segoe UI,Arial,sans-serif}
header{position:sticky;top:0;z-index:2;background:#11151bcc;border-bottom:1px solid var(--line);backdrop-filter:blur(8px);padding:12px 16px;display:grid;grid-template-columns:1fr auto auto;gap:12px;align-items:center}
h1{font-size:16px;margin:0;font-weight:650}
select,button{background:#222832;color:var(--text);border:1px solid var(--line);border-radius:6px;padding:7px 10px;font-size:13px}
button.active{border-color:var(--accent);color:#d9fbff}
main{padding:16px;display:grid;gap:16px}
.enemy{border:1px solid var(--line);background:var(--panel);border-radius:8px;overflow:hidden}
.enemyHead{display:flex;justify-content:space-between;gap:12px;align-items:center;padding:10px 12px;border-bottom:1px solid var(--line)}
.enemyHead h2{font-size:15px;margin:0;text-transform:capitalize}
.grid{display:grid;grid-template-columns:1fr 1fr;gap:0}
.side{padding:12px;border-right:1px solid var(--line);min-width:0}
.side:last-child{border-right:0}
.side h3{margin:0 0 8px;font-size:13px;color:var(--muted);font-weight:600}
.missing{height:240px;display:grid;place-items:center;color:var(--muted);border:1px dashed var(--line);border-radius:6px}
.sourceWrap{height:260px;display:flex;align-items:center;justify-content:center;background:#fff;border-radius:6px;margin-bottom:10px;overflow:hidden}
.sourceWrap img{display:block;max-width:100%;max-height:100%;width:auto;height:auto}
.asciiWrap{overflow:auto;background:#0b0d11;border:1px solid var(--line);border-radius:6px;padding:8px}
pre{margin:0;font-family:Consolas,"Courier New",monospace;font-size:7px;line-height:1;letter-spacing:0;white-space:pre}
.links{display:flex;flex-wrap:wrap;gap:8px;margin-top:8px}
.links a{color:#b9ecff;font-size:12px;text-decoration:none}
.meta{color:var(--muted);font-size:12px}
@media(max-width:900px){header{grid-template-columns:1fr}.grid{grid-template-columns:1fr}.side{border-right:0;border-bottom:1px solid var(--line)}}
</style>
</head>
<body>
<header>
  <h1>Enemy ASCII Compare</h1>
  <select id="enemyFilter"></select>
  <div>
    <button id="mode24" class="active">ANSI24</button>
    <button id="mode8">ANSI8</button>
    <button id="size140">140x70</button>
    <button id="size160" class="active">160x80</button>
  </div>
</header>
<main id="content"></main>
<script src="compare_pack.js"></script>
<script>
const pack=window.ASCII_COMPARE_PACK;
let mode='ansi24';
let size='160x80';
let selected='all';
const content=document.getElementById('content');
const filter=document.getElementById('enemyFilter');
filter.innerHTML='<option value="all">All enemies</option>'+pack.enemies.map(e=>`<option value="${e.id}">${e.id}</option>`).join('');
filter.onchange=()=>{selected=filter.value;render();};
document.getElementById('mode24').onclick=()=>{mode='ansi24';setButtons();render();};
document.getElementById('mode8').onclick=()=>{mode='ansi8';setButtons();render();};
document.getElementById('size140').onclick=()=>{size='140x70';setButtons();render();};
document.getElementById('size160').onclick=()=>{size='160x80';setButtons();render();};
function setButtons(){
  document.getElementById('mode24').classList.toggle('active',mode==='ansi24');
  document.getElementById('mode8').classList.toggle('active',mode==='ansi8');
  document.getElementById('size140').classList.toggle('active',size==='140x70');
  document.getElementById('size160').classList.toggle('active',size==='160x80');
}
function coloredPre(variant){
  const rows=variant.chars.map((row,y)=>{
    let parts='';
    for(let x=0;x<row.length;x++){
      const ch=row[x]===' ' ? '&nbsp;' : escapeHtml(row[x]);
      parts+=`<span style="color:#${variant.colors[y][x]}">${ch}</span>`;
    }
    return parts;
  });
  return `<pre>${rows.join('\\n')}</pre>`;
}
function escapeHtml(value){return value.replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));}
function renderSide(entry){
  if(!entry)return '<section class="side"><h3>Missing</h3><div class="missing">No source image</div></section>';
  const key=`${mode}_${size}`;
  const variant=entry.variants[key];
  return `<section class="side">
    <h3>${entry.label}</h3>
    <div class="sourceWrap"><img src="../${entry.source}" alt="${entry.label} source"></div>
    <div class="asciiWrap">${coloredPre(variant)}</div>
    <div class="links"><a href="../${variant.html}">ASCII HTML</a><a href="../${variant.txt}">TXT</a><a href="../${variant.ans}">ANSI</a></div>
    <div class="meta">${entry.width}x${entry.height}</div>
  </section>`;
}
function render(){
  const enemies=pack.enemies.filter(e=>selected==='all'||e.id===selected);
  content.innerHTML=enemies.map(enemy=>`<article class="enemy">
    <div class="enemyHead"><h2>${enemy.id.replaceAll('_',' ')}</h2><span class="meta">${mode.toUpperCase()} / ${size}</span></div>
    <div class="grid">${renderSide(enemy.entries.comfyui)}${renderSide(enemy.entries.imagegen)}</div>
  </article>`).join('');
}
setButtons();
render();
</script>
</body>
</html>
""",
        encoding="utf-8",
    )


def main() -> None:
    pack = build_pack()
    REVIEW_JSON.write_text(json.dumps(pack, ensure_ascii=False), encoding="utf-8")
    REVIEW_JS.write_text("window.ASCII_COMPARE_PACK = " + json.dumps(pack, ensure_ascii=False) + ";\n", encoding="utf-8")
    write_review_html()
    print(REVIEW_HTML)
    print(f"enemies: {len(pack['enemies'])}")
    for kind in pack["kinds"]:
        count = sum(1 for enemy in pack["enemies"] if enemy["entries"][kind["id"]] is not None)
        print(f"{kind['id']}: {count}")


if __name__ == "__main__":
    main()
