# OrbitAtlas subject scenes

The Windows build embeds three JPEG backgrounds. WPF draws the moving lights and traces on a shared 480 × 270 stage. The application requires no Python environment, video player or OpenGL driver. The tools below are only needed to regenerate the artwork.

## Desktop lighting passes

Use a Python environment with NumPy, ModernGL, glcontext and imageio-ffmpeg and an OpenGL 4.3 driver. Run these commands from the repository root.

```powershell
python art/computing/render.py src/computing.jpg --scene computing --width 1600 --start 257
python art/computing/render.py src/mathematics.jpg --scene mathematics --width 1440 --start 153
python art/computing/render.py src/physics.jpg --scene physics --width 1440 --start 286
.\build.ps1
.\test.ps1 -Desktop
```

The computing pass omits both constellation layers so the live network can reveal them in sequence. Keep the projection in mathematics.glsl in sync with Strip in SceneMathematics.cs and check that two turns close the boundary. The orbital radii and inclinations in physics.glsl correspond to the paths in ScenePhysics.cs. The physics scene is illustrative.

Cards share small decodes. Each expanded window loads its own full resolution image. Check both window sizes, animation off, scrolling, minimizing and reopening a scene.

## Optional standalone film

The original Stellar Mind short and its synthesized score can still be rendered separately. The score requires SciPy. The desktop build never consumes the film or soundtrack.

```powershell
New-Item -ItemType Directory -Force dist | Out-Null
python art/computing/render.py dist/still.png --width 1440 --start 325
python art/computing/render.py dist/stellar-master.mp4 --width 3840
python art/computing/score.py dist/stellar.wav
$ff = python -c "import imageio_ffmpeg as f; print(f.get_ffmpeg_exe())"
& $ff -i dist/stellar-master.mp4 -i dist/stellar.wav -map 0:v:0 -map 1:a:0 -c:v copy -bsf:v h264_metadata=colour_primaries=1:transfer_characteristics=1:matrix_coefficients=1 -c:a aac -ar 48000 -b:a 256k -af volume=-5dB -metadata 'title=OrbitAtlas | 星海问思 · Stellar Mind' -movflags +faststart dist/OrbitAtlas-Stellar-Mind-4K.mp4
```

The fragment shaders build the star field, sculpt the android, animate the two networks and combine four samples per frame in linear light. Six blur levels supply the optical glow. The soundtrack uses synthesized instruments and a stereo reverb tail. All motion closes over 576 frames at 24 fps.
