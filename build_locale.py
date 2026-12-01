import argparse
import gzip
import hashlib
import json
import re
import struct
import zlib
from collections import Counter
from pathlib import Path

from clover_assets import Asset, Reader, apply_edits, source_terms
from clover_pixels import (
    anatomy_caption, calendar_caption, caption_edits, cookie_caption, deep_caption, dlc_caption,
    inner_eye_caption, magazine_page_caption, memory_card_caption, memory_machine_caption,
    memory_pack_caption, plaque, warning_sign,
)


EN = 1
BUILD = "22785177"
BASE_SHA256 = {
    "Managed/Assembly-CSharp.dll": "7e904219b9c26bb58efd9170d13dfb5070bd848add6d2d117223910284a7498e",
    "resources.assets": "04ad78a021e834ab65052dd0a5962acf52a9d053de3a6f4b0cb45668444fc4d2",
    "sharedassets0.assets": "00560e5fed608b4677154b833e4e840055cff15029143bd8f59a2defedf80e9d",
    "sharedassets0.assets.resS": "22a76f2e5eea200eda237b801ed14ae857f8de4dfc90b26cd52aacbab63d940d",
    "sharedassets2.assets.resS": "53f17c4aaca1a89a5822a42ed57eb935c91b1d8433f97f40aa82f154023b1187",
    "level0": "84ff896a40173f162f55b2f054bd80d935133a3ba981fd1d7d121c8462da9793",
    "level1": "4be683168fdab7c525213f024d41cae816e5fb5032acea50b3f30f975a8bba3d",
    "level2": "d258843cbf86e7371662078847129c9aec51759a098ecf5892d53b381e303038",
}

ROOT = Path(__file__).resolve().parent
MEMORY_CARD_TEXTURE_OFFSETS = (
    0x457720, 0x4821E0, 0x9882A0, 0x9B3D60, 0xC788B0, 0x1E72EF0, 0x1F1E4D0,
    0x253C610, 0x2670100, 0x2685660, 0x2A29C00, 0x2C01180, 0x2C56720, 0x3174D90,
    0x33A4370, 0x34418F0, 0x3456E50, 0x3723C50, 0x46B3D70, 0x474A2F0, 0x51A28E0,
    0x5377420, 0x5593EF0, 0x586AF30, 0x588AF50, 0x61CEBB0, 0x63E1180, 0x662F600,
)
MEMORY_PACK_TEXTURE_OFFSET = 0x3F91A50
MEMORY_MACHINE_TEXTURE_OFFSET = 0x15ED900
TOKENS = re.compile(r"\[[^\]\n]+\]|<[^>\n]+>")


TEXTURE_ASSETS = ("sharedassets0.assets", "sharedassets2.assets")
BASE_SHA256[TEXTURE_ASSETS[1]] = "08b60cc9ccaa746a8c9517ee07af457b7496d4d4a916bb99828fb206dcc33baf"

def original_file(data_root, name):
    for root in (data_root, data_root.parent / "CloverPit-UA-backup"):
        path = root / name
        if path.is_file():
            content = path.read_bytes()
            if hashlib.sha256(content).hexdigest() == BASE_SHA256[name]:
                return content
    raise ValueError(f"{name}: expected original CloverPit Steam build {BUILD} files or backups")


def text_changes():
    entries = json.loads((ROOT / "pl.json").read_text("utf-8"))
    if not isinstance(entries, dict) or len(entries) != 1542:
        raise ValueError("pl.json must contain the 1542 text entries for this Steam build")
    if not all(isinstance(value, str) and value.strip() for value in entries.values()):
        raise ValueError("pl.json contains an empty or invalid translation")
    return entries


def checked_translations(data_root):
    polish = text_changes()
    resource = Asset(original_file(data_root, "resources.assets"))
    terms, _ = source_terms(resource.objects[1542].data)
    values = {key: slots[EN][2] for key, (_, slots) in terms.items() if slots[EN][2]}
    if values.keys() != polish.keys():
        raise ValueError("Translation keys do not match the English source")
    for key, english in values.items():
        translation = polish[key]
        if Counter(TOKENS.findall(english)) != Counter(TOKENS.findall(translation)):
            raise ValueError(f"Placeholder or tag mismatch in {key}")
        if "\r\n" in english:
            polish[key] = translation.replace("\n", "\r\n")
    return polish


def texture_changes(name, stream):
    if name == TEXTURE_ASSETS[0]:
        yield from caption_edits(stream, MEMORY_PACK_TEXTURE_OFFSET, 128, 128, (10, 72, 46, 91), memory_pack_caption)
        yield from caption_edits(stream, 0x01F6DB10, 128, 128, (109, 70, 113, 94), magazine_page_caption)
        return
    wall, shop = warning_sign(), plaque()
    yield 0x033B98D0, 0x033B98D0 + len(wall), wall
    yield 0x065FE080, 0x065FE080 + len(shop), shop
    yield from caption_edits(stream, 0x5F275F0, 512, 256, (200, 104, 485, 214), dlc_caption)
    yield from caption_edits(stream, 0xC6B350, 64, 64, (30, 16, 45, 21), calendar_caption)
    yield from caption_edits(stream, 0x5880490, 64, 64, (28, 42, 35, 63), cookie_caption)
    for offset in MEMORY_CARD_TEXTURE_OFFSETS:
        yield from caption_edits(stream, offset, 128, 128, (84, 54, 120, 73), memory_card_caption)
    yield from caption_edits(
        stream, MEMORY_MACHINE_TEXTURE_OFFSET, 128, 128, (101, 50, 107, 126), memory_machine_caption,
    )
    yield from caption_edits(stream, 0x0210BAA0, 128, 128, (12, 57, 115, 65), inner_eye_caption)
    yield from caption_edits(stream, 0x03108290, 128, 128, (16, 57, 112, 104), deep_caption)
    yield from caption_edits(
        stream, 0x02161020, 96, 128, (6, 9, 43, 19),
        lambda pixels: anatomy_caption(pixels, "Oko", 43, 19),
    )
    yield from caption_edits(
        stream, 0x03CAA7C0, 96, 128, (6, 9, 92, 19),
        lambda pixels: anatomy_caption(pixels, "Układ kostny", 92, 19),
    )


def texture_payload(data_root):
    textures = []
    for name in TEXTURE_ASSETS:
        original = original_file(data_root, name)
        asset = Asset(original)
        stream_name = f"{name}.resS"
        stream = original_file(data_root, stream_name)
        pending = sorted(texture_changes(name, stream), reverse=True)
        ranges = []
        for item, texture_name in asset.names():
            if item.class_id != 28:
                continue
            stream_pos = item.data.rfind(stream_name.encode("ascii"))
            if stream_pos < 16:
                continue
            offset, length = struct.unpack_from("<QI", item.data, stream_pos - 16)
            ranges.append((offset, length, item, texture_name))
        for offset, length, item, texture_name in sorted(ranges, key=lambda row: row[0]):
            if not pending or pending[-1][0] >= offset + length:
                continue
            runs = []
            while pending and pending[-1][0] < offset + length:
                start, stop, replacement = pending.pop()
                if not offset <= start <= stop <= offset + length or stop - start != len(replacement):
                    raise ValueError(f"Invalid pixel changes for {texture_name}")
                runs.append((start - offset, replacement))
            layout = Reader(item.data)
            layout.str()
            _, width, height, raw_size, _, format_id, mip_count = layout.read("7i")
            if raw_size != length or format_id not in (3, 4):
                raise ValueError(f"Unexpected texture storage for {texture_name}")
            textures.append((texture_name, width, height, format_id, mip_count, length, stream_name,
                             offset, hashlib.sha256(stream[offset:offset + length]).digest(), runs))
        if pending:
            raise ValueError(f"Unmapped texture changes in {stream_name}")
    if len(textures) != 40 or len({row[0] for row in textures}) != len(textures):
        raise ValueError(f"Unexpected localized texture inventory ({len(textures)})")
    return textures


def write_string(output, value):
    encoded = value.encode("utf-8")
    size = len(encoded)
    while size >= 128:
        output.write(bytes([(size & 127) | 128]))
        size >>= 7
    output.write(bytes([size]) + encoded)


def open_payload(target):
    return gzip.GzipFile(filename=str(target), mode="wb", mtime=0)


def write_locale(data_root, target):
    polish = checked_translations(data_root)
    textures = texture_payload(data_root)
    with open_payload(target) as output:
        output.write(b"PL02" + struct.pack("<i", len(polish)))
        for key, value in polish.items():
            write_string(output, key)
            write_string(output, value)
        output.write(struct.pack("<i", len(textures)))
        for name, width, height, format_id, mip_count, length, stream_name, offset, digest, runs in textures:
            write_string(output, name)
            output.write(struct.pack("<5i", width, height, format_id, mip_count, length))
            write_string(output, stream_name)
            output.write(struct.pack("<q", offset) + digest)
            output.write(struct.pack("<i", len(runs)))
            for start, replacement in runs:
                output.write(struct.pack("<2i", start, len(replacement)))
                output.write(replacement)
    print(f"{len(polish)} translations and {len(textures)} localized textures")


def png_chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))


def export_artwork(data_root, directory):
    textures = texture_payload(data_root)
    directory.mkdir(parents=True, exist_ok=True)
    streams = {f"{name}.resS": original_file(data_root, f"{name}.resS") for name in TEXTURE_ASSETS}
    for name, width, height, fmt, _, length, stream, offset, _, edits in textures:
        original = streams[stream][offset:offset + length]
        pixels = apply_edits(original, [(start, start + len(insert), insert) for start, insert in edits])
        channels = 3 if fmt == 3 else 4
        stride = width * channels
        rows = b"".join(b"\x00" + pixels[y * stride:(y + 1) * stride] for y in reversed(range(height)))
        header = struct.pack(">IIBBBBB", width, height, 8, 2 if channels == 3 else 6, 0, 0, 0)
        png = b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", header)
        png += png_chunk(b"IDAT", zlib.compress(rows)) + png_chunk(b"IEND", b"")
        (directory / f"{name}.png").write_bytes(png)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=f"Build the CloverPit Polish locale for Steam build {BUILD}")
    parser.add_argument("--game", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--artwork", action="store_true")
    args = parser.parse_args()
    data = args.game / "CloverPit_Data"
    if args.artwork:
        export_artwork(data, args.output)
    else:
        write_locale(data, args.output)
