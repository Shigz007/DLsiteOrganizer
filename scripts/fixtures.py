"""Generate small test archives outside the source tree. Never launch the samples."""
import binascii
import hashlib
import pathlib
import shutil
import subprocess
import sys
import urllib.request

base = pathlib.Path(__file__).resolve().parents[1]
out = pathlib.Path(sys.argv[1]).resolve()
stub = "https://raw.githubusercontent.com/libarchive/libarchive/851d9a8bd30ad8a73bfb52529e4206f5d0c47371/libarchive/test/"
files = {
    "test_read_format_rar5_stored": ("normal.rar", "EC73BA623A8E8EEE4909DCDF45F0526FF9ADC1D856D054CE742E6C1BA1FB5FA8"),
    "test_read_format_rar": ("sample.rar", "D1E75B4120995BCE82FC4E72EBF8B80D18EA69FA34AC62DE383B8393F92AFA09"),
}
for i, sha in enumerate([
    "27A0510A1EFC95BC2C407326C5AF8615314FC37C5A4C39041693BC200A1B0180",
    "CEE2FDD30AB1302E607289303F24FBE4A9362E5B87AF0A63EE52D9F5EE3DEC52",
    "CCB5FD25A87790B3BEB2722D11A4A69D13684002B31F87E8A0CDBF78E33C83DD",
], 1):
    files[f"test_rar_multivolume_single_file.part{i}"] = (f"RJ01499436.part{i}." + ("exe" if i == 1 else "rar"), sha)

for src, (name, digest) in files.items():
    with urllib.request.urlopen(stub + src + ".rar.uu", timeout=40) as response:
        raw = response.read()
    if hashlib.sha256(raw).hexdigest().upper() != digest:
        raise ValueError(src)
    data = b"".join(binascii.a2b_uu(line) for line in raw.splitlines()[1:] if line != b"end")
    if name.endswith(".exe"):
        data = b"MZ" + bytes(1022) + data
    (out / name).write_bytes(data)

(out / "engine").mkdir()
shutil.copy(base / "engine/License.txt", out / "engine")
for name, options in [
    ("test.zip", []), ("split.zip", ["-v1k"]), ("part.7z", ["-v1k", "-p123"]),
    ("RJ01760920.7z", ["-v2k"]), ("pw.7z", ["-pabc", "-mhe=on"]),
]:
    subprocess.run([str(base / "engine/7z.exe"), "a", *options, name, "engine/License.txt"],
                   cwd=out, check=True, stdout=subprocess.DEVNULL)
shutil.copy(out / "split.zip.001", out / "missing.zip.001")
