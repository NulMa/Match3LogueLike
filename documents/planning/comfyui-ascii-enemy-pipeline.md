# ComfyUI ASCII Enemy Pipeline

Date: 2026-06-04
Scope: Civitai LoRA screening, local ComfyUI generation, background removal, ASCII enemy reference.
Status: Off-spec local test only. Waiting for an authenticated Civitai download for the requested fantasy LoRA.

## Local ComfyUI Setup

- Path: `C:\Unity\ComfyUI`
- Endpoint: `http://127.0.0.1:8188`
- Version observed through `/system_stats`: ComfyUI `0.24.0`
- GPU observed: NVIDIA GeForce RTX 2080 SUPER
- Checkpoints:
  - `Illustrious-XL-v1.0.safetensors`
  - `ponyDiffusionV6XL_v6StartWithThisOne.safetensors`
- Installed LoRAs:
  - `ascii-v4.4v.safetensors`
  - `ascii_character_pony.safetensors`

## License Screening

Commercial-use requirement for this pipeline:

- Model output must allow commercial image use.
- No paid model, paid tier, rented generation service, or paid download may be required.
- Prefer `allowNoCredit=true`; if false, record attribution requirements before production use.
- Avoid named copyrighted character/IP LoRAs even when the Civitai model flags look permissive.

Rejected examples:

- `Yan (Final Fantasy XIV)` (`https://civitai.com/models/1503885`)
  - Rejected because it is a named Final Fantasy XIV character LoRA, has `allowDerivatives=false`, and is not appropriate for commercial original enemy direction.
- `Fantasy Character Style - RPG heroes concept art [fantasyheroes]` (`https://civitai.com/models/25287`)
  - Rejected for this pass because it is Textual Inversion, not a LoRA.

Candidate checked but not used:

- `lich 1900 style pony/ Illustrious` (`https://civitai.com/models/1730256`)
  - Civitai API metadata: LoRA, SafeTensor, base `Illustrious`, trigger `lich_1900`, `allowCommercialUse={Image,RentCivit,Rent,Sell}`, `allowNoCredit=true`, `allowDerivatives=true`.
  - Download attempt through `https://civitai.com/api/download/models/1958215` returned a Civitai sign-in HTML page instead of a SafeTensor file.
  - Conclusion: license metadata is promising, but do not treat it as installed or usable until downloaded through an authenticated account and re-verified by hash.

Actually used in the off-spec test run:

- `Ascii Artwork Style` (`https://civitai.com/models/489447`)
  - Local file: `C:\Unity\ComfyUI\models\loras\ascii-v4.4v.safetensors`
  - Verified by SHA256 lookup against Civitai API.
  - Metadata: LoRA, base `Illustrious`, trigger `ascii`, `allowCommercialUse={Image,RentCivit,Rent,Sell}`, `allowNoCredit=true`, `allowDerivatives=true`.
- `Illustrious XL 1.0` (`https://civitai.com/models/1232765`)
  - Local file: `C:\Unity\ComfyUI\models\checkpoints\Illustrious-XL-v1.0.safetensors`
  - Verified by SHA256 lookup against Civitai API.
  - Metadata: Checkpoint, `allowCommercialUse={Image,RentCivit}`, `allowNoCredit=false`, `allowDerivatives=false`.
  - Production note: commercial image use is allowed by metadata, but attribution should be tracked because `allowNoCredit=false`.

Important correction:

- This off-spec test does not satisfy the requested direction by itself.
- `Ascii Artwork Style` is an ASCII style LoRA, not a fantasy/subculture/dark-fantasy concept LoRA.
- Do not treat `tmp/comfyui-ascii/lich_ascii_ref_00001_.png` as the selected fantasy-LoRA output.
- The proper next step is to download an authenticated, commercially usable fantasy LoRA from Civitai, verify it by hash, then rerun generation.

Civitai API reference used for interpreting model metadata:

- `https://github.com/civitai/civitai/wiki/REST-API-Reference`

## Chibi LoRA Screening Update

Added on 2026-06-05 while looking for a lower-risk FireBat reference style.

Screening rule for this pass:

- Treat Civitai `allowCommercialUse` containing `Image` as required for shipped image/ASCII output.
- Treat explicit page text such as "do not use commercially" as a blocker even if Civitai checkbox metadata is permissive.
- Reject or defer LoRAs whose examples or descriptions rely on named artists, Pixiv-sourced datasets, copyrighted characters, or franchise prompts.
- Prefer base-only generation or OpenAI image generation over unverified style LoRAs for final shipped enemy art.

Lower-risk internal comparison candidate:

- `ChibiStyleXL` (`https://civitai.com/models/123727/chibistylexl`)
  - Type: LoRA, base `SDXL 1.0`, trigger `chibi`.
  - Latest checked version: `v1.1`, model version `136749`.
  - File: `chibistylexl-v1-2.safetensors`.
  - SHA256: `E2BD9B90E3F64418C39A587AF22A210DD18D733F959DDCA47CAA429CED9EA976`.
  - Metadata: `allowCommercialUse={Image,RentCivit,Rent,Sell}`, `allowNoCredit=true`, `allowDerivatives=true`.
  - Review signal at check time: downloads `5850`, thumbs up `741`, thumbs down `0`, comments `0`.
  - Example prompt check found generic chibi prompts such as mage, cat, angel, and school-uniform subjects; no obvious named IP or artist tags in the first sample set.
  - Conclusion: best chibi LoRA candidate found so far for internal comparison, but still not final production-safe because the training dataset provenance is not disclosed.

Rejected or deferred chibi/style LoRAs:

- `VibeStyleBlend-05-chibi` (`https://civitai.com/models/2659639/vibestyleblend-05-chibi?modelVersionId=2986468`)
  - Type: LoRA, base `Anima`.
  - File: `VibeStyleBlend-05-chibi.safetensors`.
  - SHA256: `BAC0F3F5E64E85260E4E635F2E3CFE4237D0714C9C89771412F119EC766B4A71`.
  - Metadata allowed commercial images for the LoRA itself, but the required Anima base uses a non-commercial license.
  - Model description said it merged LoRAs derived from Danbooru artist tags.
  - Conclusion: reject for shipped game assets.
- `simple chibi artstyle` (`https://civitai.com/models/35830/simple-chibi-artstyle`)
  - Type: LoRA, base `SD 1.5`, trigger guidance `chibi`, `full body`; page suggests checkpoint `vividibi`.
  - Metadata: `allowCommercialUse={Image,RentCivit,Rent}`, `allowNoCredit=true`, `allowDerivatives=true`.
  - Dataset provenance was not disclosed, and the recommended checkpoint was not verified as production-safe.
  - Conclusion: internal style test only, not a shipped-art source.
- `chibi style` (`https://civitai.com/models/1585777/chibi-style`)
  - Type: LoRA, base `Illustrious`, trigger `Qstyle`.
  - Metadata: `allowCommercialUse={RentCivit}` only; no `Image` permission.
  - Example prompts included named IP characters such as Chainsaw Man, Touhou, Pokemon, Evangelion, Princess Connect, and other franchise characters.
  - Conclusion: reject for shipped image/ASCII output.
- `chibi` (`https://civitai.com/models/2217412/chibi`)
  - Type: LoRA, base `ZImageTurbo`.
  - File: `chibi(21uwu).safetensors`.
  - SHA256: `476337B32D8DEC777C5D0845AA68130CCE195A27C814AA540A6989012892DE8F`.
  - Metadata: `allowCommercialUse={Image,RentCivit,Rent,Sell}`, `allowNoCredit=true`, `allowDerivatives=true`.
  - Description named a specific artist `21uwu_` and dataset source `@jxinox`.
  - Example prompts included named IP characters such as Hatsune Miku.
  - Conclusion: defer/reject for shipped art because it is explicitly artist-style/dataset-derived.
- `chibi_round_faced_style` (`https://civitai.com/models/1406492/chibiroundfacedstyle`)
  - Type: LoRA, base `NoobAI`, trigger `chibi_round_faced`.
  - File: `chibi_round_faced-20.safetensors`.
  - SHA256: `7C86B599C2871697FADABC3BD79266A2C02BD398129EAE73A9A24B036E87A779`.
  - Civitai checkbox metadata allowed commercial images, but the model description explicitly said the data was sourced from Pixiv and should not be used commercially.
  - Example prompts included named IP characters.
  - Conclusion: reject for shipped game assets.
- `Chibi Pixel Art | Style LoRA XL` (`https://civitai.com/models/471962/chibi-pixel-art-or-style-lora-xl`)
  - Type: LoRA, base `Pony`, triggers `chibi, pixel art, full body`.
  - Versions checked: `v1.0 Blurry` (`525041`) and `v1.0 Sharp` (`525049`).
  - Files: `ChibiPixelArt_XLPD.safetensors`, `ChibiPixelArtV2_XLPD.safetensors`.
  - Metadata: `allowCommercialUse={Image,RentCivit}`, `allowNoCredit=false`, `allowDerivatives=true`.
  - Review signal at check time: downloads `3068`, thumbs up `435`, thumbs down `0`, comments `3`.
  - Example prompts combined the LoRA with named IP/franchise characters and other character LoRAs, including Genshin, Metal Gear, Luigi, Elden Ring, and Vtuber-style prompts.
  - Conclusion: possible internal pixel-art comparison only; defer for shipped art because attribution is required, Pony base adds license complexity, and examples rely heavily on IP/character LoRAs.
- `Chibi_Style` (`https://civitai.com/models/1899334/chibistyle`)
  - Type: LoRA, base `Illustrious`; description recommends `WAI-NSFW-illustrious-SDXL`.
  - File: `Lora.safetensors`.
  - SHA256: `52990A2286DEC918C5B63A683FDF120046E25DF6B75D48C68BB9EF51E1C9E907`.
  - Metadata: `allowCommercialUse={RentCivit,Rent}` only; no `Image` permission.
  - Example prompts included named IP characters such as Blue Archive Midori, Genshin Klee, and Genshin Paimon.
  - Conclusion: reject for shipped image/ASCII output.

Current recommendation:

- For production FireBat references, prefer the documented local ComfyUI `Z-Image Turbo` path with no artist names, IP names, character names, or undocumented style LoRAs.
- If a chibi LoRA must be compared locally, `ChibiStyleXL` is the least risky candidate found so far, but keep it internal-only until provenance and final similarity review are acceptable.
- Do not use `VibeStyleBlend-05-chibi`, Anima-based stacks, Pixiv-sourced LoRAs, or IP-character LoRAs for shipped assets.

## Off-Spec First Run

Prompt target:

- Act 3 Lich/BoneMage/DoomPriest visual direction.
- Compact enemy portrait.
- Strong crown/skull/robe silhouette for ASCII conversion.
- Isolated character on simple white background for post-processing.

ComfyUI graph:

- `CheckpointLoaderSimple`: `Illustrious-XL-v1.0.safetensors`
- `LoraLoader`: `ascii-v4.4v.safetensors`, model/clip strength `0.75`
- `KSampler`: seed `6042026`, steps `24`, CFG `6.5`, sampler `dpmpp_2m`, scheduler `karras`
- Size: `512x704`
- Output prefix: `match3/lich_ascii_ref`

Positive prompt:

```text
ascii, dark fantasy lich monster, undead sorcerer, skull face, tall jagged crown, tattered robe, crooked staff, compact full body enemy portrait, isolated character, centered, white background, simple background, high contrast silhouette, monochrome, game concept art, no scenery
```

Negative prompt:

```text
low quality, blurry, photorealistic, complex background, scenery, room, landscape, text, watermark, logo, cropped, extra limbs, human girl, cute girl, nsfw, gore, blood, color clutter
```

Generated artifacts:

- Raw ComfyUI output: `tmp/comfyui-ascii/lich_ascii_ref_00001_.png`
- Thresholded transparent reference: `tmp/comfyui-ascii/lich_ascii_ref_transparent.png`
- ASCII conversion notes: `tmp/comfyui-ascii/lich_ascii_candidate.md`
- Automatic ASCII text only: `tmp/comfyui-ascii/lich_ascii_auto.txt`

## Result Notes

- The generated reference is clean line art with a crown/skull/robe silhouette.
- It reads more like a boss mask or lich idol than a full-body combat enemy.
- It is still useful as a direction reference for Act 3 boss/elite ASCII.
- The automatic ASCII conversion is too noisy for production. The curated T2/T3 variants in `tmp/comfyui-ascii/lich_ascii_candidate.md` are a better starting point.

## Next Steps

- If a Civitai account/API token is available, retry the `lich 1900` download, then verify the downloaded SafeTensor hash through `model-versions/by-hash`.
- Generate a second pass with a clearer full-body prompt: `skeletal lich, visible ribcage, robe hem, staff held to side, no mask, no close-up`.
- Keep final game ASCII internally authored in data, using generated images only as reference.
- Before importing into Unity data, verify portrait fit in the mobile battle HUD and record attribution for Illustrious XL if it remains in the generation stack.

## Full Enemy Review Pack

Generated on 2026-06-04 after the first off-spec test:

- Review HTML: `tmp/ascii-enemy-review/index.html`
- ASCII data pack: `tmp/ascii-enemy-review/ascii_enemy_pack.json`
- ComfyUI references: `tmp/ascii-enemy-review/refs/*.png`
- HTML render screenshot: `tmp/ascii-enemy-review/html-screenshot.png`

Coverage:

- 36 enemies total.
- States per enemy: `idle`, `hit`, `attack`, `dead`.
- Draft frames per state: 2-3 frames, within the requested 2-6 frame range.
- The review page supports `Prev`, `Next`, `Play`, `Pause`, left-side direct selection, and keyboard left/right/space controls.

Verification:

- JSON parsed successfully.
- 36 enemy records found.
- 36 ComfyUI reference PNGs found.
- Every state has 2-6 frames.
- Frames within each state share the same line height.
- Edge headless rendered `index.html` into `html-screenshot.png`.

Known limitations:

- This pack is for art review, not final Unity import.
- The ASCII frames are authored draft silhouettes using ComfyUI references as inspiration.
- Some ComfyUI reference images are visually rough because the installed model is an ASCII style LoRA, not a dedicated fantasy monster LoRA.
- Final production import should preserve selected frames in enemy art data and run mobile HUD fit verification.

## Z-Image Flat Color Prompt Template

Added on 2026-06-05 after testing `Z-Image-Turbo` with `Flat Color - Style`.

Generation stack:

- Base diffusion model: `z_image_turbo_bf16.safetensors`
- Text encoder: `qwen_3_4b.safetensors`
- VAE: `ae.safetensors`
- Style LoRA: `zimage_flat_color_v2.1.safetensors`
- LoRA source: `https://civitai.com/models/1132089?modelVersionId=2616765`
- Local LoRA path: `C:\Unity\ComfyUI\models\loras\zimage_flat_color_v2.1.safetensors`
- Initial working settings: 512x512, 9 steps, CFG 1.0, Euler/simple, LoRA strength 0.5-0.6.

Prompting rule:

- All enemies are female-form by default.
- Keep the base prompt responsible for composition, proportions, rendering style, and game-asset constraints.
- Put species, outfit, weapon, palette, and role in the character detail block.
- Keep designs compact enough to become readable ASCII silhouettes.
- Prefer one or two strong species marks per enemy: ears, horns, tail, skull face, wings, crown, weapon, robe, etc.

Positive prompt template:

```text
A subculture anime mobile RPG female demi-human enemy character design, one single character, full body, centered composition, three-quarter front view, cute but fantasy-battle-ready mascot design, super-deformed chibi proportions, oversized head, small compact body, readable silhouette at small game size, expressive face, glossy anime eyes, soft round cheeks, playful confident expression, distinctive non-human features, clean recognizable species traits, simple animation-ready standing pose.

[CHARACTER DESIGN DETAILS HERE]

Flat color, no lineart, subtle dark edge shapes, cel-shaded anime color blocks, clean vector-like shapes, limited but appealing palette, polished mobile game asset style, crisp shape language, negative space, plain white background, no scenery, no text, no watermark.
```

Negative prompt template:

```text
male, masculine body, beard, old man, photorealistic, realistic human proportions, semi-realistic painting, 3d render, western comic style, heavy lineart, sketch, rough drawing, messy brush strokes, overly detailed rendering, noisy texture, complex background, scenery, environment, dramatic cinematic lighting, low contrast silhouette, cluttered design, too many accessories, extra props, extra characters, cropped body, close-up portrait, off-center composition, bad anatomy, broken limbs, extra arms, extra legs, missing hands, malformed hands, distorted face, asymmetrical eyes, dull expression, scary horror design, gore, blood, adult body proportions, overly sexualized outfit, revealing outfit, text, logo, watermark, signature, frame, border, low resolution, blurry, pixelated
```

Goblin female detail block:

```text
A tiny female goblin rogue with bright green skin, huge pointed goblin ears with darker green inner ear shapes, small leaf-shaped hair tuft, short messy moss-green bob hair, large glossy black eyes, tiny fang smile, mischievous smug expression, round cheek marks, ragged brown poncho, rope belt, small pouch, tiny ankle boots, small curved iron dagger held low in one hand, compact agile body, cute trickster enemy mood, teal green and warm brown color palette.
```

Known result:

- `tmp/flat-color-zimage-setup/samples/zimage_flat_test_00005_.png` produced the best subculture-style goblin sample in the current pass.
- `tmp/flat-color-zimage-setup/samples/zimage_flat_test_00004_.png` produced the cleaner but plainer flat-color goblin sample.

Open tuning notes:

- LoRA strength `0.85` makes shapes too simple and can erase detail.
- LoRA strength `0.5-0.6` keeps the flat-color direction while preserving species and outfit detail.
- If the result becomes too toy-like, add `fantasy battle enemy`, `small weapon`, and a clearer outfit role.
- If the result loses silhouette, reduce accessories and emphasize one identity mark.

## Current Production Candidate Pipeline

Added on 2026-06-05 after comparing ConvertICO, Chafa, and a custom 200x100 conversion pass.

Goal:

- Generate a commercially usable enemy reference image through local ComfyUI.
- Keep the image flat-colored, readable, isolated on a white background, and suitable for ASCII reduction.
- Convert the image into reviewable ASCII art that keeps the original pose and enough character detail.
- Prefer a format close to `ascii-art-200x100.html`: 200 columns, 100 rows, ASCII characters only, colored per character, white background removed to spaces.

Recommended stack:

- Base model: Z-Image Turbo split ComfyUI files.
- Style LoRA: `Flat Color - Style` Z-Image version.
- Image output: 512x512 PNG, plain white background.
- ASCII output: custom 200x100 conversion script, not raw Chafa high-detail mode.

Local model files:

- `C:\Unity\ComfyUI\models\diffusion_models\z_image_turbo_bf16.safetensors`
- `C:\Unity\ComfyUI\models\text_encoders\qwen_3_4b.safetensors`
- `C:\Unity\ComfyUI\models\vae\ae.safetensors`
- `C:\Unity\ComfyUI\models\loras\zimage_flat_color_v2.1.safetensors`

Commercial-use notes:

- `Z-Image-Turbo` official Hugging Face release is Apache-2.0.
- `Flat Color - Style` Z-Image version was selected because Civitai metadata allowed commercial image use and no paid download was required after user-provided placement.
- Avoid non-commercial base models, character/IP LoRAs, or LoRAs whose required base model is non-commercial.
- For every new LoRA/base model, record source URL, version ID, local filename, and commercial-use conclusion before production use.

## Local ComfyUI Generation Procedure

ComfyUI endpoint:

```text
http://127.0.0.1:8188
```

Generation helper:

```text
tmp/flat-color-zimage-setup/generate_zimage_flat_test.py
```

Run command from repository root:

```powershell
& 'C:\Unity\ComfyUI\.venv\Scripts\python.exe' .\tmp\flat-color-zimage-setup\generate_zimage_flat_test.py
```

Current generated goblin sample:

```text
tmp/flat-color-zimage-setup/samples/zimage_goblin_female_00001_.png
```

Working ComfyUI graph shape:

- `UNETLoader`: `z_image_turbo_bf16.safetensors`, `weight_dtype=fp8_e4m3fn`
- `ModelSamplingFlux`: 512x512
- `CLIPLoader`: `qwen_3_4b.safetensors`, type `qwen_image`
- `VAELoader`: `ae.safetensors`
- `LoraLoader`: `zimage_flat_color_v2.1.safetensors`, model/clip strength about `0.5`
- `TextEncodeZImageOmni`: positive and negative prompts
- `KSampler`: 9 steps, CFG 1.0, Euler/simple
- `SaveImage`: prefix `zimage_goblin_female`

Prompt structure:

- Keep one reusable positive prompt for composition, style, scale, and game-asset constraints.
- Replace only the character detail block per enemy.
- Keep all enemies female-form unless the design spec changes.
- Keep background white and uncluttered so conversion can treat it as empty space.

Goblin positive prompt used for the current sample:

```text
A subculture anime mobile RPG female demi-human enemy character design, one single character, full body, centered composition, three-quarter front view, cute but fantasy-battle-ready mascot design, super-deformed chibi proportions, oversized head, small compact body, readable silhouette at small game size, expressive face, glossy anime eyes, soft round cheeks, playful confident expression, distinctive non-human features, clean recognizable species traits, simple animation-ready standing pose.

A tiny female goblin rogue with bright green skin, huge pointed goblin ears with darker green inner ear shapes, small leaf-shaped hair tuft, short messy moss-green bob hair, large glossy black eyes, tiny fang smile, mischievous smug expression, round cheek marks, ragged brown poncho, rope belt, small pouch, tiny ankle boots, small curved iron dagger held low in one hand, compact agile body, cute trickster enemy mood, teal green and warm brown color palette.

Flat color, no lineart, subtle dark edge shapes, cel-shaded anime color blocks, clean vector-like shapes, limited but appealing palette, polished mobile game asset style, crisp shape language, negative space, plain white background, no scenery, no text, no watermark.
```

Negative prompt used:

```text
male, masculine body, beard, old man, photorealistic, realistic human proportions, semi-realistic painting, 3d render, western comic style, heavy lineart, sketch, rough drawing, messy brush strokes, overly detailed rendering, noisy texture, complex background, scenery, environment, dramatic cinematic lighting, low contrast silhouette, cluttered design, too many accessories, extra props, extra characters, cropped body, close-up portrait, off-center composition, bad anatomy, broken limbs, extra arms, extra legs, missing hands, malformed hands, distorted face, asymmetrical eyes, dull expression, scary horror design, gore, blood, adult body proportions, overly sexualized outfit, revealing outfit, text, logo, watermark, signature, frame, border, low resolution, blurry, pixelated
```

## ASCII Conversion Procedure

Final recommended converter:

```text
tmp/flat-color-zimage-setup/make_ascii_200x100.py
```

Run command from repository root:

```powershell
& 'C:\Unity\ComfyUI\.venv\Scripts\python.exe' .\tmp\flat-color-zimage-setup\make_ascii_200x100.py
```

The script currently reads:

```text
tmp/flat-color-zimage-setup/samples/zimage_goblin_female_00001_.png
```

The script writes:

```text
tmp/flat-color-zimage-setup/goblin_ascii_color_200x100.html
tmp/flat-color-zimage-setup/goblin_ascii_color_200x100.ans
tmp/flat-color-zimage-setup/goblin_ascii_mono_200x100.txt
```

Preview screenshot generated for the current sample:

```text
tmp/flat-color-zimage-setup/goblin_ascii_color_200x100_preview.png
```

Conversion rules:

- Resize source image to exactly `200x100`.
- Treat transparent pixels and near-white low-saturation pixels as empty spaces.
- Use ASCII-only ramp:

```text
 .:-=+*#@
```

- Convert luminance to character density.
- Preserve original pose and canvas by resizing the whole image, not cropping the foreground.
- Store per-character RGB in HTML spans and ANSI 24-bit color escape codes.
- Keep a plain mono text file for quick structural checks.

Terminal preview command:

```powershell
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new()
Get-Content -Raw 'C:\Unity\Match3LogueLike\tmp\flat-color-zimage-setup\goblin_ascii_color_200x100.ans'
```

HTML preview:

```text
file:///C:/Unity/Match3LogueLike/tmp/flat-color-zimage-setup/goblin_ascii_color_200x100.html
```

## Rejected Or Secondary Conversion Methods

ConvertICO:

- URL: `https://convertico.com/image-to-ascii/`
- Commercial-use FAQ allows generated ASCII for commercial projects if the user has rights to the original image.
- Browser automation successfully uploaded the goblin PNG and produced `100 x 50 chars`.
- Result path:

```text
tmp/flat-color-zimage-setup/convertico_goblin_ascii_100x50.txt
```

- Limitation: useful for quick reference, but 100x50 was too low-detail for the current target and browser-generated HTML is not directly integrated into the local pipeline.

Chafa:

- Installed through winget as `hpjansson.Chafa`, observed version `1.18.2`.
- License checked through MacPorts as LGPL-3 family.
- Strong for terminal rendering, Unicode, color, and high-fidelity previews.
- Baseline high-detail command:

```powershell
chafa --format symbols --size 200x --colors full --work 9 image.png
```

- Output path:

```text
tmp/flat-color-zimage-setup/chafa_goblin_color_200.ans
```

- Limitation: 200-width color Unicode output looked closer to terminal image rendering than ASCII art.
- ASCII-only constrained Chafa commands were also tested, but the body became too dense with `@` characters compared to the desired ConvertICO-style output.
- Chafa does support character format selection. Important options:
  - `--symbols=SYMS`: restrict symbols used in the final output.
  - `--fill=SYMS`: restrict symbols used for fill/gradient choices.
  - `--glyph-file=FILE`: load glyph information from a specific font file.
- Chafa 1.18.2 accepted symbol/fill classes include:

```text
all ascii braille extra imported narrow solid ugly alnum bad diagonal geometric
inverted none space vhalf alpha block digit half latin quad stipple wedge
ambiguous border dot hhalf legacy sextant technical wide
```

- Classes can be combined with `+` and `-`, for example `block+border-diagonal` or `all-wide`.
- Dot/circle-like Chafa experiments to run:

```powershell
chafa --format symbols --symbols dot --fill dot --size 200x --colors full --work 9 image.png
chafa --format symbols --symbols dot+geometric --fill dot --size 200x --colors full --work 9 image.png
chafa --format symbols --symbols braille --size 200x --colors full --work 9 image.png
```

- Caveat: Chafa can constrain output to dot/geometric/braille symbol classes, but it still emits text glyphs. If we need true independently sized circles with per-cell radius data, that is a separate dot/SVG/mesh/raster renderer rather than the same TMP ASCII text path.
- Current production Python export scripts do not expose these Chafa symbol options yet; add them if the Chafa path becomes the primary converter path.

Exact-pose dot/SVG converter:

- Script:

```text
tmp/flat-color-zimage-setup/convert_goblin_exact_pose.py
```

- Output:

```text
tmp/flat-color-zimage-setup/ascii_goblin_female_exact/index.html
tmp/flat-color-zimage-setup/ascii_goblin_female_exact/goblin_female_exact_dot.svg
tmp/flat-color-zimage-setup/ascii_goblin_female_exact/goblin_female_exact_ascii.txt
```

- Benefit: preserves original pose and canvas exactly.
- Limitation: dot art is useful as a visual fallback, but the current preferred target is colored ASCII text.
- Current workspace status: `tmp/flat-color-zimage-setup/` is not present, so this dot/SVG converter is not currently runnable from this checkout without restoring that setup.

Current production Python scripts:

- These scripts use density ramps and edge characters, not Chafa symbol-class selection:
  - `tmp/production-ascii-enemy-pipeline/build_production_pack.py`
  - `tmp/production-ascii-enemy-pipeline/build_ascii_improved.py`
  - `tmp/production-ascii-enemy-pipeline/export_unity_ascii_resources.py`

```text
 .'`^",:;Il!i~+_-?][}{1)(|\/tfjrxnuvczXYUJCLQ0OZmwqpdbkhao*#MW&8%B@$
```

## Production Follow-Up

- 2026-06-05 prompt direction update:
  - The enemy image prompt script moved from mascot-like enemies toward `monster-girl / demi-human girl / gijinka enemy girl` art direction.
  - Current script path: `tmp/production-ascii-enemy-pipeline/build_production_pack.py`.
  - Existing originals were not regenerated after this prompt update.
  - `fire_bat` was updated with long black-to-crimson/orange/gold flame ombre anime hair, but `fire_bat_long_hair_v1.png` was not successfully saved before the run was stopped.
  - Local ComfyUI startup can hang on Windows WMI calls from Python `platform.*`; use a temporary no-WMI launcher or patch those calls before starting.
  - A generation attempt crashed with `Windows fatal exception: access violation` while DynamicVRAM/aimdo was enabled. Retry with `--disable-dynamic-vram` for stability.

- Parameterize `make_ascii_200x100.py` so it accepts input/output paths and enemy IDs.
- Generate one image per enemy first, then produce one HTML/ANSI/TXT triplet per enemy.
- For animation states, keep the same canvas size and prompt identity, then vary only pose/action: `idle`, `hit`, `attack`, `dead`.
- Build a review HTML that shows original image, colored ASCII, mono ASCII, enemy name, prompt, and generation seed.
- Before Unity import, decide whether final runtime asset should be HTML-like colored text, ANSI text, mono text, or a rendered texture generated from the ASCII HTML.
