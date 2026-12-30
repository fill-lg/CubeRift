"""Architecture checks used before packaging Windows binaries."""
import struct


def inspect_pe(path):
    with path.open("rb") as file:
        if file.read(2) != b"MZ": raise ValueError(f"Not a PE binary: {path}")
        file.seek(0x3c)
        offset=struct.unpack("<I",file.read(4))[0]
        file.seek(offset)
        if file.read(4) != b"PE\0\0": raise ValueError(f"Missing PE header: {path}")
        machine=struct.unpack("<H",file.read(2))[0]
        if machine!=0x8664:
            raise ValueError(f"{path.name} must be Windows x64 (0x8664), got 0x{machine:04x}")
        file.seek(offset+24)
        if struct.unpack("<H",file.read(2))[0] != 0x20b: raise ValueError(f"Expected PE32+: {path}")
    print("PE32+ x64",path.name,flush=True)
