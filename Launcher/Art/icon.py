"""Original pixel-art application icon. No external font or raster source required."""
from pathlib import Path
from struct import pack
from zlib import compress, crc32

here = Path(__file__).parent
rows = [
    "................",
    "......wwww......",
    "....wwbbbbww....",
    "..wwbbbbbbbbww..",
    ".wbbbbbwwbbbbbw.",
    ".nwwbbwwwwbbwwd.",
    ".nnnwwwwwwwwddd.",
    ".nnnntwwwwgdddd.",
    ".nnnnttwwggdddd.",
    ".nnnnttwwggdddd.",
    ".nnnnttwwggdddd.",
    ".dnnnttwwggdddd.",
    "..ddnttwwggddd..",
    "....ddtwwgdd....",
    "......dddd......",
    "................",
]
colors = dict(w="F4FBFF",b="7BDCD5",n="246C8E",d="17405E",t="5CE4CD",g="FFBF57",x="101C32", y="0A1426")
def pixel(x, y, tile):
    if not tile:
        color = rows[y][x]
    else:
        dx, dy = max(0, abs(x - 9.5) - 5.5), max(0, abs(y - 9.5) - 5.5)
        if dx*dx + dy*dy > 16:
            return bytes(4)
        color = rows[y-2][x-2] if 2 <= x < 18 and 2 <= y < 18 else "."
        if color == ".": color = "x" if y < 11 else "y"
    return bytes.fromhex(colors[color] + "ff") if color != "." else bytes(4)
def chunk(tag, data):
    return pack(">I",len(data))+tag+data+pack(">I",crc32(tag+data))
def png(n, tile=True):
    size = 20 if tile else 16
    data = b"".join(b"\0" + b"".join(pixel(x*size//n,y*size//n,tile) for x in range(n)) for y in range(n))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR",pack(">IIBBBBB",n,n,8,6,0,0,0)) +
            chunk(b"IDAT",compress(data,9)) + chunk(b"IEND",b""))
def write_ico():
    widths = [16,32,48,64,128,256]
    head = pack("<HHH",0,1,len(widths))
    payload = b""
    for n in widths:
        data=png(n)
        head += pack("<BBBBHHII",n%256,n%256,0,0,1,32,len(data),6+16*len(widths)+len(payload))
        payload += data
    (here/"Rift.ico").write_bytes(head+payload)
def write_icns():
    chunks=b""
    for tag,n in zip([b"icp4",b"icp5",b"icp6",b"ic07",b"ic08",b"ic09",b"ic10"],[16,32,64,128,256,512,1024]):
        data=png(n)
        chunks += tag+pack(">I",len(data)+8)+data
    (here/"Rift.icns").write_bytes(b"icns"+pack(">I",len(chunks)+8)+chunks)
if __name__ == "__main__":
    write_ico()
    write_icns()
    (here.parent/"Client/Art/Cube.png").write_bytes(png(64,False))
    (here.parent/"Client/Art/Icon.png").write_bytes(png(128))
