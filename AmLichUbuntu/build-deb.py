#!/usr/bin/env python3
"""
Builds a standards-compliant Debian/Ubuntu .deb installer package
(AmLichVietNam-2.6.0-amd64.deb) directly from the unpacked linux-x64 publish output.
"""
import gzip
import hashlib
import io
import os
import sys
import tarfile
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
STAGE_DIR = ROOT / "AmLichUbuntu" / "bin" / "deb-stage"
ICON_SRC = ROOT / "AmLichDesktop" / "Assets" / "app-logo.png"
OUT_DIR = ROOT / "Publish-Ubuntu"
DEB_PATH = OUT_DIR / "AmLichVietNam-2.6.0-amd64.deb"

PKG_NAME = "amlich-vietnam"
VERSION = "2.6.0"
ARCH = "amd64"
NOW = int(time.time())


def add_dir(tf: tarfile.TarFile, arcname: str, mode: int = 0o755) -> None:
    ti = tarfile.TarInfo(name=arcname)
    ti.type = tarfile.DIRTYPE
    ti.mode = mode
    ti.uid = 0
    ti.gid = 0
    ti.uname = "root"
    ti.gname = "root"
    ti.mtime = NOW
    tf.addfile(ti)


def add_bytes(tf: tarfile.TarFile, arcname: str, data: bytes, mode: int = 0o644) -> None:
    ti = tarfile.TarInfo(name=arcname)
    ti.type = tarfile.REGTYPE
    ti.size = len(data)
    ti.mode = mode
    ti.uid = 0
    ti.gid = 0
    ti.uname = "root"
    ti.gname = "root"
    ti.mtime = NOW
    tf.addfile(ti, io.BytesIO(data))


def make_ar_member(name: str, data: bytes) -> bytes:
    header = (
        f"{name:<16}"
        f"{NOW:<12}"
        f"{'0':<6}"
        f"{'0':<6}"
        f"{'100644':<8}"
        f"{len(data):<10}"
        "`\n"
    ).encode("ascii")
    assert len(header) == 60, f"Invalid ar header length: {len(header)}"
    pad = b"\n" if (len(data) % 2 == 1) else b""
    return header + data + pad


def build_deb() -> None:
    if not STAGE_DIR.is_dir():
        print(f"ERROR: Missing staging directory: {STAGE_DIR}", file=sys.stderr)
        sys.exit(1)
    if not (STAGE_DIR / "AmLichUbuntu").is_file():
        print(f"ERROR: Missing binary: {STAGE_DIR / 'AmLichUbuntu'}", file=sys.stderr)
        sys.exit(1)

    OUT_DIR.mkdir(parents=True, exist_ok=True)

    # 1. Build data.tar.gz & compute Installed-Size + md5sums
    data_buf = io.BytesIO()
    md5_lines: list[str] = []
    total_bytes = 0

    def record_file(tf: tarfile.TarFile, rel_no_dot: str, content: bytes, mode: int) -> None:
        nonlocal total_bytes
        add_bytes(tf, f"./{rel_no_dot}", content, mode)
        total_bytes += len(content)
        md5_hex = hashlib.md5(content).hexdigest()
        md5_lines.append(f"{md5_hex}  {rel_no_dot}\n")

    with gzip.GzipFile(filename="", mode="wb", fileobj=data_buf, compresslevel=6, mtime=NOW) as gz:
        with tarfile.open(fileobj=gz, mode="w", format=tarfile.USTAR_FORMAT) as tf:
            for d in [
                "./",
                "./opt",
                "./opt/amlich-vietnam",
                "./usr",
                "./usr/bin",
                "./usr/share",
                "./usr/share/applications",
                "./usr/share/icons",
                "./usr/share/icons/hicolor",
                "./usr/share/icons/hicolor/256x256",
                "./usr/share/icons/hicolor/256x256/apps",
                "./usr/share/pixmaps",
            ]:
                add_dir(tf, d)

            # Add all published files under /opt/amlich-vietnam/
            seen_dirs: set[str] = set()
            for root_path, dirs, files in os.walk(STAGE_DIR):
                dirs.sort()
                files.sort()
                rel_dir = Path(root_path).relative_to(STAGE_DIR)
                if str(rel_dir) != ".":
                    posix_sub = rel_dir.as_posix()
                    if posix_sub not in seen_dirs:
                        add_dir(tf, f"./opt/amlich-vietnam/{posix_sub}")
                        seen_dirs.add(posix_sub)

                for fname in files:
                    full_path = Path(root_path) / fname
                    rel_file = (rel_dir / fname).as_posix() if str(rel_dir) != "." else fname
                    content = full_path.read_bytes()
                    is_exec = (fname == "AmLichUbuntu") or fname.endswith(".sh")
                    mode = 0o755 if is_exec else 0o644
                    record_file(tf, f"opt/amlich-vietnam/{rel_file}", content, mode)

            # Launcher wrapper at /usr/bin/amlich-vietnam (sets working dir & logs any fatal stderr)
            launcher = (
                "#!/bin/sh\n"
                "cd /opt/amlich-vietnam || exit 1\n"
                "exec /opt/amlich-vietnam/AmLichUbuntu \"$@\"\n"
            ).encode("utf-8")
            record_file(tf, "usr/bin/amlich-vietnam", launcher, 0o755)

            # Desktop Entry for Ubuntu App Menu (Show Applications)
            desktop_entry = (
                "[Desktop Entry]\n"
                "Version=1.0\n"
                "Type=Application\n"
                "Name=Âm Lịch Việt Nam\n"
                "GenericName=Lịch Âm Dương Desktop\n"
                "Comment=Lịch Âm Dương, Thời tiết, 15 kiểu khung viền & Nhắc việc Việt Nam\n"
                "Exec=/usr/bin/amlich-vietnam\n"
                "Icon=amlich-vietnam\n"
                "Terminal=false\n"
                "Categories=Utility;Calendar;\n"
                "StartupWMClass=AmLichUbuntu\n"
            ).encode("utf-8")
            record_file(tf, "usr/share/applications/amlich-vietnam.desktop", desktop_entry, 0o644)

            # App icons
            icon_bytes = ICON_SRC.read_bytes()
            record_file(tf, "usr/share/icons/hicolor/256x256/apps/amlich-vietnam.png", icon_bytes, 0o644)
            record_file(tf, "usr/share/pixmaps/amlich-vietnam.png", icon_bytes, 0o644)

    data_tar_gz = data_buf.getvalue()
    installed_kb = max(1, (total_bytes + 1023) // 1024)

    # 2. Build control.tar.gz (clean universal Depends without '|' alternations for Ubuntu 24.04 PackageKit)
    control_text = (
        f"Package: {PKG_NAME}\n"
        f"Version: {VERSION}\n"
        "Section: utils\n"
        "Priority: optional\n"
        f"Architecture: {ARCH}\n"
        "Maintainer: Ho Phuong Lam <hophuonglam@outlook.com>\n"
        f"Installed-Size: {installed_kb}\n"
        "Depends: libc6, libstdc++6, curl, libfontconfig1, libfreetype6, libx11-6, libice6, libsm6, libxrandr2, libxi6, libxcursor1\n"
        "Description: Am Lich Viet Nam Desktop Widget\n"
        " Phan mem Am Lich Viet Nam dat tren man hinh Desktop cho Ubuntu.\n"
        " Ho tro 4 hinh dang lich (Dung, Bat giac, Ngang, Tron co dong ho La Ma),\n"
        " 4 che do hien thi, 7 chu de, 15 kieu khung vien, 30 anh nen Viet Nam,\n"
        " du bao thoi tiet 5 ngay, tra cuu doi ngay Am-Duong va nhac viec thong minh.\n"
    ).encode("utf-8")

    postinst = (
        "#!/bin/sh\n"
        "set -e\n"
        "if command -v update-desktop-database >/dev/null 2>&1; then\n"
        "  update-desktop-database -q /usr/share/applications || true\n"
        "fi\n"
        "if command -v gtk-update-icon-cache >/dev/null 2>&1; then\n"
        "  gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor || true\n"
        "fi\n"
        "exit 0\n"
    ).encode("utf-8")

    postrm = (
        "#!/bin/sh\n"
        "set -e\n"
        "if command -v update-desktop-database >/dev/null 2>&1; then\n"
        "  update-desktop-database -q /usr/share/applications || true\n"
        "fi\n"
        "exit 0\n"
    ).encode("utf-8")

    md5sums_bytes = "".join(md5_lines).encode("utf-8")

    ctrl_buf = io.BytesIO()
    with gzip.GzipFile(filename="", mode="wb", fileobj=ctrl_buf, compresslevel=6, mtime=NOW) as gz:
        with tarfile.open(fileobj=gz, mode="w", format=tarfile.USTAR_FORMAT) as tf:
            add_dir(tf, "./")
            add_bytes(tf, "./control", control_text, 0o644)
            add_bytes(tf, "./md5sums", md5sums_bytes, 0o644)
            add_bytes(tf, "./postinst", postinst, 0o755)
            add_bytes(tf, "./postrm", postrm, 0o755)
    control_tar_gz = ctrl_buf.getvalue()

    # 3. Assemble final .deb (ar archive)
    deb_bytes = (
        b"!<arch>\n"
        + make_ar_member("debian-binary", b"2.0\n")
        + make_ar_member("control.tar.gz", control_tar_gz)
        + make_ar_member("data.tar.gz", data_tar_gz)
    )
    DEB_PATH.write_bytes(deb_bytes)
    print(f"BUILT_DEB_OK: {DEB_PATH} ({len(deb_bytes) / (1024 * 1024):.2f} MB, Installed-Size={installed_kb} KB)")

    # 4. Self-verify .deb structure (ar magic + 3 members + executable bits + zero CRLF)
    raw = DEB_PATH.read_bytes()
    assert raw[:8] == b"!<arch>\n", "Bad ar magic"
    pos = 8
    members: dict[str, bytes] = {}
    while pos < len(raw):
        hdr = raw[pos : pos + 60]
        assert hdr[58:60] == b"`\n", f"Bad ar member trailer at {pos}"
        mname = hdr[:16].decode("ascii").strip()
        msize = int(hdr[48:58].decode("ascii").strip())
        payload = raw[pos + 60 : pos + 60 + msize]
        members[mname] = payload
        pos += 60 + msize + (msize % 2)

    assert list(members.keys()) == ["debian-binary", "control.tar.gz", "data.tar.gz"], f"Unexpected members: {list(members.keys())}"
    assert members["debian-binary"] == b"2.0\n"

    with tarfile.open(fileobj=io.BytesIO(members["control.tar.gz"]), mode="r:gz") as ctf:
        ctrl_names = {m.name: m.mode for m in ctf.getmembers()}
        assert ctrl_names["./postinst"] == 0o755
        assert ctrl_names["./postrm"] == 0o755
        assert b"\r" not in ctf.extractfile("./control").read()
        assert b"\r" not in ctf.extractfile("./postinst").read()

    with tarfile.open(fileobj=io.BytesIO(members["data.tar.gz"]), mode="r:gz") as dtf:
        data_modes = {m.name: m.mode for m in dtf.getmembers()}
        assert data_modes["./opt/amlich-vietnam/AmLichUbuntu"] == 0o755, "AmLichUbuntu not executable!"
        assert data_modes["./usr/bin/amlich-vietnam"] == 0o755, "Launcher not executable!"
        assert "./usr/share/applications/amlich-vietnam.desktop" in data_modes
        assert b"\r" not in dtf.extractfile("./usr/bin/amlich-vietnam").read()

    print("VERIFY_DEB_OK: Valid Debian 2.0 archive, all POSIX permissions (0755) and LF endings verified!")


if __name__ == "__main__":
    build_deb()
