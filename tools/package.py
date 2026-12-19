"""Build a fresh Workshop staging tree from reviewed rows, our own DLL, and localized map PNGs only."""
import json
from hashlib import sha256
from pathlib import Path

import dnfile

from extract import LEDGER, LOCK, data_parser, protect_input, read
from validate import LOCAL_MAP_NAMES, check_local_maps, check_tree, local_map_dir, png_size, validate


def payload(rows):
    return [{k: row[k] for k in ("source_sha256", "context", "ko")}
            for row in sorted(rows, key=lambda x: (x["context"], x["source_sha256"]))]


def plugin_bytes(path):
    if path.is_symlink() or path.name != "XianJie.Korean.dll":
        raise ValueError("Unexpected plugin path")
    data = path.read_bytes()
    pe = dnfile.dnPE(data=data, clr_lazy_load=True)
    try:
        if not pe.net or str(pe.net.mdtables.Assembly.rows[0].Name) != "XianJie.Korean":
            raise ValueError("Not the add-on assembly")
        if pe.net.mdtables.ManifestResource or not any(
                str(t.TypeName) == "Plugin" and str(t.TypeNamespace) == "XianJie.Korean"
                for t in pe.net.mdtables.TypeDef.rows):
            raise ValueError("Unexpected assembly or bundled resource")
    finally:
        pe.close()
    return data


def build(out, dll, catalog, templates):
    binary = plugin_bytes(dll)
    if out.exists() or out.is_symlink():
        raise FileExistsError("Choose an unused output folder")
    check_local_maps()
    plugin = "plugins/XianJie.Korean"
    contents = {plugin + ".dll": binary}
    for name, body in [("catalog.ko", payload(catalog)), ("templates.ko", payload(templates)),
                       ("compatibility", read(LOCK))]:
        contents[f"{plugin}/{name}.json"] = (json.dumps(body, ensure_ascii=False, sort_keys=True,
                                                          separators=(",", ":")) + "\n").encode()
    maps = local_map_dir()
    for name in LOCAL_MAP_NAMES:
        data = (maps / name).read_bytes()
        png_size(data, name)
        contents[f"{plugin}/assets/local-maps/{name}"] = data
    out.mkdir(parents=True)
    (out / plugin).mkdir(parents=True)
    for rel, value in contents.items():
        target = out / rel
        target.parent.mkdir(parents=True, exist_ok=True)
        with target.open("xb") as stream:
            stream.write(value)
    check_tree(out)
    for rel, value in contents.items():
        if (out / rel).read_bytes() != value:
            raise ValueError("Package changed after write")
    return {rel: sha256(v).hexdigest() for rel, v in contents.items()}


if __name__ == "__main__":
    parser = data_parser()
    parser.add_argument("--dll", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    protect_input(args.data, args.out)
    catalog, templates = validate(read(LEDGER), data=args.data)
    print(json.dumps(build(args.out, args.dll, catalog, templates), indent=2))
