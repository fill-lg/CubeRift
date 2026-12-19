"""Two short launches with a single disposable version 1 profile. Pass a player executable."""
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile


def run(player, root, name, sequence):
    log = root / (name + ".log")
    steps = "wait 1; " + sequence + "; quit"
    subprocess.run([player, "-screen-fullscreen", "0", "-screen-width", "1152", "-screen-height", "648",
                    "-runSeed", "15122026", "-qaOut", str(root), "-logFile", str(log),
                    "-qaTrack", "Player,CM_Gameplay,SettingsPanel", "-qaSteps", steps],
                   timeout=45, stdout=subprocess.DEVNULL, check=True)
    text = log.read_text()
    assert "QA DONE" in text and "errors_logged=0" in text, log
    assert text.count("QA AUDIO listener_volume=0") == 2, log
    assert not any(e in text for e in ("QA ERROR", "QA TIMEOUT", "Exception:", "Shader error")), log
    return text, (root / "tel.log").read_text()


def main(player):
    root = Path(tempfile.mkdtemp(prefix="rift-controls-"))
    print(root, flush=True)
    settings = root / "settings.json"
    settings.write_text(json.dumps(dict(Version=1, Language="ru", MusicVolume=.19, Fullscreen=False)))
    first, _ = run(player, root, "change",
        "click @TitleSettingsButton; key Enter; key R; click @SfxSlider; click @SensitivitySlider; "
        "click @MuteAudioToggle; click @InvertYToggle; click @ShowFpsToggle; click @DamageNumbersToggle; "
        "click @ReducedFlashesToggle; click @CameraShakeToggle; click @LanguageButton; "
        "click @KeyboardButton; click @BindDodge; key R; key E; key E; click @BindForward; key I; "
        "click @BindDrink; key F9; key Escape; key Escape; key Escape; wait .25; shot saved; tel")
    assert "LEVEL START:" not in first and "SETTINGS CORRUPT" not in first, root
    chosen = json.loads(settings.read_text())
    assert chosen["MuteAudio"] and chosen["ShowFps"] and chosen["InvertY"] and chosen["HideDamageNumbers"], root
    assert chosen["ReducedFlashes"] and not chosen["CameraShake"] and chosen["Language"] == "en", root
    assert abs(chosen["MusicVolume"]-.19) < .001 and abs(chosen["SfxVolume"]-.50) < .01, root
    assert abs(chosen["CameraSensitivity"]-1.625) < .01 and len(set(chosen["Bindings"])) == 17, root
    second, telemetry = run(player, root, "reopen",
        "key Enter; wait .32; tel; look 0 60 .3; wait .15; tel; hold I .45; tel; key Q; key Space; wait 1; "
        "key E; tel; key Escape; wait .2; click @PauseSettingsButton; key R; shot kept; "
        "key F9; click @RestoreDefaultsButton; click @RestoreDefaultsButton; wait .2; tel; "
        "click @KeyboardButton; shot preserved; click @ResetKeysButton; click @ResetKeysButton; "
        "click @KeysBackButton; click @BackButton; wait .25; shot paused; key Escape; wait .3; tel")
    assert second.count("LEVEL START:") == 1 and "AUDIO STATE: Paused" in second, root
    assert "HERO SECONDARY CAST: class=Warrior" in second, root
    assert "sensitivity=1.63 invert_y=1" in telemetry and "sensitivity=1.00 invert_y=0" in telemetry, root
    assert max(map(float, re.findall(r"camera_pitch=([\d.]+)", telemetry))) > 25, root
    assert max(map(float, re.findall(r"\bdodge=([\d.]+)", telemetry))) > .50, root
    assert any(float(z)<5 for z in re.findall(r"who=Player .*? z=(-?[\d.]+)",telemetry)), root
    reset = json.loads(settings.read_text())
    assert reset["Language"] == "en" and not any(reset[k] for k in ("MuteAudio", "ShowFps", "InvertY", "HideDamageNumbers")), root
    assert chosen["Bindings"][4:6] == reset["Bindings"][5:3:-1], root
    assert chosen["Bindings"][0] != reset["Bindings"][0] and chosen["Bindings"][7] == reset["Bindings"][7], root
    print("PASS  keyboard swap, cancel, camera, resume, language and isolated settings",flush=True)


if __name__ == "__main__":
    main(sys.argv[1])
