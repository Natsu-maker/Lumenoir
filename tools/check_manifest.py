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

        # Embedded assemblies: either loose under assemblies/ or stored in an ELF section
        # named "assemblies" inside lib/<abi>/libxamarin-app.so (default on modern .NET Android).
        has_embedded = any(
            n.startswith('assemblies/') or n.endswith('assemblies.blob')
            for n in names
        ) or any(n.endswith('.dll') for n in names)

        for n in names:
            if n.startswith('lib/') and n.endswith('/libxamarin-app.so') and not has_embedded:
                so = z.read(n)
                if so[:4] != b'\x7fELF' or so[4] != 2:
                    continue
                e_shoff = struct.unpack_from('<Q', so, 40)[0]
                e_shentsize = struct.unpack_from('<H', so, 58)[0]
                e_shnum = struct.unpack_from('<H', so, 60)[0]
                e_shstrndx = struct.unpack_from('<H', so, 62)[0]
                if e_shnum == 0 or e_shoff + e_shnum * e_shentsize > len(so):
                    continue
                shstr_off = struct.unpack_from('<Q', so, e_shoff + e_shstrndx * e_shentsize + 24)[0]
                for i in range(e_shnum):
                    b = e_shoff + i * e_shentsize
                    sh_name = struct.unpack_from('<I', so, b)[0]
                    sh_size = struct.unpack_from('<Q', so, b + 32)[0]
                    end = so.index(b'\x00', shstr_off + sh_name)
                    sname = so[shstr_off + sh_name:end].decode('utf-8', errors='replace')
                    print(f"    section {sname}: {sh_size / 1e6:.2f} MB")
                    if 'assembl' in sname.lower() and sh_size > 1024 * 1024:
                        print(f"Assembly store found: {n} section '{sname}' ({sh_size / 1e6:.1f} MB)")
                        has_embedded = True
                        break
                if b'Lumenoir.dll' in so:
                    print(f"  -> 'Lumenoir.dll' string present inside {n}")
                    has_embedded = True

        print(f"APK: {apk_path}")
        for info in z.infolist():
            print(f"  entry {info.filename}: {info.file_size / 1e6:.2f} MB")
        print(f"Entries: {len(names)}, embedded assemblies present: {has_embedded}")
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
