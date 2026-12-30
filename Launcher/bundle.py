"""Build local, offline Cube Rift distribution and signed update feeds. No upload step."""
from pathlib import Path
import argparse
import os
import plistlib
import shutil
import subprocess
import sys
import tempfile
import zipfile

from distribution import inspect_pe

BASE=Path(__file__).resolve().parent
PACK=BASE/"Pack/bin/Release/net10.0/RiftPack.dll"

def run(*cmd):
    subprocess.run([str(s) for s in cmd],check=True,cwd=BASE)

def sign(bundle):
    run("codesign","--force","--sign","-","--timestamp=none",bundle)
    run("codesign","--verify","--strict",bundle)

def app(root,name,binary,version,revision,agent=False):
    bundle=root/(name+".app")
    contents=bundle/"Contents"
    resources=contents/"Resources"
    resources.mkdir(parents=True)
    shutil.copyfile(BASE/"Art/Rift.icns",resources/"Rift.icns")
    props=dict(CFBundleName=name,CFBundleDisplayName=name,CFBundleExecutable=binary,
               CFBundleIdentifier="game.cuberift.launcher."+("boot" if agent else "client"),
               CFBundleIconFile="Rift.icns",CFBundleInfoDictionaryVersion="6.0",
               CFBundleShortVersionString=version,CFBundleVersion=str(revision),CFBundlePackageType="APPL",
               NSHighResolutionCapable=True,LSUIElement=agent,
               NSPrincipalClass="NSApplication",CFBundleDevelopmentRegion="ru")
    (contents/"Info.plist").write_bytes(plistlib.dumps(props))
    return bundle,contents/"MacOS",resources

def prepare(options,temp):
    rid=options.platform
    mac=rid=="osx-arm64"
    output=options.output
    keys=options.keys
    pub=keys/"release.pub"
    private=keys/"release.pem"
    if not (pub.is_file() and private.is_file()): raise SystemExit("Supply an existing key pair in --keys.")
    if mac and sys.platform!="darwin": raise SystemExit("Build and sign the macOS bundle on macOS.")
    if output.exists(): raise SystemExit("Choose a fresh output directory.")
    if not (options.game/("CubeRift.app/Contents/MacOS/CubeRift" if mac else "CubeRift.exe")).is_file():
        raise SystemExit("The game path must be the directory containing CubeRift.app or CubeRift.exe.")
    if not mac:
        for name in ("CubeRift.exe","UnityPlayer.dll","UnityCrashHandler64.exe"):
            inspect_pe(options.game/name)
    if output.is_relative_to(options.game): raise SystemExit("Keep the distribution separate from the game build.")
    restore=["--locked-mode"]
    if options.offline:
        restore+=["--source",Path(os.environ["NUGET_PACKAGES"]).resolve()]
    build_args=["--no-restore","-c","Release","-p:UseSharedCompilation=false",f"-p:RiftKeyFile={pub}"]
    for project in ("Pack","Client","Boot"):
        run("dotnet","restore",project,*restore,*([] if project=="Pack" else ["-p:SelfContained=true"]))
        if project=="Pack":
            run("dotnet","build",project,*build_args)
        else:
            run("dotnet","publish",project,*build_args,"--self-contained","true","-r",rid,"-o",temp/project)
    feed=temp/"Packages"
    drop=temp/"Distribution"
    drop.mkdir()
    if mac:
        product,boot,resources=app(drop,"CubeRift Launcher","CubeRiftLauncher",
            options.client_version,options.client_revision,True)
        shutil.copytree(temp/"Boot",boot)
    else:
        product=drop/"CubeRift Launcher"
        shutil.copytree(temp/"Boot",product)
        resources=product/"Resources"
    client=resources/"Default"/"app"
    if mac:
        ui,ui_libs,_=app(client,"Cube Rift","RiftClient",options.client_version,options.client_revision)
        shutil.copytree(temp/"Client",ui_libs)
        for lib in sorted(ui_libs.glob("*.dylib")):
            check=subprocess.run(["codesign","--verify","--strict",lib],capture_output=True)
            if check.returncode: sign(lib)
        sign(ui)
    else:
        shutil.copytree(temp/"Client",client)
    for target,source,v,r,build,notes in [
        ("game",options.game,options.game_version,options.game_revision,options.game_build,"game"),
        ("launcher",client,options.client_version,options.client_revision,options.client_build,"client")]:
        run("dotnet",PACK,"pack",target,rid,v,r,build,source,feed,private,BASE/"notes"/(notes+".txt"))
        run("dotnet",PACK,"check",target,rid,feed,pub)
    shutil.copyfile(feed/f"launcher-{rid}.rift",client.parent/"receipt.rift")
    embedded=resources/"Packages"
    embedded.mkdir()
    for f in feed.glob("game-*"):
        shutil.copyfile(f,embedded/f.name)
    if mac:
        sign(product)
        run("codesign","--verify","--deep","--strict",product)
    else:
        with zipfile.ZipFile(drop/"CubeRift-Launcher-Windows-x64.zip","x",zipfile.ZIP_DEFLATED,
                             compresslevel=6) as archive:
            for file in sorted(product.rglob("*")):
                if file.is_file():
                    archive.write(file,file.relative_to(drop).as_posix())
        with zipfile.ZipFile(drop/"CubeRift-Launcher-Windows-x64.zip") as archive:
            assert archive.testzip() is None
            assert "CubeRift Launcher/CubeRiftLauncher.exe" in archive.namelist()
    # Do not overlay a previous release. Public and private keys are never written here.
    output.mkdir(parents=True,exist_ok=False)
    for item in list(drop.iterdir())+[feed]:
        shutil.move(item,str(output/item.name))
    print("Local distribution",output)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--platform",required=True,choices=["osx-arm64","win-x64"])
    for name in ("game","keys","output"): parser.add_argument("--"+name,required=True,type=lambda p:Path(p).resolve())
    for name in ("game","client"):
        parser.add_argument("--"+name+"-version",required=True)
        parser.add_argument("--"+name+"-revision",type=int,required=True)
        parser.add_argument("--"+name+"-build",required=True)
    parser.add_argument("--offline",action="store_true",help="Restore only from the NUGET_PACKAGES cache")
    options=parser.parse_args()
    options.output.parent.mkdir(exist_ok=True,parents=True)
    with tempfile.TemporaryDirectory(dir=options.output.parent,prefix=".pack-") as temp:
        prepare(options,Path(temp))

if __name__=="__main__":
    main()
