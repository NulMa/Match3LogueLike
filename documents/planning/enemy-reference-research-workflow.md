# Enemy Reference Research Workflow

Scope: enemy sprite concept research, prompt construction, duplicate-design checks, and ASCII conversion review for `tmp/production-ascii-enemy-pipeline`.

This document describes the working process used for recent Goblin Archer, Mushroom Monster, and Treant iterations. It is meant to make future visual direction work repeatable instead of depending on ad hoc prompt changes.

## Ground Rules

- Pinterest and similar image boards are research sources only. Do not copy, trace, crop, or ship those images as game assets.
- Treat every external reference as license-unknown unless the original source page and license are verified.
- Use references to extract design language: silhouette, material, palette, expression, pose, and role.
- Generated sprites must still be original game assets with no named artist, IP, character, franchise, or exact style prompt.
- Keep final generated PNGs under `tmp/production-ascii-enemy-pipeline/originals`.
- Keep selected working sprites under `tmp/production-ascii-enemy-pipeline/originals/Keep`.
- Store generated ASCII under `tmp/production-ascii-enemy-pipeline/ascii/<enemy_id>/...`.

## Reference Capture

Use Chrome extension/browser access when ordinary web fetch cannot see Pinterest content.

For each pin:

1. Open the pin in Chrome.
2. Extract the visible page title, resolved URL, `og:image` if present, and the largest relevant `img` URL.
3. Download the representative image only to a temporary research folder such as `tmp/pinterest_refs/<topic>`.
4. Inspect the image visually.
5. Close the browser tabs after extracting the needed information.

Do not keep Pinterest images as production source art. They are temporary analysis material.

## Analysis Template

For each reference, record the design contribution in short terms:

- **Silhouette**: cap, hood, cloak, ears, wings, tree canopy, weapon shape, body size.
- **Face and eyes**: eye size, eye light, pupil shape, mouth visibility, expression.
- **Material**: bark, moss, leaf, slime, bone, cloth, leather, metal, mycelium.
- **Palette**: dominant hue, accent hue, saturation, warmth, glow color.
- **Pose**: alert, shy, sleepy, guarding, floating, crouched, heavy, agile.
- **Monster signal**: what makes the character read as a specific enemy species.
- **Risk**: what would make it overlap with another enemy or become unsuitable.

The output should be a list of transferable design traits, not a description to copy verbatim.

## Duplicate-Element Check

Before generating a sprite, compare its proposed traits against nearby enemies. If two enemies share more than two major identity marks, change one of them.

Major identity marks include:

- Head silhouette: mushroom cap, hood, antlers, horns, skull mask, canopy, ears.
- Eye language: glowing eyes, spiral pupils, blank eyes, narrow predatory eyes.
- Body material: bark, slime, bone, fur, armor, fungi, cloth, smoke.
- Main prop: bow, staff, club, sword, shield, pouch, lantern.
- Mood: shy, smug, vacant, regal, anxious, stoic, feral.

Current separation rules:

- **Goblin Archer**: wild hair, large sideways ears, small fangs, crude bow, scavenger posture, mischievous wary expression.
- **Mushroom Monster**: myconid creature, dark face under cap, glowing gills, small glowing spiral eyes, mycelium cloak, cute eerie expression.
- **Treant**: drooping moss hood, bark body, root feet, twig hands, round cautious yellow eyes, tiny forest guardian mood.
- **Shaman**: ritual identity, masks, charms, staff, deliberate caster pose. Avoid using generic moss cloak alone.
- **Forest Lord**: regal forest queen, canopy/crown authority, elegant pose. Avoid making normal Treant too majestic.
- **Slime**: translucent body material and jelly silhouette, not cloth, bark, or moss.
- **Skeleton**: human face plus skull-mask/bone armor motif, not a pure skull head.

If an enemy starts drifting into another enemy's lane, move the overlap into the negative prompt.

## Suitability Check

Accept a direction only if all are true:

- Reads at small enemy-sprite size.
- Has one or two dominant identity marks, not a pile of decorations.
- Has a full-body silhouette with visible feet or equivalent creature base.
- Fits the current flat-color chibi RPG enemy direction.
- Does not rely on a background to explain the concept.
- Does not require copying a reference image's exact costume, pose, or composition.
- Does not introduce a major license or IP risk.

Reject or revise if:

- It becomes a pretty human cosplay instead of an enemy species.
- It becomes a generic mascot with no enemy role.
- It overlaps with an already selected enemy.
- It needs tiny details that will disappear in ASCII conversion.
- It has too many props, background creatures, or decorative sub-objects.

## Prompt Construction

Build prompts in layers.

1. **Base style**
   - `high-quality polished flat-color anime mobile RPG enemy sprite`
   - `full body, centered, three-quarter front view`
   - `clean cel-shaded flat color blocks`
   - `plain white background, no text, no watermark`

2. **Species identity**
   - Define the body material and silhouette first.
   - Use `female-coded` when the character should not be a normal human girl.
   - Use `human female` only when a clear human-form monster girl is desired.

3. **Expression and personality**
   - Give one readable personality: smug, vacant, cautious, shy, stoic, regal.
   - Expression should distinguish enemies in the same act.

4. **Palette**
   - Use dominant and accent colors explicitly.
   - Avoid clean one-hue palettes unless the enemy concept demands it.

5. **Negative prompt**
   - Block the closest wrong enemy lane.
   - Block unwanted anatomy or prop failures.
   - Block background, text, watermark, and overly complex details.

## Example Prompt Decisions

### Goblin Archer

Problem found: early outputs became elegant elf archers or bald green mascots.

Decision:

- Emphasize goblin-specific traits: sideways ears, messy dark hair, fangs, scavenger expression.
- Keep bow primitive but readable.
- Block `elf`, `elegant ranger`, `noble archer`, `clean hooded cloak`.

Core positive traits:

```text
female goblin scout archer, big messy dark green-black hair,
large sideways flared goblin ears, pale muted olive-lime skin,
small visible fangs, mischievous wary expression,
ragged handmade cloth and hide outfit,
single crude wooden short bow
```

### Mushroom Monster

Problem found: early outputs were too human, too clean, or had oversized threatening eyes.

Decision:

- Move from `mushroom girl` to `female-coded chibi myconid creature`.
- Keep cute eerie mood with a small mouth and compact glowing spiral eyes.
- Use cap underside glow and mycelium cloak as main silhouette marks.
- Block human face, braids, clean dress, and huge eyes.

Core positive traits:

```text
female-coded chibi myconid mushroom creature,
dark shadowed face hidden beneath a large damp mushroom cap,
wet glowing cyan mushroom-gill underside,
two small bead-like cyan glowing spiral eyes,
tiny shy mouth,
ragged mossy fungal cloak,
stringy mycelium threads forming part of the silhouette
```

### Treant

Problem found: references can easily become elegant dryad queen or forest lord.

Decision:

- Keep Treant as a small mossling forest guardian.
- Use drooping moss, bark body, twig hands, root feet, and cautious round eyes.
- Block human dryad, regal queen, shaman staff/mask, mushroom/fungal traits.

Core positive traits:

```text
female-coded chibi treant mossling,
droopy sagging moss hood,
shadowed face mostly hidden under moss,
two small round warm yellow eyes opened wide as if cautiously looking around,
rounded bark body, twig hands, root feet,
leafy moss cloak hanging in uneven clumps
```

## Iteration Rules

- Generate one candidate at a time when actively steering a species identity.
- Save previous accepted versions as timestamped backups before replacing.
- Compare the new output to the last accepted version and to neighboring enemies.
- Preserve what improved; do not keep changing unrelated traits.
- If a correction makes the design worse, restore the previous accepted version or move it to `Keep`.

Common correction examples:

- "Eyes too large" -> ask for `small bead-like eyes`, block `huge eyes`, `eyes covering face`.
- "Too human" -> use `female-coded creature`, block `normal human girl`, `human face`, `human skin`.
- "Not cute anymore" -> add `tiny shy mouth`, `rounded body`, `gentle posture`, but keep monster materials.
- "Too clean" -> change material words, not art quality: `ragged`, `mossy`, `damp`, `patched`, while retaining `polished illustration quality`.

## ASCII Conversion Review

After selecting a sprite, produce both ANSI8 and ANSI24 ASCII when color identity matters.

Recommended command pattern:

```powershell
C:\Unity\ComfyUI\.venv\Scripts\python.exe tmp\production-ascii-enemy-pipeline\build_ascii_improved.py --source originals\Keep\<enemy>.png --id <enemy>_keep --out-dir tmp\production-ascii-enemy-pipeline\ascii\<enemy>_keep\improved
C:\Unity\ComfyUI\.venv\Scripts\python.exe tmp\production-ascii-enemy-pipeline\build_ascii_improved.py --source originals\Keep\<enemy>.png --id <enemy>_keep --out-dir tmp\production-ascii-enemy-pipeline\ascii\<enemy>_keep\improved --truecolor
```

For console review:

```powershell
Get-Content -Raw C:\Unity\Match3LogueLike\tmp\production-ascii-enemy-pipeline\ascii\<enemy>_keep\improved\<enemy>_keep_ansi24_edge_160x80.ans
```

Review questions:

- Does the silhouette survive without the original image?
- Are the eyes still readable?
- Does the main species mark remain visible?
- Is the output too dense for the portrait slot?
- Does ANSI24 help enough to justify truecolor usage?
- Does ANSI8 collapse important palette information?

If the ASCII is noisy, simplify the source sprite before trying to solve it only in the converter.

## Documentation Habit

For each enemy that goes through reference research, leave a short note in the relevant planning document or generation manifest:

- Reference URLs used.
- Extracted design traits.
- Rejected overlaps.
- Positive prompt direction.
- Negative prompt direction.
- Selected output path and backup path.
- ASCII output path if converted.

This keeps enemy art direction explainable and makes future regeneration less dependent on memory.
