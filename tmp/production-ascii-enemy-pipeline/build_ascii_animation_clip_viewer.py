from __future__ import annotations

import argparse
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parent
PROJECT_ROOT = ROOT.parents[1]
UNITY_RESOURCE_DIR = PROJECT_ROOT / "Assets" / "Resources" / "EnemyAsciiArt"
ANIMATION_INDEX = ROOT / "animation_sources" / "enemy_animation_sources_index.json"
DEFAULT_OUTPUT = ROOT / "ascii_enemy_animation_viewer.html"
STATE_ORDER = {"idle": 0, "attack": 1, "death": 2}


def resource_name(enemy_id: str, state: str) -> str:
    return enemy_id if state == "idle" else f"{enemy_id}_{state}"


def load_pack() -> dict:
    index = json.loads(ANIMATION_INDEX.read_text(encoding="utf-8"))
    by_enemy: dict[str, dict] = {}
    for entry in index["enemies"]:
        enemy_id = entry["id"]
        state = entry["state"]
        resource_path = UNITY_RESOURCE_DIR / f"{resource_name(enemy_id, state)}.json"
        if not resource_path.exists():
            continue
        resource = json.loads(resource_path.read_text(encoding="utf-8"))
        enemy = by_enemy.setdefault(enemy_id, {"id": enemy_id, "clips": []})
        enemy["clips"].append(
            {
                "state": state,
                "motionType": entry["motionType"],
                "motionConcept": entry["motionConcept"],
                "animatedParts": entry["animatedParts"],
                "columns": resource["columns"],
                "rows": resource["rows"],
                "frameSeconds": resource["frameSeconds"],
                "frameCount": resource["frameCount"],
                "frameChars": resource["frameChars"],
                "frameColors": resource["frameColors"],
            }
        )

    enemies = sorted(by_enemy.values(), key=lambda enemy: enemy["id"])
    for enemy in enemies:
        enemy["clips"].sort(key=lambda clip: STATE_ORDER.get(clip["state"], 99))
    return {
        "title": "ASCII Enemy Animation Viewer",
        "sourceDirectory": "tmp/production-ascii-enemy-pipeline/originals",
        "resourceDirectory": "Assets/Resources/EnemyAsciiArt",
        "enemyCount": len(enemies),
        "clipCount": sum(len(enemy["clips"]) for enemy in enemies),
        "enemies": enemies,
    }


def html_document(pack: dict) -> str:
    data = json.dumps(pack, ensure_ascii=False, separators=(",", ":"))
    return f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>ASCII Enemy Animation Viewer</title>
<style>
:root {{
  color-scheme: dark;
  --bg: #101115;
  --panel: #171a21;
  --panel2: #20242d;
  --line: #303644;
  --text: #e7eaf0;
  --muted: #9ba4b5;
  --accent: #6ee7c8;
}}
* {{ box-sizing: border-box; }}
body {{
  margin: 0;
  background: var(--bg);
  color: var(--text);
  font-family: Segoe UI, Arial, sans-serif;
}}
header {{
  position: sticky;
  top: 0;
  z-index: 2;
  display: flex;
  align-items: center;
  gap: 14px;
  padding: 12px 16px;
  border-bottom: 1px solid var(--line);
  background: rgba(16,17,21,.96);
}}
h1 {{
  margin: 0;
  font-size: 15px;
  font-weight: 650;
  min-width: 210px;
}}
.toolbar {{
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}}
.toolbar label {{
  display: flex;
  align-items: center;
  gap: 6px;
  color: var(--muted);
  font-size: 12px;
}}
select,
button {{
  border: 1px solid var(--line);
  background: var(--panel2);
  color: var(--text);
  border-radius: 6px;
  padding: 6px 8px;
  font: inherit;
  font-size: 12px;
}}
button.active,
select:focus {{
  border-color: var(--accent);
  outline: none;
}}
input[type="range"] {{ accent-color: var(--accent); }}
main {{
  display: grid;
  grid-template-columns: minmax(0, 1fr) 360px;
  min-height: calc(100vh - 54px);
}}
.stage {{
  min-width: 0;
  padding: 14px;
  border-right: 1px solid var(--line);
}}
.stageHead {{
  display: flex;
  align-items: baseline;
  gap: 10px;
  margin-bottom: 10px;
}}
.stageHead h2 {{
  margin: 0;
  font-size: 16px;
}}
.stageHead span {{
  color: var(--muted);
  font-size: 12px;
}}
.canvasShell {{
  overflow: auto;
  border: 1px solid var(--line);
  background: #090a0d;
  min-height: 440px;
  max-height: calc(100vh - 132px);
}}
#mainCanvas {{ display: block; }}
.sidebar {{
  min-width: 0;
  overflow: auto;
  max-height: calc(100vh - 54px);
  padding: 10px;
}}
.grid {{
  display: grid;
  grid-template-columns: 1fr;
  gap: 8px;
}}
.card {{
  border: 1px solid var(--line);
  background: var(--panel);
  border-radius: 7px;
  padding: 8px;
  cursor: pointer;
}}
.card.selected {{ border-color: var(--accent); }}
.cardHead {{
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 8px;
  margin-bottom: 6px;
}}
.cardName {{
  font-size: 12px;
  font-weight: 650;
}}
.cardMotion {{
  color: var(--muted);
  font-size: 10px;
  white-space: nowrap;
}}
.thumbShell {{
  overflow: hidden;
  border: 1px solid #111722;
  background: #090a0d;
  height: 150px;
}}
.thumbShell canvas {{ display: block; }}
.meta {{
  margin-top: 6px;
  color: var(--muted);
  font-size: 10px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}}
@media (max-width: 1000px) {{
  main {{ grid-template-columns: 1fr; }}
  .stage {{ border-right: 0; border-bottom: 1px solid var(--line); }}
  .sidebar {{ max-height: none; }}
}}
</style>
</head>
<body>
<header>
  <h1>ASCII Enemy Animations</h1>
  <div class="toolbar">
    <label>Enemy <select id="enemySelect"></select></label>
    <label>Clip <select id="clipSelect"></select></label>
    <label>Speed <input id="speed" type="range" min="60" max="600" value="220" step="10"><span id="speedText">220ms</span></label>
    <label>Size <input id="fontSize" type="range" min="4" max="10" value="6" step="0.5"><span id="fontText">6px</span></label>
    <button id="colorToggle" class="active" type="button">Color</button>
    <button id="playToggle" class="active" type="button">Play</button>
  </div>
</header>
<main>
  <section class="stage">
    <div class="stageHead">
      <h2 id="stageName"></h2>
      <span id="stageMeta"></span>
    </div>
    <div class="canvasShell"><canvas id="mainCanvas"></canvas></div>
  </section>
  <aside class="sidebar">
    <div id="grid" class="grid"></div>
  </aside>
</main>
<script id="enemy-data" type="application/json">{data}</script>
<script>
const pack = JSON.parse(document.getElementById('enemy-data').textContent);
const enemies = pack.enemies;
const select = document.getElementById('enemySelect');
const clipSelect = document.getElementById('clipSelect');
const grid = document.getElementById('grid');
const mainCanvas = document.getElementById('mainCanvas');
const stageName = document.getElementById('stageName');
const stageMeta = document.getElementById('stageMeta');
const speed = document.getElementById('speed');
const speedText = document.getElementById('speedText');
const fontSize = document.getElementById('fontSize');
const fontText = document.getElementById('fontText');
const colorToggle = document.getElementById('colorToggle');
const playToggle = document.getElementById('playToggle');
let selectedEnemy = 0;
let selectedClip = 0;
let frame = 0;
let playing = true;
let useColor = true;
let lastTick = 0;
const cards = [];

function currentClip(enemyIndex = selectedEnemy) {{
  const enemy = enemies[enemyIndex];
  return enemy.clips[Math.min(selectedClip, enemy.clips.length - 1)];
}}

function colorAt(row, x) {{
  return '#' + row.slice(x * 6, x * 6 + 6);
}}

function canvasMetrics(clip, px) {{
  const probe = canvasMetrics.probe || (canvasMetrics.probe = document.createElement('canvas').getContext('2d'));
  probe.font = `${{px}}px Consolas, "Courier New", monospace`;
  const charWidth = Math.max(1, probe.measureText('M').width);
  const lineHeight = px * 1.12;
  return {{
    width: Math.ceil(clip.columns * charWidth),
    height: Math.ceil(clip.rows * lineHeight),
    charWidth,
    lineHeight
  }};
}}

function drawClip(canvas, clip, frameIndex, px, colored) {{
  const ctx = canvas.getContext('2d');
  const metrics = canvasMetrics(clip, px);
  const dpr = window.devicePixelRatio || 1;
  canvas.width = Math.ceil(metrics.width * dpr);
  canvas.height = Math.ceil(metrics.height * dpr);
  canvas.style.width = `${{metrics.width}}px`;
  canvas.style.height = `${{metrics.height}}px`;
  ctx.scale(dpr, dpr);
  ctx.fillStyle = '#090a0d';
  ctx.fillRect(0, 0, metrics.width, metrics.height);
  ctx.font = `${{px}}px Consolas, "Courier New", monospace`;
  ctx.textBaseline = 'top';

  const start = frameIndex * clip.rows;
  for (let y = 0; y < clip.rows; y++) {{
    const chars = clip.frameChars[start + y];
    const colors = clip.frameColors[start + y];
    const yy = y * metrics.lineHeight;
    for (let x = 0; x < clip.columns; x++) {{
      const ch = chars[x];
      if (ch === ' ') continue;
      ctx.fillStyle = colored ? colorAt(colors, x) : '#d8dde8';
      ctx.fillText(ch, x * metrics.charWidth, yy);
    }}
  }}
}}

function rebuildClipSelect() {{
  clipSelect.innerHTML = '';
  const enemy = enemies[selectedEnemy];
  for (let i = 0; i < enemy.clips.length; i++) {{
    const option = document.createElement('option');
    option.value = String(i);
    option.textContent = enemy.clips[i].state;
    clipSelect.appendChild(option);
  }}
  selectedClip = Math.min(selectedClip, enemy.clips.length - 1);
  clipSelect.value = String(selectedClip);
}}

function setSelected(enemyIndex, clipIndex = selectedClip) {{
  selectedEnemy = enemyIndex;
  selectedClip = Math.max(0, clipIndex);
  frame = 0;
  select.value = enemies[enemyIndex].id;
  rebuildClipSelect();
  cards.forEach((card, i) => card.classList.toggle('selected', i === selectedEnemy));
  updateStageText();
  drawAll();
}}

function updateStageText() {{
  const enemy = enemies[selectedEnemy];
  const clip = currentClip();
  stageName.textContent = `${{enemy.id}} / ${{clip.state}}`;
  stageMeta.textContent = `${{clip.motionType}} / ${{clip.columns}}x${{clip.rows}} / ${{clip.frameCount}} frames`;
}}

function clipForCard(enemy) {{
  const wanted = currentClip().state;
  return enemy.clips.find(clip => clip.state === wanted) || enemy.clips[0];
}}

function drawAll() {{
  const clip = currentClip();
  drawClip(mainCanvas, clip, frame % clip.frameCount, Number(fontSize.value), useColor);
  for (let i = 0; i < cards.length; i++) {{
    const clipForEnemy = clipForCard(enemies[i]);
    const canvas = cards[i].querySelector('canvas');
    const motion = cards[i].querySelector('.cardMotion');
    const meta = cards[i].querySelector('.meta');
    motion.textContent = `${{clipForEnemy.state}} / ${{clipForEnemy.motionType}}`;
    meta.textContent = clipForEnemy.animatedParts.join(', ');
    drawClip(canvas, clipForEnemy, frame % clipForEnemy.frameCount, 3.2, useColor);
  }}
}}

function tick(now) {{
  if (playing && now - lastTick >= Number(speed.value)) {{
    frame++;
    lastTick = now;
    drawAll();
  }}
  requestAnimationFrame(tick);
}}

for (const enemy of enemies) {{
  const option = document.createElement('option');
  option.value = enemy.id;
  option.textContent = enemy.id;
  select.appendChild(option);
}}

for (let i = 0; i < enemies.length; i++) {{
  const enemy = enemies[i];
  const card = document.createElement('article');
  card.className = 'card';
  card.innerHTML = `
    <div class="cardHead">
      <div class="cardName">${{enemy.id}}</div>
      <div class="cardMotion"></div>
    </div>
    <div class="thumbShell"><canvas></canvas></div>
    <div class="meta"></div>
  `;
  card.addEventListener('click', () => setSelected(i));
  grid.appendChild(card);
  cards.push(card);
}}

select.addEventListener('change', () => {{
  const index = enemies.findIndex(enemy => enemy.id === select.value);
  if (index >= 0) setSelected(index);
}});
clipSelect.addEventListener('change', () => {{
  selectedClip = Number(clipSelect.value);
  frame = 0;
  updateStageText();
  drawAll();
}});
speed.addEventListener('input', () => {{
  speedText.textContent = `${{speed.value}}ms`;
}});
fontSize.addEventListener('input', () => {{
  fontText.textContent = `${{fontSize.value}}px`;
  drawAll();
}});
colorToggle.addEventListener('click', () => {{
  useColor = !useColor;
  colorToggle.classList.toggle('active', useColor);
  drawAll();
}});
playToggle.addEventListener('click', () => {{
  playing = !playing;
  playToggle.classList.toggle('active', playing);
  playToggle.textContent = playing ? 'Play' : 'Pause';
}});
window.addEventListener('resize', drawAll);

setSelected(0);
requestAnimationFrame(tick);
</script>
</body>
</html>
"""


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=DEFAULT_OUTPUT)
    args = parser.parse_args()
    pack = load_pack()
    args.out.write_text(html_document(pack), encoding="utf-8")
    print(args.out)
    print(f"enemies: {pack['enemyCount']}")
    print(f"clips: {pack['clipCount']}")


if __name__ == "__main__":
    main()
