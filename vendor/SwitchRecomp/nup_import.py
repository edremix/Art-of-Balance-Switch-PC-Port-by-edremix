#!/usr/bin/env python3
"""Validate and stage an unencrypted NUP v1 game dump for SwitchRecomp.

Implements the public NUP format specification (https://github.com/a55uka/nup,
SPEC.md, MIT-licensed specification). It does not decrypt NSP/XCI files or use
console keys. The input is treated as untrusted: hashes, ranges, tree shape,
codecs and output paths are checked before files are written.
"""

import hashlib
import os
import shutil
import struct
import sys

try:
    from compression import zstd
except ImportError as exc:
    raise SystemExit("NUP import needs the bundled Python 3.14 Zstandard module.") from exc


HEADER_SIZE = 0x80
PACKAGE_SIZE = 0x40
DIR_SIZE = 0x18
FILE_SIZE = 0x50
MAX_TOC_SIZE = 128 * 1024 * 1024
MAX_PACKAGES = 1024
MAX_NODES = 1_000_000
MAX_FILE_SIZE = 2 * 1024 * 1024 * 1024
MAX_TOTAL_SIZE = 16 * 1024 * 1024 * 1024
MAX_DEPTH = 256
ZSTD_WINDOW_LOG_MAX = 27  # Bound decoder window memory to 128 MiB.
COPY_CHUNK = 1024 * 1024


class NupError(Exception):
    pass


def fail(message):
    raise NupError(message)


def safe_name(raw, pool_size, label):
    off, length, raw_bytes = raw
    if length == 0 and label == "folder":
        return ""
    if length == 0 or off > pool_size or length > pool_size - off:
        fail("NUP has an invalid or empty " + label + " name.")
    try:
        name = raw_bytes.decode("utf-8", "strict")
    except UnicodeDecodeError:
        fail("NUP contains a name that is not valid UTF-8.")
    device_stem = name.split(".", 1)[0].upper()
    reserved_device = (device_stem in ("CON", "PRN", "AUX", "NUL") or
                       (len(device_stem) == 4 and device_stem[:3] in ("COM", "LPT") and device_stem[3] in "123456789"))
    if (name in (".", "..") or any(ch in name for ch in "/\\:*?\"<>|") or
            "\x00" in name or name.startswith(" ") or name.endswith((" ", ".")) or
            any(ord(ch) < 32 or ord(ch) == 127 for ch in name) or reserved_device):
        fail("NUP contains an unsafe path component.")
    return name


def parse_nup(path):
    size = os.path.getsize(path)
    if size < HEADER_SIZE:
        fail("The selected file is too small to be a NUP package.")
    with open(path, "rb") as f:
        header = f.read(HEADER_SIZE)
        if header[:4] != b"NUP\x01":
            fail("This is not an unencrypted NUP v1 file. Choose a .nup package or an extracted folder.")
        header_size, header_version = struct.unpack_from("<HH", header, 4)
        toc_offset, toc_size = struct.unpack_from("<QQ", header, 8)
        toc_hash = header[0x18:0x38]
        blob_offset, file_size = struct.unpack_from("<QQ", header, 0x38)
        package_count, flags = struct.unpack_from("<II", header, 0x48)
        if header_size < HEADER_SIZE or header_version < 1:
            fail("The NUP header version is not supported.")
        if flags != 0 or any(header[0x60:0x80]):
            fail("The NUP uses unsupported package flags.")
        if file_size != size or toc_offset != header_size or toc_size < 0x30 or toc_size > MAX_TOC_SIZE:
            fail("The NUP header contains invalid file or table sizes.")
        if toc_offset > size or toc_size > size - toc_offset:
            fail("The NUP table extends beyond the end of the file.")
        if blob_offset % 16 or blob_offset < toc_offset + toc_size or blob_offset > size:
            fail("The NUP data section has an invalid offset.")
        if package_count < 1 or package_count > MAX_PACKAGES:
            fail("The NUP package count is outside supported limits.")
        f.seek(toc_offset)
        toc = f.read(toc_size)
        if len(toc) != toc_size or hashlib.sha256(toc).digest() != toc_hash:
            fail("The NUP table checksum does not match; the file may be incomplete or damaged.")

        if toc[:4] != b"TOC\x01":
            fail("The NUP table version is not supported.")
        if struct.unpack_from("<Q", toc, 0x28)[0] != 0:
            fail("The NUP table contains unsupported reserved fields.")
        toc_packages = struct.unpack_from("<I", toc, 4)[0]
        dir_count, file_count, pool_off, pool_size = struct.unpack_from("<QQQQ", toc, 8)
        if toc_packages != package_count or dir_count > MAX_NODES or file_count > MAX_NODES:
            fail("The NUP table has inconsistent or excessive record counts.")
        if dir_count + file_count > MAX_NODES:
            fail("The NUP contains too many files and folders.")

        pkg_off = 0x30
        dir_off = pkg_off + package_count * PACKAGE_SIZE
        file_off = dir_off + dir_count * DIR_SIZE
        children_off = file_off + file_count * FILE_SIZE
        if children_off > toc_size:
            fail("The NUP table is truncated.")

        packages = []
        for i in range(package_count):
            off = pkg_off + i * PACKAGE_SIZE
            title_id, root_dir, exefs_dir, romfs_dir, version = struct.unpack_from("<QIIII", toc, off)
            kind, pkg_flags = struct.unpack_from("<BB", toc, off + 0x18)
            if (struct.unpack_from("<H", toc, off + 0x1A)[0] != 0 or
                    struct.unpack_from("<I", toc, off + 0x1C)[0] != 0 or
                    any(toc[off + 0x2C:off + PACKAGE_SIZE])):
                fail("A NUP package contains non-zero reserved fields.")
            meta_offset = struct.unpack_from("<Q", toc, off + 0x20)[0]
            meta_size = struct.unpack_from("<I", toc, off + 0x28)[0]
            if bool(meta_offset) != bool(meta_size) or (meta_size and
                    (meta_offset > size or meta_size > size - meta_offset)):
                fail("A NUP package metadata block is out of bounds.")
            if kind not in (0, 1, 2, 3, 4) or pkg_flags & ~1:
                fail("The NUP contains an unsupported package type or flag.")
            if root_dir >= dir_count or (exefs_dir != 0xFFFFFFFF and exefs_dir >= dir_count) or (romfs_dir != 0xFFFFFFFF and romfs_dir >= dir_count):
                fail("The NUP package points to a missing folder.")
            packages.append({"title_id": title_id, "root": root_dir, "exefs": exefs_dir,
                             "romfs": romfs_dir, "version": version, "kind": kind,
                             "flags": pkg_flags, "index": i,
                             "meta_offset": meta_offset, "meta_size": meta_size})

        dirs = []
        slot_count = 0
        ranges = []
        for i in range(dir_count):
            off = dir_off + i * DIR_SIZE
            name_off, name_len, first_child, child_count = struct.unpack_from("<IIII", toc, off)
            if struct.unpack_from("<Q", toc, off + 0x10)[0] != 0:
                fail("A NUP folder contains non-zero reserved fields.")
            if first_child + child_count > MAX_NODES:
                fail("The NUP folder table is outside supported limits.")
            slot_count = max(slot_count, first_child + child_count)
            if child_count:
                ranges.append((first_child, first_child + child_count))
            dirs.append({"name": (name_off, name_len), "first": first_child, "count": child_count})

        cursor = 0
        for start, end in sorted(ranges):
            if start != cursor:
                fail("The NUP child table has a gap or overlapping folder ranges.")
            cursor = end
        if cursor != slot_count:
            fail("The NUP child table is inconsistent.")

        slots_end = children_off + slot_count * 4
        if slots_end > toc_size or pool_off < slots_end or pool_size > toc_size - pool_off:
            fail("The NUP folder table or name table is truncated.")
        children = list(struct.unpack_from("<" + "I" * slot_count, toc, children_off)) if slot_count else []
        if any(node >= dir_count + file_count for node in children):
            fail("The NUP folder table points to a missing file or folder.")

        dir_names = []
        for record in dirs:
            off, length = record["name"]
            if length == 0:
                dir_names.append("")
                continue
            if off > pool_size or length > pool_size - off:
                fail("A NUP folder name is out of bounds.")
            try:
                raw_name = toc[pool_off + off:pool_off + off + length]
                name = safe_name((off, length, raw_name), pool_size, "folder")
            except NupError:
                raise
            dir_names.append(name)

        files = []
        for i in range(file_count):
            off = file_off + i * FILE_SIZE
            name_off, name_len, file_len, extent_off, extent_size = struct.unpack_from("<IIQQQ", toc, off)
            digest = toc[off + 0x20:off + 0x40]
            codec = toc[off + 0x40]
            codec_flags = toc[off + 0x41]
            if struct.unpack_from("<H", toc, off + 0x42)[0] != 0 or any(toc[off + 0x44:off + FILE_SIZE]):
                fail("A NUP file contains non-zero reserved fields.")
            if name_off > pool_size or name_len > pool_size - name_off:
                fail("A NUP file name is out of bounds.")
            try:
                name = safe_name((name_off, name_len, toc[pool_off + name_off:pool_off + name_off + name_len]), pool_size, "file")
            except NupError:
                raise
            if codec not in (0, 1) or codec_flags != 0:
                fail("The NUP uses a file compression method this release does not support.")
            if file_len > MAX_FILE_SIZE or extent_size > MAX_FILE_SIZE + 1024 * 1024:
                fail("A file in this NUP is larger than the safe import limit (2 GiB).")
            if file_len == 0:
                if extent_off != 0 or extent_size != 0 or codec != 0:
                    fail("The NUP contains an invalid empty file record.")
            elif (extent_off % 16 or extent_off < blob_offset or extent_off > size or
                  extent_size == 0 or extent_size > size - extent_off):
                fail("A NUP file extent is out of bounds.")
            if codec == 0 and extent_size != file_len:
                fail("An uncompressed NUP file has an invalid stored size.")
            files.append({"name": name, "size": file_len, "extent": extent_off,
                          "stored": extent_size, "sha256": digest, "codec": codec})

    # Reject partial extent overlap. Exact sharing is allowed when records match.
    extents = sorted((x["extent"], x["extent"] + x["stored"], x["sha256"], x["size"], x["codec"])
                     for x in files if x["stored"])
    for previous, current in zip(extents, extents[1:]):
        if current[0] < previous[1] and current[:5] != previous[:5]:
            fail("NUP file extents overlap in a way the format does not allow.")
    meta_ranges = sorted((p["meta_offset"], p["meta_offset"] + p["meta_size"])
                         for p in packages if p["meta_size"])
    for previous, current in zip(meta_ranges, meta_ranges[1:]):
        if current[0] < previous[1] and current != previous:
            fail("NUP metadata blocks overlap in a way the format does not allow.")
    for meta_start, meta_end in meta_ranges:
        if meta_start < blob_offset:
            fail("A NUP metadata block overlaps its header or table.")
        for extent_start, extent_end, _, _, _ in extents:
            if meta_start < extent_end and extent_start < meta_end:
                fail("A NUP metadata block overlaps a file extent.")
    return packages, dirs, files, children, toc, pool_off, pool_size


def enumerate_tree(root_index, dirs, files, children):
    result = []
    visited = set()
    referenced_files = set()

    def walk(dir_index, relative, active, depth):
        if depth > MAX_DEPTH:
            fail("The NUP folder tree is nested too deeply.")
        if dir_index in active:
            fail("The NUP folder tree contains a cycle.")
        if dir_index in visited:
            fail("The NUP folder tree refers to the same folder more than once.")
        visited.add(dir_index)
        active.add(dir_index)
        record = dirs[dir_index]
        local_names = set()
        for slot in children[record["first"]:record["first"] + record["count"]]:
            if slot < len(dirs):
                child_index = slot
                name = dirs[child_index]["name_text"]
                if not name:
                    fail("The NUP contains an empty folder name.")
                if name.casefold() in local_names:
                    fail("The NUP contains duplicate names in a folder.")
                local_names.add(name.casefold())
                child_path = os.path.join(relative, name) if relative else name
                walk(child_index, child_path, active, depth + 1)
            else:
                file_index = slot - len(dirs)
                if file_index < 0 or file_index >= len(files):
                    fail("The NUP folder tree points to a missing file.")
                if file_index in referenced_files:
                    fail("A NUP file is referenced more than once in a package tree.")
                referenced_files.add(file_index)
                name = files[file_index]["name"]
                if name.casefold() in local_names:
                    fail("The NUP contains duplicate names in a folder.")
                local_names.add(name.casefold())
                file_path = os.path.join(relative, name) if relative else name
                result.append((file_path, file_index))
        active.remove(dir_index)

    walk(root_index, "", set(), 0)
    return result


def write_package_tree(nup_file, dest, root_index, dirs, files, children):
    os.makedirs(dest, exist_ok=True)
    file_list = enumerate_tree(root_index, dirs, files, children)
    total = sum(files[index]["size"] for _, index in file_list)
    if total > MAX_TOTAL_SIZE:
        fail("This NUP section exceeds the safe import limit (16 GiB).")
    free = shutil.disk_usage(dest).free
    if total > free:
        fail("There is not enough free disk space to unpack the selected NUP.")
    with open(nup_file, "rb") as source:
        for relative, index in file_list:
            record = files[index]
            target = os.path.abspath(os.path.join(dest, relative))
            if os.path.commonpath((os.path.abspath(dest), target)) != os.path.abspath(dest):
                fail("The NUP contains a path outside the import folder.")
            os.makedirs(os.path.dirname(target), exist_ok=True)
            partial = target + ".nup-partial"
            digest = hashlib.sha256()
            written = 0
            try:
                source.seek(record["extent"])
                with open(partial, "xb") as output:
                    if record["codec"] == 0:
                        remaining = record["stored"]
                        while remaining:
                            block = source.read(min(COPY_CHUNK, remaining))
                            if not block:
                                fail("The NUP ended before a file extent was fully read.")
                            output.write(block)
                            digest.update(block)
                            written += len(block)
                            remaining -= len(block)
                    else:
                        frame_header = source.read(min(18, record["stored"]))
                        info = zstd.get_frame_info(frame_header)
                        if info.decompressed_size != record["size"]:
                            fail("A compressed NUP file has an invalid or missing declared size.")
                        source.seek(record["extent"])
                        decoder = zstd.ZstdDecompressor(options={
                            zstd.DecompressionParameter.window_log_max: ZSTD_WINDOW_LOG_MAX
                        }).decompressobj()
                        remaining = record["stored"]
                        while remaining:
                            block = source.read(min(64 * 1024, remaining))
                            if not block:
                                fail("The NUP ended before a compressed extent was fully read.")
                            remaining -= len(block)
                            while block or not decoder.needs_input:
                                room = record["size"] + 1 - written
                                if room <= 0:
                                    fail("A compressed NUP file exceeds its declared output size.")
                                output_block = decoder.decompress(block, min(COPY_CHUNK, room))
                                block = b""
                                if output_block:
                                    written += len(output_block)
                                    if written > record["size"]:
                                        fail("A compressed NUP file exceeds its declared output size.")
                                    output.write(output_block)
                                    digest.update(output_block)
                                if decoder.eof:
                                    if decoder.unused_data or remaining:
                                        fail("A compressed NUP extent contains trailing data or more than one frame.")
                                    break
                                if decoder.needs_input:
                                    break
                                if not output_block:
                                    fail("The compressed NUP decoder made no progress.")
                        if not decoder.eof:
                            fail("A compressed NUP file ended before its Zstandard frame was complete.")
                if written != record["size"] or digest.digest() != record["sha256"]:
                    fail("A NUP file failed its size or SHA-256 check; the package may be damaged.")
                os.replace(partial, target)
            except Exception:
                try:
                    os.remove(partial)
                except OSError:
                    pass
                raise
            # Stable timestamps make the launcher reuse a compiled NUP on later runs.
            os.utime(target, (0, 0))


def overlay(source, destination):
    if not os.path.isdir(source):
        return
    os.makedirs(destination, exist_ok=True)
    for entry in os.scandir(source):
        src = entry.path
        dst = os.path.join(destination, entry.name)
        if entry.is_dir(follow_symlinks=False):
            overlay(src, dst)
        elif entry.is_file(follow_symlinks=False):
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copyfile(src, dst)
            os.utime(dst, (0, 0))
        else:
            fail("The NUP import produced a non-regular file.")


def import_nup(nup_file, destination):
    if not os.path.isfile(nup_file):
        fail("The selected NUP file could not be found.")
    if not os.path.isdir(destination) or os.listdir(destination):
        fail("The NUP staging folder must be empty.")
    packages, dirs, files, children, toc, pool_off, pool_size = parse_nup(nup_file)
    # Attach parsed directory names only after the checksum-verified TOC has been parsed.
    for i, record in enumerate(dirs):
        off, length = record["name"]
        record["name_text"] = toc[pool_off + off:pool_off + off + length].decode("utf-8", "strict")

    bases = [p for p in packages if p["kind"] == 0]
    if len(bases) != 1:
        fail("This NUP must contain exactly one base game. Update-only and multi-game NUPs are not supported.")
    base = bases[0]
    updates = [p for p in packages if p["kind"] == 1]
    if not updates:
        fail("This NUP has no update package. Choose a NUP that includes the Art of Balance base game and update.")
    if any((p["title_id"] & ~0xFFF) != (base["title_id"] & ~0xFFF) for p in updates):
        fail("This NUP includes an update for a different title. Choose the matching Art of Balance base game and update.")
    if any(p["flags"] & 1 for p in updates):
        fail("This NUP marks an update as standalone. Repack it with the base game included.")
    updates.sort(key=lambda p: (p["version"], p["index"]))
    if len({p["version"] for p in updates}) != len(updates):
        fail("The NUP has two update packages with the same version; choose a NUP with one package per update version.")

    exefs_out = os.path.join(destination, "exefs")
    romfs_out = os.path.join(destination, "romfs")
    if base["exefs"] != 0xFFFFFFFF:
        write_package_tree(nup_file, exefs_out, base["exefs"], dirs, files, children)
    if base["romfs"] != 0xFFFFFFFF:
        write_package_tree(nup_file, romfs_out, base["romfs"], dirs, files, children)

    for update in updates:
        update_stage = os.path.join(destination, ".update-stage")
        os.makedirs(update_stage, exist_ok=True)
        update_exefs = 0xFFFFFFFF
        update_romfs = 0xFFFFFFFF
        if update["exefs"] != 0xFFFFFFFF:
            write_package_tree(nup_file, os.path.join(update_stage, "exefs"), update["exefs"], dirs, files, children)
            overlay(os.path.join(update_stage, "exefs"), exefs_out)
        if update["romfs"] != 0xFFFFFFFF:
            write_package_tree(nup_file, os.path.join(update_stage, "romfs"), update["romfs"], dirs, files, children)
            overlay(os.path.join(update_stage, "romfs"), romfs_out)
        shutil.rmtree(update_stage)

    if not os.path.isfile(os.path.join(exefs_out, "main")) or not os.path.isdir(romfs_out):
        fail("This NUP does not contain both ExeFS/main and RomFS. Make a NUP with the base game and its update.")
    versions = ", ".join(str(p["version"]) for p in updates)
    print("NUP valid: title 0x%016X, base version %d%s" % (
        base["title_id"], base["version"],
        ("; merged update version(s): " + versions) if updates else ""), flush=True)


def main(argv):
    if len(argv) != 3:
        print("Usage: nup_import.py input.nup empty-output-folder", file=sys.stderr)
        return 2
    try:
        import_nup(os.path.abspath(argv[1]), os.path.abspath(argv[2]))
        return 0
    except (NupError, OSError, ValueError, struct.error) as exc:
        print("NUP import failed: " + str(exc), file=sys.stderr, flush=True)
        return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
