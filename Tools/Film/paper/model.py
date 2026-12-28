"""The paper model: a level of the game, in Blender, as if it were cut from card and lit on a table."""
import bpy, numpy as np, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from mathutils import Matrix, Vector
import geo

# How bright each kind of surface of the game is as paper.
TONE = dict(Stone=.52, Dark=.035, Gold=.38, Glaze=.13, Pale=.80, Sand=.60, Moss=.42, Bark=.26, Leaf=.50, Mirror=.7)

def kind(name):
    n = name.replace(' reflected', '')
    if n.startswith('Contact shadow') or 'veil' in n.lower(): return None
    if n in ('Portal core (runtime)', 'Portal rim (runtime)'): return 'Glow'
    if n in ('Water (runtime)', 'Still water (runtime)', 'Water'): return 'Water'
    if n in TONE or n in ('Glow', 'Light'): return n
    return None

def material(name, plan=None, plan_size=6.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    t = m.node_tree; N, L = t.nodes, t.links
    p = N['Principled BSDF']
    if name in ('Glow', 'Light'):
        p.inputs['Base Color'].default_value = (.8, .8, .8, 1)
        p.inputs['Emission Color'].default_value = (.93, .97, 1, 1)
        p.inputs['Emission Strength'].default_value = 0.0
        return m
    if name == 'Water':
        p.inputs['Base Color'].default_value = (.006, .007, .008, 1); p.inputs['Roughness'].default_value = .07
        return m
    tone = TONE[name]
    p.inputs['Roughness'].default_value = .78; p.inputs['Specular IOR Level'].default_value = .25
    geometry = N.new('ShaderNodeNewGeometry'); at = geometry.outputs['Position']
    fibre = N.new('ShaderNodeTexNoise'); fibre.inputs['Scale'].default_value = 38; fibre.inputs['Detail'].default_value = 5
    L.new(at, fibre.inputs['Vector'])
    cloud = N.new('ShaderNodeTexNoise'); cloud.inputs['Scale'].default_value = .9; cloud.inputs['Detail'].default_value = 3
    L.new(at, cloud.inputs['Vector'])
    spread = N.new('ShaderNodeMapRange'); spread.inputs['To Min'].default_value = tone * .82; spread.inputs['To Max'].default_value = tone * 1.12
    L.new(cloud.outputs[0], spread.inputs['Value'])
    value = spread.outputs[0]
    if plan and tone > .2:
        image = N.new('ShaderNodeTexImage'); image.image = plan; image.projection = 'BOX'; image.projection_blend = .0
        scale = N.new('ShaderNodeVectorMath'); scale.operation = 'SCALE'; scale.inputs['Scale'].default_value = 1 / plan_size
        L.new(at, scale.inputs[0]); L.new(scale.outputs[0], image.inputs['Vector'])
        # The drawing appears bit by bit, in patches, as the value 'reveal' goes from 0 to 1.
        patch = N.new('ShaderNodeTexNoise'); patch.inputs['Scale'].default_value = .55; patch.inputs['Detail'].default_value = 1; L.new(at, patch.inputs['Vector'])
        reveal = N.new('ShaderNodeValue'); reveal.name = 'reveal'; reveal.outputs[0].default_value = 1.2
        less = N.new('ShaderNodeMath'); less.operation = 'SUBTRACT'; L.new(reveal.outputs[0], less.inputs[0]); L.new(patch.outputs[0], less.inputs[1])
        sharp = N.new('ShaderNodeMapRange'); sharp.inputs['From Min'].default_value = 0; sharp.inputs['From Max'].default_value = .07; L.new(less.outputs[0], sharp.inputs['Value'])
        ink = N.new('ShaderNodeMix'); ink.data_type = 'RGBA'; ink.inputs[6].default_value = (1, 1, 1, 1); L.new(sharp.outputs[0], ink.inputs[0]); L.new(image.outputs[0], ink.inputs[7])
        times = N.new('ShaderNodeVectorMath'); times.operation = 'SCALE'; L.new(ink.outputs[2], times.inputs[0]); L.new(value, times.inputs['Scale'])
        value = None
    if value:
        grey = N.new('ShaderNodeCombineColor'); [L.new(value, grey.inputs[i]) for i in range(3)]
        L.new(grey.outputs[0], p.inputs['Base Color'])
    else: L.new(times.outputs[0], p.inputs['Base Color'])
    bump = N.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .10; bump.inputs['Distance'].default_value = .02
    L.new(fibre.outputs[0], bump.inputs['Height']); L.new(bump.outputs[0], p.inputs['Normal'])
    return m

class Model:
    def __init__(self, level, skip=(), plan=None, plan_size=6.0):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.scene = s = bpy.context.scene
        self.mats, self.parts = {}, {}
        image = bpy.data.images.load(plan) if plan else None
        for o in geo.load(level):
            if o['name'] in skip or not len(o['v']): continue
            subs = [(kind(n), t) for n, t in o['subs'] if len(t)]
            subs = [(k, t) for k, t in subs if k]
            if not subs: continue
            mesh = bpy.data.meshes.new(o['name'])
            tris = np.concatenate([t for _, t in subs]); which = np.concatenate([np.full(len(t), i) for i, (_, t) in enumerate(subs)])
            mesh.vertices.add(len(o['v'])); mesh.vertices.foreach_set('co', o['v'].ravel())
            mesh.loops.add(tris.size); mesh.loops.foreach_set('vertex_index', tris.ravel())
            mesh.polygons.add(len(tris)); mesh.polygons.foreach_set('loop_start', np.arange(0, tris.size, 3))
            for k, _ in subs:
                if k not in self.mats: self.mats[k] = material(k, image, plan_size)
                mesh.materials.append(self.mats[k])
            mesh.polygons.foreach_set('material_index', which.astype(np.int32)); mesh.update(calc_edges=True)
            thing = bpy.data.objects.new(o['name'], mesh)
            m = np.eye(4); m[:3, :3] = o['basis']; m[:3, 3] = o['origin']; thing.matrix_world = Matrix(m.tolist())
            thing.hide_render = not o['on']
            s.collection.objects.link(thing)
            self.parts.setdefault(o['name'], []).append(thing)
        world = bpy.data.worlds.new('w'); s.world = world; world.use_nodes = True
        self.sky = world.node_tree.nodes['Background']; self.fill(.02)
        # What the camera sees behind the model is the dark of the room, however much light there is.
        t = world.node_tree; path = t.nodes.new('ShaderNodeLightPath'); room = t.nodes.new('ShaderNodeBackground'); both = t.nodes.new('ShaderNodeMixShader')
        room.inputs[0].default_value = (.0042, .0046, .0056, 1); self.room = room
        t.links.new(path.outputs['Is Camera Ray'], both.inputs[0]); t.links.new(self.sky.outputs[0], both.inputs[1]); t.links.new(room.outputs[0], both.inputs[2])
        t.links.new(both.outputs[0], t.nodes['World Output'].inputs[0])
        c = bpy.data.cameras.new('c'); self.camera = bpy.data.objects.new('c', c); s.collection.objects.link(self.camera); s.camera = self.camera
        self.focus = bpy.data.objects.new('focus', None); s.collection.objects.link(self.focus)
        s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.use_denoising = True; s.cycles.denoiser = 'OPENIMAGEDENOISE'
        s.cycles.max_bounces = 5; s.cycles.diffuse_bounces = 4; s.cycles.glossy_bounces = 2; s.cycles.caustics_reflective = s.cycles.caustics_refractive = False
        s.cycles.sample_clamp_indirect = 4; s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = .06; s.cycles.denoising_quality = 'BALANCED'; s.cycles.denoising_prefilter = 'FAST'; s.render.use_persistent_data = True
        s.render.fps = 30; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'None'

    def reveal(self, share):
        for k in self.mats.values():
            n = k.node_tree.nodes.get('reveal')
            if n: n.outputs[0].default_value = share

    def fill(self, strength, tint=(.82, .90, 1)):
        self.sky.inputs[0].default_value = (*tint, 1); self.sky.inputs[1].default_value = strength

    def look(self, at, to, fov=40, roll=0, focus=None, stop=None):
        """stop: the width of the lens opening in metres of the model. Large ones make it look small."""
        at, to = Vector(at), Vector(to)
        q = (to - at).to_track_quat('-Z', 'Y') @ Matrix.Rotation(math.radians(roll), 4, 'Z').to_quaternion()
        self.camera.location = at; self.camera.rotation_mode = 'QUATERNION'; self.camera.rotation_quaternion = q
        c = self.camera.data; c.sensor_fit = 'HORIZONTAL'; c.sensor_width = 36; c.lens = 18 / math.tan(math.radians(fov) / 2); c.clip_end = 2000
        if stop:
            c.dof.use_dof = True; c.dof.focus_distance = (Vector(focus) - at).dot((to - at).normalized()) if focus is not None else (to - at).length
            c.dof.aperture_fstop = c.lens / 1000 / stop  # opening = focal length / f-number
            c.dof.aperture_blades = 7

    def sun(self, name, towards, strength, angle=1.0, tint=(1, .97, .93)):
        o = bpy.data.objects.get(name)
        if not o:
            o = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); self.scene.collection.objects.link(o)
        o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector(towards).to_track_quat('-Z', 'Y')
        o.data.energy = strength; o.data.angle = math.radians(angle); o.data.color = tint
        return o

    def lamp(self, name, at, to, power, size=1.0, tint=(1, 1, 1), spread=None, kind='AREA'):
        o = bpy.data.objects.get(name)
        if not o:
            o = bpy.data.objects.new(name, bpy.data.lights.new(name, kind)); self.scene.collection.objects.link(o)
        o.location = at; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y')
        o.data.energy = power; o.data.color = tint
        if kind == 'AREA':
            o.data.shape = 'DISK'; o.data.size = size
            if spread: o.data.spread = math.radians(spread)
        elif kind == 'SPOT':
            o.data.shadow_soft_size = size; o.data.spot_size = math.radians(spread or 45); o.data.spot_blend = .3
        else: o.data.shadow_soft_size = size
        return o

    def shine(self, strength, tint=(.93, .97, 1)):
        for k in ('Glow', 'Light'):
            if k in self.mats:
                p = self.mats[k].node_tree.nodes['Principled BSDF']; p.inputs['Emission Strength'].default_value = strength; p.inputs['Emission Color'].default_value = (*tint, 1)

    def render(self, path, wide=1920, high=1080, samples=48, seed=0):
        s = self.scene; s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, high, 100
        s.cycles.samples = samples; s.cycles.seed = seed
        s.render.filepath = path; s.render.image_settings.file_format = 'PNG' if path.endswith('png') else 'JPEG'; s.render.image_settings.quality = 96
        bpy.ops.render.render(write_still=True)
