from __future__ import annotations

from collections import deque
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parent
OLD_DIR = ROOT / "originals" / "Old"


def is_foreground(pixel: tuple[int, int, int]) -> bool:
    r, g, b = pixel
    return not (r > 244 and g > 244 and b > 244 and max(pixel) - min(pixel) < 28)


def should_remove_component(xs: list[int], ys: list[int], area: int) -> bool:
    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    width = max_x - min_x + 1
    height = max_y - min_y + 1
    near_bottom = min_y >= 430
    near_edge = min_x <= 60 or max_x >= 452
    small = area <= 900 and width <= 150 and height <= 38
    tiny_edge_noise = area <= 250 and near_edge
    return (near_bottom and small) or tiny_edge_noise


def clean_image(path: Path) -> int:
    image = Image.open(path).convert("RGB")
    pixels = image.load()
    width, height = image.size
    seen = [[False] * width for _ in range(height)]
    removed = 0

    for y in range(height):
        for x in range(width):
            if seen[y][x] or not is_foreground(pixels[x, y]):
                seen[y][x] = True
                continue
            queue: deque[tuple[int, int]] = deque([(x, y)])
            seen[y][x] = True
            comp: list[tuple[int, int]] = []
            while queue:
                cx, cy = queue.popleft()
                comp.append((cx, cy))
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= width or ny >= height or seen[ny][nx]:
                        continue
                    seen[ny][nx] = True
                    if is_foreground(pixels[nx, ny]):
                        queue.append((nx, ny))
            xs = [p[0] for p in comp]
            ys = [p[1] for p in comp]
            if should_remove_component(xs, ys, len(comp)):
                for px, py in comp:
                    pixels[px, py] = (255, 255, 255)
                removed += 1
    image.save(path)
    return removed


def main() -> None:
    total = 0
    for path in sorted(OLD_DIR.glob("*.png")):
        if path.name.startswith("humanized_regen_contact_sheet"):
            continue
        removed = clean_image(path)
        if removed:
            print(f"{path.name}: removed {removed}")
            total += removed
    print(f"removed components: {total}")


if __name__ == "__main__":
    main()
