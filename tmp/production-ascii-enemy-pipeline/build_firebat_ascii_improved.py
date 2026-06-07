from __future__ import annotations

import html
import math
from pathlib import Path

from PIL import Image, ImageEnhance, ImageFilter


ROOT = Path(__file__).resolve().parent
SOURCE = ROOT / "originals" / "fire_bat.png"
OUT_DIR = ROOT / "ascii" / "fire_bat" / "improved"

RAMP = " .'`^\",:;Il!i~+_-?][}{1)(|\\/tfjrxnuvczXYUJCLQ0OZmwqpdbkhao*#MW&8%B@$"

# Small firebat-specific ANSI palette. Fewer colors make the output read more
# like console art and less like a sampled RGB image.
PALETTE: list[tuple[str, tuple[int, int, int], int]] = [
    ("black", (0, 0, 0), 30),
    ("red", (128, 0, 0), 31),
    ("yellow", (128, 128, 0), 33),
    ("bright_black", (96, 96, 96), 90),
    ("bright_red", (255, 0, 0), 91),
    ("bright_yellow", (255, 255, 0), 93),
    ("bright_white", (255, 255, 255), 97),
]


def fit_on_white(image: Image.Image, columns: int, rows: int) -> Image.Image:
    """Resize with terminal cell aspect compensation and preserve white margins."""
    src = image.convert("RGBA")
    # Character cells are visually taller than wide. 120x60 cells approximate
    # a square image when the sampled pixel canvas is 120x120.
    sample_width = columns
    sample_height = rows * 2
    fitted = Image.new("RGBA", (sample_width, sample_height), (255, 255, 255, 255))
    src.thumbnail((sample_width, sample_height), Image.Resampling.LANCZOS)
    x = (sample_width - src.width) // 2
    y = (sample_height - src.height) // 2
    fitted.alpha_composite(src, (x, y))
    flat = Image.new("RGB", fitted.size, (255, 255, 255))
    flat.paste(fitted, mask=fitted.getchannel("A"))
    flat = ImageEnhance.Contrast(flat).enhance(1.18)
    flat = ImageEnhance.Color(flat).enhance(0.9)
    return flat.resize((columns, rows), Image.Resampling.LANCZOS)


def luminance(rgb: tuple[int, int, int]) -> float:
    r, g, b = rgb
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def saturation(rgb: tuple[int, int, int]) -> int:
    return max(rgb) - min(rgb)


def is_background(rgb: tuple[int, int, int]) -> bool:
    return luminance(rgb) > 246 and saturation(rgb) < 26


def nearest_palette(rgb: tuple[int, int, int]) -> tuple[str, tuple[int, int, int], int]:
    def distance(entry: tuple[str, tuple[int, int, int], int]) -> int:
        _name, color, _code = entry
        return sum((rgb[i] - color[i]) ** 2 for i in range(3))

    return min(PALETTE, key=distance)


def edge_char(gx: float, gy: float) -> str:
    ax = abs(gx)
    ay = abs(gy)
    if ax > ay * 1.7:
        return "|"
    if ay > ax * 1.7:
        return "-"
    return "/" if gx * gy > 0 else "\\"


def build_cells(image: Image.Image, columns: int, rows: int) -> tuple[list[str], list[list[int]], list[list[str]]]:
    pixels = image.load()
    gray = image.convert("L").filter(ImageFilter.GaussianBlur(radius=0.35)).load()
    chars: list[str] = []
    ansi_codes: list[list[int]] = []
    hex_colors: list[list[str]] = []

    for y in range(rows):
        row_chars: list[str] = []
        row_codes: list[int] = []
        row_hex: list[str] = []
        for x in range(columns):
            rgb = pixels[x, y]
            if is_background(rgb):
                row_chars.append(" ")
                row_codes.append(37)
                row_hex.append("ffffff")
                continue

            left = gray[max(0, x - 1), y]
            right = gray[min(columns - 1, x + 1), y]
            up = gray[x, max(0, y - 1)]
            down = gray[x, min(rows - 1, y + 1)]
            gx = right - left
            gy = down - up
            edge = math.hypot(gx, gy)

            lum = luminance(rgb)
            darkness = max(0.0, min(1.0, 1.0 - lum / 255.0))
            if edge > 28:
                ch = edge_char(gx, gy)
            else:
                density = max(0.0, min(1.0, darkness * 1.45))
                ch = RAMP[int(round(density * (len(RAMP) - 1)))]

            _name, color, code = nearest_palette(rgb)
            row_chars.append(ch)
            row_codes.append(code)
            row_hex.append(f"{color[0]:02x}{color[1]:02x}{color[2]:02x}")
        chars.append("".join(row_chars))
        ansi_codes.append(row_codes)
        hex_colors.append(row_hex)
    return chars, ansi_codes, hex_colors


def write_ansi(path: Path, chars: list[str], codes: list[list[int]]) -> None:
    lines: list[str] = []
    for y, row in enumerate(chars):
        parts: list[str] = []
        last_code: int | None = None
        for x, ch in enumerate(row):
            code = codes[y][x]
            if ch == " ":
                parts.append(" ")
                last_code = None
                continue
            if code != last_code:
                parts.append(f"\x1b[{code}m")
                last_code = code
            parts.append(ch)
        lines.append("".join(parts) + "\x1b[0m")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def write_html(path: Path, chars: list[str], colors: list[list[str]], columns: int, rows_count: int) -> None:
    rows: list[str] = []
    for y, row in enumerate(chars):
        parts: list[str] = []
        for x, ch in enumerate(row):
            escaped = "&nbsp;" if ch == " " else html.escape(ch)
            parts.append(f'<span style="color:#{colors[y][x]}">{escaped}</span>')
        rows.append("".join(parts))
    path.write_text(
        "\n".join(
            [
                "<!doctype html>",
                '<html lang="en">',
                "<head>",
                '<meta charset="utf-8">',
                f"<title>Fire Bat Improved ASCII {columns}x{rows_count}</title>",
                "<style>",
                "body{margin:0;padding:16px;background:#101216;}",
                'pre{font-family:Consolas,"Courier New",monospace;font-size:10px;line-height:1;letter-spacing:0;white-space:pre;}',
                "</style>",
                "</head>",
                "<body><pre>",
                *rows,
                "</pre></body>",
                "</html>",
                "",
            ]
        ),
        encoding="utf-8",
    )


def write_variant(columns: int, rows_count: int) -> None:
    image = fit_on_white(Image.open(SOURCE), columns, rows_count)
    chars, codes, colors = build_cells(image, columns, rows_count)
    suffix = f"{columns}x{rows_count}"
    (OUT_DIR / f"fire_bat_mono_edge_{suffix}.txt").write_text("\n".join(chars) + "\n", encoding="utf-8")
    write_ansi(OUT_DIR / f"fire_bat_ansi7_edge_{suffix}.ans", chars, codes)
    write_html(OUT_DIR / f"fire_bat_ansi7_edge_{suffix}.html", chars, colors, columns, rows_count)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    write_variant(120, 60)
    write_variant(80, 40)
    write_variant(140, 70)
    write_variant(160, 80)
    print(OUT_DIR)
    for path in sorted(OUT_DIR.iterdir()):
        print(f"{path.name}\t{path.stat().st_size}")


if __name__ == "__main__":
    main()
