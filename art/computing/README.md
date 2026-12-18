# Stellar Mind · 星海问思

OrbitAtlas builds with the two silent clips and the poster under `src`. The tools in this directory are only needed to change the artwork. The film is an artistic visualization of finding patterns in starlight. The star positions, gravity and scale are illustrative.

## Rendering

Use a Python environment with NumPy, SciPy, ModernGL, glcontext and imageio-ffmpeg, plus an OpenGL 4.3 graphics driver. Run from the repository root. The sample commands write the intermediate files into `dist`.

```powershell
New-Item -ItemType Directory -Force dist | Out-Null
python art/computing/render.py dist/still.png --width 1440 --start 325
python art/computing/render.py dist/stellar-master.mp4 --width 3840
python art/computing/score.py dist/stellar.wav
$ff = python -c "import imageio_ffmpeg as f; print(f.get_ffmpeg_exe())"
& $ff -i dist/stellar-master.mp4 -i dist/stellar.wav -map 0:v:0 -map 1:a:0 -c:v copy -bsf:v h264_metadata=colour_primaries=1:transfer_characteristics=1:matrix_coefficients=1 -c:a aac -ar 48000 -b:a 256k -af volume=-5dB -metadata 'title=OrbitAtlas | 星海问思 · Stellar Mind' -movflags +faststart dist/OrbitAtlas-Stellar-Mind-4K.mp4
```

The fragment shaders build the star field, sculpt the android, animate the two networks and combine four samples per frame in linear light. Six blur levels supply the optical glow. The soundtrack uses synthesized instruments and a stereo reverb tail. All motion closes over 576 frames at 24 fps.

## Desktop assets

Keep both encodes at 24 fps with the same timestamps and keyframes at most two seconds apart. The viewer seeks from the last displayed timestamp on expansion or restore. It uses the smaller clip in headers and cards.

```powershell
& $ff -i dist/stellar-master.mp4 -vf scale=1920:1080:flags=lanczos -colorspace bt709 -color_primaries bt709 -color_trc bt709 -pix_fmt yuv420p -c:v libx264 -crf 19 -preset slow -threads 12 -g 48 -movflags +faststart -an src/observer.mp4
& $ff -i dist/stellar-master.mp4 -vf scale=768:432:flags=lanczos -colorspace bt709 -color_primaries bt709 -color_trc bt709 -pix_fmt yuv420p -c:v libx264 -crf 19 -preset slow -threads 12 -g 48 -movflags +faststart -an src/observer-card.mp4
& $ff -i src/observer.mp4 -frames:v 1 -q:v 2 src/observer.jpg
.\build.ps1
.\test.ps1 -Desktop
```

On a machine with a video decoder, check that the desktop test consumes decoded frames. On a machine without one, verify the poster and the motion switch. For a visual check, open the computing card, enlarge it, watch through one loop and close the enlarged view. The stars should turn into a graph before the corresponding lights appear on the crown.
