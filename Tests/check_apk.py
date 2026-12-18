"""Check the built Quest package without changing a headset."""
from pathlib import Path
import io, re, subprocess, zipfile, os

root = Path(__file__).resolve().parents[1]
apk = root / 'Builds/Starling.apk'
android = Path(os.environ.get('UNITY_ANDROID', '/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer'))
tools = android / 'SDK/build-tools/36.0.0'
subprocess.run([android/'OpenJDK/bin/java','-jar',tools/'lib/apksigner.jar','verify',apk],check=True)
manifest = subprocess.check_output([tools/'aapt','dump','xmltree',apk,'AndroidManifest.xml'], text=True)
assert 'com.skyborne.starling' in manifest
assert 'android.permission.INTERNET' in manifest
assert 'com.oculus.permission.HAND_TRACKING' in manifest
assert 'oculus.software.handtracking' in manifest
block = next(s for s in manifest.split('E: ') if 'oculus.software.handtracking' in s)
assert re.search(r'android:required.*0xffffffff',block),block
assert 'EYE_TRACKING' not in manifest and 'eye_tracking' not in manifest
assert 'android.hardware.vr.headtracking' in manifest
assert '0.20.0' in manifest
assert all(perm not in manifest for perm in ('RECORD_AUDIO','FACE_TRACKING','BODY_TRACKING','android.permission.CAMERA'))
with zipfile.ZipFile(apk) as archive:
    badging=subprocess.check_output([tools/'aapt','dump','badging',apk],text=True)
    launcher=re.search(r"launchable-activity: name='([^']+)'",badging).group(1)
    cls=('L'+launcher.replace('.','/')+';').encode()
    assert any(cls in archive.read(n) for n in archive.namelist() if re.fullmatch(r'classes[0-9]*[.]dex',n)),launcher
    assert b'Horizons' in archive.read('assets/Credits.txt')
    for item in (b"PIA06252",b"PIA11113",b"Schenk",b"DE441",b"HYG v4.0",b"CC BY-SA 4.0"):
        assert item in archive.read("assets/Credits.txt")
    assert b'PIA18435' in archive.read('assets/Credits.txt')
    assert 'com.unity3d.player.UnityPlayerActivity'==launcher
    assert 'lib/arm64-v8a/libovravatar2.so' in archive.namelist()
    assert 'assets/Oculus/OvrAvatar2Assets.zip' in archive.namelist()
    for suffix in ('','_Light'):
        name='assets/SampleAssets/PresetAvatars_Quest'+suffix+'.zip'
        with zipfile.ZipFile(io.BytesIO(archive.read(name))) as presets:
            assert presets.testzip() is None
            assert sorted(presets.namelist())==[f'{i}_quest{suffix.lower()}.glb' for i in (0,1)]
    assert 'lib/arm64-v8a/libunity.so' in archive.namelist()
    assert any('openxr' in s.lower() and s.endswith('.so') for s in archive.namelist())
print("PASS | Signed ARM64 Starling, OpenXR, network enabled, head and hand tracking required, two Meta presets, no face, body, eye, microphone or camera permissions")
