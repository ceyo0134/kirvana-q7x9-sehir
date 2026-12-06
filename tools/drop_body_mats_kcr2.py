"""KCR2 govde parcasindan (part 0) verilen malzemelerin alt-meshlerini siler.
Kullanim: python3 drop_body_mats_kcr2.py dosya.bytes 56 60"""
import struct, sys

def rstr(b, o):
    n = struct.unpack_from('<i', b, o)[0]
    return b[o:o + 4 + n], o + 4 + n

def run(path, drop):
    b = open(path, 'rb').read()
    out = bytearray(b[:4]); o = 4
    nm = struct.unpack_from('<i', b, o)[0]; out += b[o:o + 4]; o += 4
    for i in range(nm):
        s, o = rstr(b, o); out += s; out += b[o:o + 40]; o += 40
        s, o = rstr(b, o); out += s
    npart = struct.unpack_from('<i', b, o)[0]; out += b[o:o + 4]; o += 4
    for p in range(npart):
        s, o = rstr(b, o); out += s; out += b[o:o + 12]; o += 12
        ns = struct.unpack_from('<i', b, o)[0]; o += 4
        keep = []
        for _ in range(ns):
            st = o
            mi, nv = struct.unpack_from('<2i', b, o); o += 8 + nv * 32
            ni = struct.unpack_from('<i', b, o)[0]; o += 4 + ni * 4
            if p == 0 and mi in drop: print('silindi: malzeme', mi, ni // 3, 'ucgen'); continue
            keep.append(b[st:o])
        out += struct.pack('<i', len(keep))
        for k in keep: out += k
    open(path, 'wb').write(bytes(out))

if __name__ == '__main__':
    run(sys.argv[1], set(int(x) for x in sys.argv[2:]))
