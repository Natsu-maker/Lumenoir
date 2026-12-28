#!/usr/bin/env python3
"""Sanity-check an Android APK: launcher activity declared and C# assemblies embedded.

Usage: python3 tools/check_manifest.py path/to/app.apk
"""
import struct
import sys
import zipfile


def read_axml(data):
    def u16(o):
        return struct.unpack_from('<H', data, o)[0]

    def u32(o):
        return struct.unpack_from('<I', data, o)[0]

    pos = 8
    strings = []
    out = []
    while pos < len(data):
        ctype = u16(pos)
        hsize = u16(pos + 2)
        csize = u32(pos + 4)
        if csize <= 0:
            break
        if ctype == 0x0001:  # string pool
            str_count = u32(pos + 8)
            flags = u32(pos + 16)
            str_start = u32(pos + 20)
            is_utf8 = (flags & 0x100) != 0
            offsets_base = pos + hsize
            pool_base = pos + str_start
            for i in range(str_count):
                off = pool_base + u32(offsets_base + i * 4)
                if is_utf8:
                    b = data[off]
                    off += 2 if (b & 0x80) else 1
                    b = data[off]
                    if b & 0x80:
                        byte_len = ((b & 0x7f) << 8) | data[off + 1]
                        off += 2
                    else:
                        byte_len = b
                        off += 1
                    s = data[off:off + byte_len].decode('utf-8', errors='replace')
                else:
                    ln = u16(off)
                    if ln & 0x8000:
                        ln = ((ln & 0x7fff) << 16) | u16(off + 2)
                        off += 4
                    else:
                        off += 2
                    s = data[off:off + ln * 2].decode('utf-16-le', errors='replace')
                strings.append(s)
        elif ctype == 0x0102:  # start element
            name = strings[u32(pos + 20)]
            attr_start = u16(pos + 24)
            attr_count = u16(pos + 28)
            attrs = {}
            abase = pos + 16 + attr_start
            for i in range(attr_count):
                a = abase + i * 20
                aname = strings[u32(a + 4)]
                raw = u32(a + 8)
                dtype = data[a + 15]
                dval = u32(a + 16)
                if raw != 0xFFFFFFFF:
                    val = strings[raw]
                elif dtype == 0x12:
                    val = str(dval != 0)
                else:
                    val = str(dval)
                attrs[aname] = val
            out.append((name, attrs))
        elif ctype == 0x0103:  # end element
            name = strings[u32(pos + 20)]
            out.append(('/' + name, {}))
        pos += csize
    return out


def check(apk_path):
    errors = []
    with zipfile.ZipFile(apk_path) as z:
        names = z.namelist()
        events = read_axml(z.read('AndroidManifest.xml'))

        print(f"APK: {apk_path} ({len(names)} entries)")

        # Embedded assemblies: loose under assemblies/, OR packed in a dedicated
        # lib/<abi>/libassembly-store.so (modern .NET Android default), OR ELF section in libxamarin-app.so.
        has_embedded = any(
            n.startswith('assemblies/') or n.endswith('assemblies.blob')
            for n in names
        ) or any(n.endswith('.dll') for n in names)

        store_names = [n for n in names if n.endswith('/libassembly-store.so')]
        app_so_names = [n for n in names if n.endswith('/libxamarin-app.so')]

        if not has_embedded and store_names:
            so = z.read(store_names[0])
            print(f"  Found {store_names[0]} ({so.__len__() / 1e6:.2f} MB)")
            if b'Lumenoir.dll' in so:
                has_embedded = True
                print("  Contains Lumenoir.dll in assembly store.")
            else:
                errors.append("libassembly-store.so present but Lumenoir.dll not found inside it.")

        print(f"Embedded assemblies present: {has_embedded}")
        if not has_embedded:
            errors.append("No embedded .NET assemblies in APK (built as FastDev-only build).")

        launcher_found = False
        cur_act = None
        cur_main = False
        cur_cat = False
        for name, attrs in events:
            if name == 'activity':
                cur_act = attrs.get('name')
                cur_exp = attrs.get('exported')
                cur_main = False
                cur_cat = False
            elif name == '/activity':
                if cur_act and cur_main and cur_cat:
                    print(f"Launcher activity: {cur_act} (exported={cur_exp})")
                    if cur_exp != 'True':
                        errors.append(f"Launcher activity {cur_act} is not exported=true")
                    launcher_found = True
                cur_act = None
            elif name == 'action' and cur_act:
                if attrs.get('name') == 'android.intent.action.MAIN':
                    cur_main = True
            elif name == 'category' and cur_act:
                if attrs.get('name') == 'android.intent.category.LAUNCHER':
                    cur_cat = True
        if not launcher_found:
            errors.append("No MAIN/LAUNCHER activity found in AndroidManifest.xml")

    if errors:
        print("APK CHECK FAILED:")
        for e in errors:
            print(" -", e)
        sys.exit(1)
    print("APK check PASSED.")


if __name__ == '__main__':
    check(sys.argv[1])
