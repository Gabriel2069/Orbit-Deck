#!/usr/bin/env python3
"""Select Orbit Desk's update channel on the Mac; run with PhoneBox fully quit."""
import argparse
import datetime
import json
import os
from pathlib import Path
import shutil
import tempfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--config", type=Path, default=Path.home() / "Library/Application Support/PhoneBox/config.json")
args = parser.parse_args()
p = args.config.expanduser()
if not p.is_file() or p.is_symlink():
    parser.error("Expected a regular config.json from the installed PhoneBox")
data = json.loads(p.read_text(encoding="utf-8-sig"))
if not isinstance(data, dict):
    parser.error("Expected a JSON object")
def matching_key(obj, key):
    matches = [k for k in obj if k.lower() == key.lower()]
    if len(matches) > 1:
        parser.error("Ambiguous configuration key: " + key)
    return matches[0] if matches else key
k = matching_key(data, "updates")
updates = data.setdefault(k, {})
if not isinstance(updates, dict):
    parser.error("Expected updates to be an object")
rk, ak = matching_key(updates, "repo"), matching_key(updates, "auto")
if updates.get(rk) == "Gabriel2069/phonebox" and updates.get(ak) is False:
    print("Orbit Desk channel already configured.")
    raise SystemExit(0)
if input("Quit PhoneBox completely. Type ORBIT to switch its update channel: ") != "ORBIT":
    raise SystemExit("No change.")
updates[rk] = "Gabriel2069/phonebox"
# Do not silently install software or restart the Mac agent. The paired phone
# still receives the available update notice and can install on user tap.
updates[ak] = False
os.umask(0o077)
backup = p.with_name(p.name + ".before-orbit-" + datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f"))
with p.open("rb") as src, backup.open("xb") as dst:
    shutil.copyfileobj(src, dst)
fd, name = tempfile.mkstemp(prefix=".orbit-config-", dir=p.parent)
try:
    with os.fdopen(fd, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")
        f.flush()
        os.fsync(f.fileno())
    os.replace(name, p)
finally:
    if os.path.exists(name):
        os.unlink(name)
print("Update channel configured. Backup:", backup)
print("Reopen PhoneBox, then check for updates in Settings > General.")
