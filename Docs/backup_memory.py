"""Backs up everything the memory optimisation will touch into Backups/memory/ (outside Assets/)."""
import os, shutil, zipfile

ROOT = os.getcwd()
OUT = os.path.join('Backups', 'memory')
os.makedirs(os.path.join(OUT, 'code'), exist_ok=True)

meta_dirs = [
    'Assets/Project Files/Game/Audio',
    'Assets/Project Files/Game/Images',
    'Assets/Project Files/Game/Models',
    'Assets/Project Files/Game/Textures',
    'Assets/sfx',
]
zip_path = os.path.join(OUT, 'import-settings-before.zip')
n = 0
with zipfile.ZipFile(zip_path, 'w', zipfile.ZIP_DEFLATED) as z:
    for d in meta_dirs:
        for dp, _, files in os.walk(d):
            for f in files:
                if f.endswith('.meta'):
                    z.write(os.path.join(dp, f)); n += 1
print('zipped', n, '.meta files ->', zip_path)

files = [
    'Assets/Project Files/Game/Images/New Render Texture.renderTexture',
    'Assets/Project Files/Game/Images/New Render Texture.renderTexture.meta',
    'Assets/Project Files/Game/Scripts/UI/UIMainMenu.cs',
    'Assets/VolumeText.cs',
    'Assets/TransformController2.cs',
    'Assets/Project Files/Game/Scripts/Ground/ResourceGivingPointBehavior.cs',
    'Assets/Project Files/Game/Scripts/Ground/ResourceTakingPointBehavior.cs',
    'Assets/Project Files/Game/Scripts/Controllers/GameController.cs',
    'ProjectSettings/QualitySettings.asset',
]
for f in files:
    dest = os.path.join(OUT, 'code', os.path.basename(f))
    shutil.copy2(f, dest)
    print('copied', f)

# the three unreferenced files that will be deleted
for f in ['Assets/Project Files/Game/Images/bg.mp4', 'Assets/Project Files/Game/Images/mainmenu.mp4',
          'Assets/Project Files/Game/Audio/Music/survival-island-theme.wav']:
    for ext in ('', '.meta'):
        shutil.copy2(f + ext, os.path.join(OUT, os.path.basename(f) + ext))
        print('copied', f + ext)
