"""Build a release player in a disposable copy, leaving the source project untouched."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

from distribution import inspect_pe

EDITOR_SOURCE = r'''
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class IsolatedPlayer
{
    public static void Build()
    {
        if (!Application.isBatchMode || !File.Exists("CubeRiftBuild.scratch"))
            throw new InvalidOperationException("Run the isolated build driver.");
        var exe = Environment.GetEnvironmentVariable("CUBERIFT_PLAYER");
        if (string.IsNullOrEmpty(exe)) throw new ArgumentException("Missing player path");
        var target = exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? BuildTarget.StandaloneWindows64 : BuildTarget.StandaloneOSX;
        if (EditorUserBuildSettings.activeBuildTarget != target)
            throw new InvalidOperationException("Wrong platform or missing Unity build module.");
        if (target == BuildTarget.StandaloneWindows64)
        {
            UnityEditor.WindowsStandalone.UserBuildSettings.architecture = OSArchitecture.x64;
            if (UnityEditor.WindowsStandalone.UserBuildSettings.architecture != OSArchitecture.x64)
                throw new InvalidOperationException("Expected Windows x64");
        }
        var version = Environment.GetEnvironmentVariable("CUBERIFT_VERSION");
        if (!string.IsNullOrEmpty(version)) PlayerSettings.bundleVersion = version;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0 || !scenes.All(File.Exists))
            throw new InvalidOperationException("Check the enabled scenes.");
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes, locationPathName = exe, target = target, options = BuildOptions.None
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Player build failed ({result.summary.totalErrors} errors)");
        Debug.Log($"CubeRift {PlayerSettings.bundleVersion} {target} release player built");
    }
}
#endif
'''


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--unity", type=Path, required=True)
    parser.add_argument("--platform", required=True, choices=["win-x64", "osx-arm64"])
    parser.add_argument("--version", default="", help="Override the version only in this build")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    output, project, unity = (p.resolve() for p in (args.output, args.project, args.unity))
    if not (project/"Assets/Scenes/Main.unity").is_file() or not unity.is_file():
        parser.error("Expected the CubeRift project and a Unity editor executable.")
    if args.version and not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", args.version):
        parser.error("Expected a numeric version such as 0.16.0.")
    if any(output.is_relative_to(project/x) for x in ["Assets", "Packages", "ProjectSettings", "Library"]):
        parser.error("Choose a destination outside Unity inputs.")
    mac = args.platform == "osx-arm64"
    output.mkdir(parents=True, exist_ok=False)
    exe = output/"Player"/("CubeRift.app" if mac else "CubeRift.exe")
    exe.parent.mkdir()
    with tempfile.TemporaryDirectory(dir=output, prefix="work-") as temp:
        scratch = Path(temp)
        for directory in ("Assets", "Packages", "ProjectSettings", "Library/PackageCache", "Library/ShaderCache"):
            source = project/directory
            if source.is_dir():
                ignore = None
                if directory == "Assets":
                    ignore = shutil.ignore_patterns("QA", "QA.meta", "QaBuild.cs*", "AssemblyInfo.cs*")
                shutil.copytree(source, scratch/directory, copy_function=shutil.copyfile, ignore=ignore)
        (scratch/"CubeRiftBuild.scratch").touch()
        (scratch/"Assets/Editor/IsolatedPlayer.cs").write_text(EDITOR_SOURCE, encoding="utf-8")
        env = dict(os.environ, CUBERIFT_PLAYER=str(exe), CUBERIFT_VERSION=args.version)
        log = output/"unity.log"
        print("Building", args.platform, log, flush=True)
        subprocess.run([unity, "-batchmode", "-quit", "-projectPath", scratch, "-logFile", log,
                        "-buildTarget", "OSXUniversal" if mac else "Win64", "-executeMethod", "IsolatedPlayer.Build"],
                       cwd=scratch, env=env, check=True)
    if mac:
        subprocess.run(["lipo", "-verify_arch", "arm64", exe/"Contents/MacOS/CubeRift"], check=True)
        subprocess.run(["codesign", "--verify", "--strict", "--deep", exe], check=True)
    else:
        for name in ("CubeRift.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe"):
            inspect_pe(exe.parent/name)
    print("Release player ready", exe)


if __name__ == "__main__":
    main()
