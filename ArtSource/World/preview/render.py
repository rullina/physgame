"""Draw the exported FBX files with the same lighting maths as Meadow/WorldKit, without Unity.

This is a stand-in for looking at the models, not proof of how a Unity scene will look or run.
Layout coordinates are x right, y forward, z up.
"""

import math
from pathlib import Path

import bpy
import moderngl
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets" / "Art" / "World" / "Models"
DETAIL = ROOT / "Assets" / "Art" / "World" / "Textures" / "WorldDetail.png"
# The meadow scene's sun, turned to face this scene: from the right, a little behind the camera.
SUN = np.array((1.15, -0.45, 1.0))
SUN = SUN / np.linalg.norm(SUN)

VERTEX = """
#version 430
in vec3 p; in vec3 n; in vec3 c; in vec2 uv; in vec2 s;
uniform mat4 model, view;
out vec3 w, wn, col; out vec2 tex, surf;
void main() {
  w = (model * vec4(p, 1)).xyz; wn = mat3(model) * n; col = c; tex = uv; surf = s;
  gl_Position = view * vec4(w, 1);
}
"""

FRAGMENT = """
#version 430
in vec3 w, wn, col; in vec2 tex, surf;
uniform sampler2D detail_map; uniform sampler2DShadow shadow_map;
uniform mat4 light; uniform vec3 eye, sun; uniform float bump;
out vec4 frag;
float shadow(vec3 at, vec3 n) {
  vec4 q = light * vec4(at + n * 0.035, 1); vec3 s = q.xyz / q.w * 0.5 + 0.5;
  if (any(lessThan(s.xy, vec2(0))) || any(greaterThan(s.xy, vec2(1)))) return 1.0;
  float lit = 0.0, texel = 1.0 / float(textureSize(shadow_map, 0).x);
  for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++)
    lit += texture(shadow_map, vec3(s.xy + vec2(x, y) * texel, s.z - 0.0007));
  return mix(0.05, 1.0, lit / 25.0);
}
void main() {
  vec3 ray = w - eye; float d = length(ray); ray /= max(0.001, d);
  vec3 n = normalize(wn);
  int channel = int(round(surf.x));
  vec4 m = texture(detail_map, tex);
  float detail = channel == 0 ? m.r : channel == 1 ? m.g : channel == 2 ? m.b : m.a;
  float h = (detail - 0.5) * surf.y * bump;
  vec3 px = dFdx(w), py = dFdy(w);
  vec3 r1 = cross(py, n), r2 = cross(n, px);
  float det = dot(px, r1);
  vec3 grad = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2);
  n = normalize(abs(det) * n - grad + n * 1e-9);
  vec3 albedo = col * mix(1.0, detail * 2.0, surf.y);
  float lit = shadow(w, normalize(wn));
  vec3 ambient = mix(vec3(.235,.158,.143), vec3(.435,.535,.839), clamp(n.z*.5+.5, 0, 1));
  vec3 c = albedo * (ambient + vec3(.945,.776,.525) * lit * clamp(dot(n, sun)*1.1+.055, 0, 1));
  if (channel == 2) c += vec3(.16,.13,.09) * lit * pow(clamp(dot(n, normalize(sun - ray)), 0, 1), 40.0);
  float mist = 1.0 - exp(-max(0.0, d - 8.0) * .0067);
  c = mix(c, mix(vec3(.302,.536,.9), vec3(.62,.815,1), clamp((d-70.0)*.006, 0, 1)), mist);
  frag = vec4(c, 1);
}
"""

SKY_VERTEX = """
#version 430
in vec2 p; out vec2 q;
void main() { q = p; gl_Position = vec4(p, 0, 1); }
"""

SKY_FRAGMENT = """
#version 430
in vec2 q; uniform vec3 right, up, forward, sun; out vec4 frag;
void main() {
  vec3 ray = normalize(forward + right * q.x + up * q.y);
  float h = pow(clamp(ray.z * 2.46 + .06, 0, 1), .6);
  vec3 sky = mix(vec3(.67,.85,1), vec3(.043,.29,.98), h);
  sky += vec3(.38,.25,.1) * pow(clamp(dot(ray, normalize(vec3(.65,.7,.46))), 0, 1), 7.0);
  frag = vec4(sky, 1);
}
"""


def srgb_encode(image):
    return np.where(image <= 0.0031308, image * 12.92, 1.055 * np.clip(image, 0, None) ** (1 / 2.4) - 0.055)


def load_fbx(path):
    """Read an exported model back: {lod: array of [position, normal, colour, uv, surface]}."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    bpy.ops.import_scene.fbx(filepath=str(path), colors_type="LINEAR")
    bpy.context.view_layer.update()
    lods = {}
    for obj in bpy.data.objects:
        if obj.type != "MESH" or obj.name.startswith("COL_"):
            continue
        level = int(obj.name.split("_LOD")[1][0])
        mesh = obj.data
        matrix = np.array(obj.matrix_world, dtype=np.float32)
        rotation = matrix[:3, :3] / np.linalg.norm(matrix[:3, :3], axis=0)
        verts = np.empty(len(mesh.vertices) * 3, np.float32)
        mesh.vertices.foreach_get("co", verts)
        verts = verts.reshape(-1, 3) @ matrix[:3, :3].T + matrix[:3, 3]
        loops = len(mesh.loops)
        index = np.empty(loops, np.int32)
        mesh.loops.foreach_get("vertex_index", index)
        normals = np.empty(loops * 3, np.float32)
        mesh.corner_normals.foreach_get("vector", normals)
        colour = np.empty(loops * 4, np.float32)
        mesh.color_attributes[0].data.foreach_get("color", colour)
        uv = [np.empty(loops * 2, np.float32) for _ in range(2)]
        for k in range(2):
            mesh.uv_layers[k].data.foreach_get("uv", uv[k])
        data = np.hstack([verts[index], normals.reshape(-1, 3) @ rotation.T,
                          colour.reshape(-1, 4)[:, :3], uv[0].reshape(-1, 2),
                          uv[1].reshape(-1, 2)]).astype(np.float32)
        mesh.calc_loop_triangles()
        tris = np.empty(len(mesh.loop_triangles) * 3, np.int32)
        mesh.loop_triangles.foreach_get("loops", tris)
        lods.setdefault(level, []).append(data[tris])
    return {k: np.vstack(v) for k, v in lods.items()}


def place(x=0.0, y=0.0, z=0.0, yaw=0.0, scale=1.0):
    a = math.radians(yaw)
    c, s = math.cos(a) * scale, math.sin(a) * scale
    return np.array(((c, -s, 0, x), (s, c, 0, y), (0, 0, scale, z), (0, 0, 0, 1)), np.float32)


class Renderer:
    def __init__(self, width=1920, height=1080, shadow=4096):
        self.size = (width, height)
        self.ctx = moderngl.create_standalone_context(backend="egl")
        ctx = self.ctx
        self.program = ctx.program(vertex_shader=VERTEX, fragment_shader=FRAGMENT)
        self.depth_program = ctx.program(
            vertex_shader="#version 430\nin vec3 p; uniform mat4 model, view;"
                          "void main(){gl_Position = view * model * vec4(p,1);}",
            fragment_shader="#version 430\nvoid main(){}")
        self.sky = ctx.program(vertex_shader=SKY_VERTEX, fragment_shader=SKY_FRAGMENT)
        self.sky_vao = ctx.vertex_array(
            self.sky, [(ctx.buffer(np.array((-1, -1, 3, -1, -1, 3), np.float32)), "2f", "p")])
        image = Image.open(DETAIL).convert("RGBA")
        self.detail = ctx.texture(image.size, 4, image.tobytes())
        self.detail.build_mipmaps()
        self.detail.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR)
        self.detail.anisotropy = 8.0
        self.shadow_tex = ctx.depth_texture((shadow, shadow))
        self.shadow_tex.compare_func = "<="
        self.shadow_tex.repeat_x = self.shadow_tex.repeat_y = False
        self.shadow_fbo = ctx.framebuffer(depth_attachment=self.shadow_tex)
        self.ms = ctx.framebuffer([ctx.renderbuffer(self.size, 4, samples=4, dtype="f2")],
                                  ctx.depth_renderbuffer(self.size, samples=4))
        self.flat = ctx.framebuffer([ctx.renderbuffer(self.size, 4, dtype="f2")])
        self.meshes, self.cache, self.items = {}, {}, []

    def mesh(self, key, data):
        if key not in self.meshes:
            buffer = self.ctx.buffer(np.ascontiguousarray(data, np.float32).tobytes())
            self.meshes[key] = (
                self.ctx.vertex_array(self.program, [(buffer, "3f 3f 3f 2f 2f", "p", "n", "c", "uv", "s")]),
                self.ctx.vertex_array(self.depth_program, [(buffer, "3f 40x", "p")]),
                data[:, :3].min(0), data[:, :3].max(0))
        return key

    def model(self, name):
        if name not in self.cache:
            self.cache[name] = load_fbx(MODELS / f"{name}.fbx")
        return self.cache[name]

    def add(self, name, matrix, lod=0):
        self.items.append((self.mesh(f"{name}:{lod}", self.model(name)[lod]), matrix))

    def add_raw(self, key, data, matrix=None, casts=True):
        self.items.append((self.mesh(key, data), np.eye(4, dtype=np.float32) if matrix is None else matrix))

    def render(self, eye, target, path, fov=55.0, focus=None, radius=30.0):
        ctx = self.ctx
        eye, target = np.array(eye, float), np.array(target, float)
        forward = (target - eye) / np.linalg.norm(target - eye)
        right = np.cross(forward, (0, 0, 1.0))
        right /= np.linalg.norm(right)
        up = np.cross(right, forward)
        t = math.tan(math.radians(fov) / 2)
        aspect = self.size[0] / self.size[1]
        near, far = 0.2, 400.0
        look = np.array(((*right, -right @ eye), (*up, -up @ eye), (*-forward, forward @ eye), (0, 0, 0, 1)))
        lens = np.array(((1 / (t * aspect), 0, 0, 0), (0, 1 / t, 0, 0),
                         (0, 0, (far + near) / (near - far), 2 * far * near / (near - far)), (0, 0, -1, 0)))
        view = lens @ look
        centre = np.array(focus if focus is not None else eye + forward * radius * 0.6, float)
        sr = np.cross((0, 0, 1.0), SUN)
        sr /= np.linalg.norm(sr)
        su = np.cross(SUN, sr)
        light_look = np.array(((*sr, -sr @ centre), (*su, -su @ centre), (*SUN, -SUN @ centre), (0, 0, 0, 1)))
        light = np.diag((1 / radius, 1 / radius, -1 / 80.0, 1.0)) @ light_look

        def mat(m):
            return np.ascontiguousarray(m.T, np.float32).tobytes()

        self.shadow_fbo.use()
        ctx.enable(moderngl.DEPTH_TEST)
        ctx.disable(moderngl.CULL_FACE)
        self.shadow_fbo.clear(depth=1.0)
        self.depth_program["view"].write(mat(light))
        for key, matrix in self.items:
            self.depth_program["model"].write(mat(matrix))
            self.meshes[key][1].render()
        self.ms.use()
        self.ms.clear(0, 0, 0, 1, depth=1.0)
        ctx.disable(moderngl.DEPTH_TEST)
        for name, value in (("right", right * t * aspect), ("up", up * t), ("forward", forward)):
            self.sky[name].value = tuple(value)
        self.sky_vao.render()
        ctx.enable(moderngl.DEPTH_TEST)
        self.detail.use(0)
        self.shadow_tex.use(1)
        p = self.program
        p["detail_map"].value, p["shadow_map"].value = 0, 1
        p["light"].write(mat(light))
        p["view"].write(mat(view))
        p["eye"].value, p["sun"].value, p["bump"].value = tuple(eye), tuple(SUN), 0.014
        for key, matrix in self.items:
            p["model"].write(mat(matrix))
            self.meshes[key][0].render()
        ctx.copy_framebuffer(self.flat, self.ms)
        pixels = np.frombuffer(self.flat.read(components=3, dtype="f4"), np.float32)
        pixels = pixels.reshape(self.size[1], self.size[0], 3)[::-1]
        image = Image.fromarray((np.clip(srgb_encode(pixels), 0, 1) * 255 + 0.5).astype(np.uint8))
        if path:
            Path(path).parent.mkdir(parents=True, exist_ok=True)
            image.save(path)
        return image
