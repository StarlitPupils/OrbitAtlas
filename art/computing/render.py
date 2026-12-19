"""Render OrbitAtlas scene backgrounds or the optional 24-second short with OpenGL 4.3."""
import argparse
from pathlib import Path
import subprocess
import time

import imageio_ffmpeg
import moderngl as gl
import numpy as np

ROOT = Path(__file__).resolve().parent
FPS = 24
FRAMES = 24 * FPS
QUAD = """#version 430
void main() {
    vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
    gl_Position = vec4(p*2.-1., 0., 1.);
}
"""


def render(opts):
    context = gl.create_standalone_context(require=430)
    print(context.info['GL_RENDERER'], flush=True)
    w, h = opts.width, opts.width * 9 // 16
    rng = np.random.default_rng(12345)
    volume = context.texture3d((128, 128, 128), 1, rng.bytes(128**3))
    volume.filter = gl.LINEAR, gl.LINEAR
    noise = context.texture((1024, 1024), 4, rng.bytes(4 * 1024**2))
    noise.filter = gl.LINEAR, gl.LINEAR

    def target(level=0, final=False):
        tex = context.texture((w >> level, h >> level), 4, dtype='f1' if final else 'f2')
        tex.repeat_x = tex.repeat_y = False
        return context.framebuffer([tex])

    def program(name, dst, **bind):
        code = (ROOT / (name + '.glsl')).read_text('utf8')
        if name == 'scene':
            parts = ['common', 'cosmos']
            if opts.scene in ('movie', 'computing'):
                parts.append('android')
            else:
                code = (ROOT / (opts.scene + '.glsl')).read_text('utf8')
            if opts.scene == 'computing':
                code = '#define ATLAS_BACKGROUND\n' + code
            code = '\n'.join((ROOT / (a+'.glsl')).read_text('utf8') for a in parts) + '\n' + code
        prog = context.program(vertex_shader=QUAD, fragment_shader=code)
        quad = context.vertex_array(prog, [])
        sources = []
        for name, src in bind.items():
            if name in prog:
                prog[name].value = len(sources)
                sources.append(src if isinstance(src, (gl.Texture3D, gl.Texture)) else src.color_attachments[0])
        if 'res' in prog:
            prog['res'].value = dst.size

        if 'sampleWeight' in prog:
            prog['sampleWeight'].value = 1.0 / opts.samples

        def draw(t, jitter=(0, 0)):
            if 'jitter' in prog:
                prog['jitter'].value = jitter
            if 'phase' in prog:
                prog['phase'].value = t * (2 * np.pi)
            dst.use()
            for unit, tex in enumerate(sources):
                tex.use(unit)
            quad.render(gl.TRIANGLES, vertices=3)
        return draw

    scene = target()
    final = target(final=True)
    passes = [program('scene', scene, volume=volume, noiseTex=noise)]
    layers = dict(src=scene)
    prev = scene
    for index in range(1, 7):
        nxt = target(index)
        passes.append(program('blur', nxt, src=prev))
        layers['glow'+str(index)] = prev = nxt
    passes.append(program('grade', final, noiseTex=noise, **layers))
    cmd = [imageio_ffmpeg.get_ffmpeg_exe(), '-y', '-hide_banner', '-loglevel', 'error',
           '-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', f'{w}x{h}', '-r', str(FPS), '-i', '-']
    if opts.output.endswith('.jpg'):
        cmd += ['-frames:v', '1', '-q:v', '2', '-pix_fmt', 'yuvj444p']
    elif opts.output.endswith('.png'):
        cmd += ['-frames:v', '1', '-pix_fmt', 'rgb24']
    else:
        cmd += ['-an', '-vf', 'scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p',
                '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
                '-c:v', 'libx264', '-preset', opts.preset, '-crf', str(opts.crf),
                '-threads', '12', '-movflags', '+faststart']
    cmd += [opts.output]
    length = 1 if opts.output.endswith(('.png', '.jpg')) else opts.frames
    # Rotated subpixel positions and a 180-degree shutter. Integrate
    # linear light before the optical bloom and the film response.
    pattern = [(0, 0)] if opts.samples == 1 else [
        (-.125, -.375), (.125, .375), (.375, -.125), (-.375, .125)]
    context.blend_func = gl.ONE, gl.ONE
    t0 = time.perf_counter()
    with subprocess.Popen(cmd, stdin=subprocess.PIPE) as out:
        for n in range(length):
            scene.clear()
            context.enable(gl.BLEND)
            for index, jitter in enumerate(pattern):
                shutter = ((index+.5)/len(pattern)-.5)*.5
                passes[0]((n+opts.start+shutter) % FRAMES / FRAMES, jitter)
            context.disable(gl.BLEND)
            for draw in passes[1:]:
                draw((n+opts.start) % FRAMES / FRAMES)
            out.stdin.write(final.read(components=4))
            if n == 0 or (n+1) % 24 == 0:
                print(n+1, '/', length, round(time.perf_counter()-t0, 2), 's', flush=True)
    if out.returncode:
        raise SystemExit(out.returncode)


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('output')
    p.add_argument('--scene', choices=['movie', 'computing', 'mathematics', 'physics'], default='movie')
    p.add_argument('--width', type=int, default=1280)
    p.add_argument('--samples', type=int, choices=[1, 4], default=4)
    p.add_argument('--start', type=int, default=0)
    p.add_argument('--frames', type=int, default=FRAMES)
    p.add_argument('--preset', default='fast')
    p.add_argument('--crf', type=int, default=15)
    render(p.parse_args())
