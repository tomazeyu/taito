# Il banco di lavoro intorno al plastico (T70). Si lancia con:
#   blender -b --factory-startup -P Strumenti/Blender/banco.py -- Assets/Taito/Gioco/Resources/Plastico/banco.fbx [anteprima.png]
# Disegna gli attrezzi di chi costruisce il plastico e li mette gia' al loro posto: x e y sono la x e la z di Unity, z l'altezza
# sopra il tappetino. Colori nei vertici, scritti come sRGB; l'alfa dice al materiale che cosa e':
#   1 legno o vernice opaca, 0.5 lucido, 0.75 liscio senza venature (metallo, plastica, carta), 0 spigolo consumato.
# Niente azzurro ne' arancio delle fazioni, poco contrasto: lo sguardo resta sul quartiere.
import bpy, sys, math, random
from mathutils import Matrix, Vector

argomenti = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(7)
LEGNO, LUCIDO, LISCIO = 1.0, 0.5, 0.75
pezzi = []


def esa(rgb, k=1.0):
    return [min(1, ((rgb >> s) & 255) / 255 * k) for s in (16, 8, 0)]


def finisci(ob, rgb, tipo=LEGNO, m=Matrix(), k=1.0, liscia=38):
    """Applica i modificatori, da' il colore e la posa."""
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    nuovo = bpy.data.objects.new("pezzo", me)
    bpy.context.collection.objects.link(nuovo)
    bpy.data.objects.remove(ob)
    me.materials.clear()
    me.transform(m)
    me.shade_smooth()
    me.set_sharp_from_angle(angle=math.radians(liscia))
    while me.color_attributes:
        me.color_attributes.remove(me.color_attributes[0])
    a = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    c = esa(rgb, k) + [tipo]
    for d in a.data:
        d.color = c
    pezzi.append(nuovo)
    return nuovo


def T(x=0, y=0, z=0, gira=0, rx=0, ry=0, s=1):
    return Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(gira), 4, "Z") @ Matrix.Rotation(math.radians(ry), 4, "Y") \
        @ Matrix.Rotation(math.radians(rx), 4, "X") @ Matrix.Scale(s, 4)


def oggetto(nome, v, f):
    me = bpy.data.meshes.new(nome)
    me.from_pydata(v, [], f)
    me.update()
    ob = bpy.data.objects.new(nome, me)
    bpy.context.collection.objects.link(ob)
    return ob


def smussa(ob, w, seg=2, ang=40):
    m = ob.modifiers.new("smusso", "BEVEL")
    m.width, m.segments, m.limit_method, m.angle_limit = w, seg, "ANGLE", math.radians(ang)
    return ob


def scatola(w, d, h, rgb, tipo, m, sm=0.03, k=1.0):
    a, b = w / 2, d / 2
    v = [(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0), (-a, -b, h), (a, -b, h), (a, b, h), (-a, b, h)]
    f = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    ob = oggetto("scatola", v, f)
    if sm > 0:
        smussa(ob, min(sm, 0.4 * min(w, d, h)))
    return finisci(ob, rgb, tipo, m, k)


def tornio(profilo, rgb, tipo, m, n=28, k=1.0, liscia=38):
    v, f = [], []
    for r, z in profilo:
        for i in range(n):
            t = 2 * math.pi * i / n
            v.append((r * math.cos(t), r * math.sin(t), z))
    for j in range(len(profilo) - 1):
        for i in range(n):
            q = (i + 1) % n
            f.append((j * n + i, j * n + q, (j + 1) * n + q, (j + 1) * n + i))
    f.append(tuple(range(n - 1, -1, -1)))
    f.append(tuple(range((len(profilo) - 1) * n, len(profilo) * n)))
    return finisci(oggetto("tornio", v, f), rgb, tipo, m, k, liscia)


def sagoma(contorni, spesso, rgb, tipo, m, sm=0.012, k=1.0):
    """Un disegno piatto (il primo contorno e' fuori, gli altri sono buchi) tagliato in un foglio spesso."""
    cu = bpy.data.curves.new("sagoma", "CURVE")
    cu.dimensions, cu.fill_mode = "2D", "BOTH"
    cu.extrude, cu.bevel_depth, cu.bevel_resolution = spesso / 2 - sm, sm, 1
    cu.offset = -sm
    for punti in contorni:
        s = cu.splines.new("POLY")
        s.points.add(len(punti) - 1)
        for i, (x, y) in enumerate(punti):
            s.points[i].co = (x, y, 0, 1)
        s.use_cyclic_u = True
    ob = bpy.data.objects.new("sagoma", cu)
    bpy.context.collection.objects.link(ob)
    return finisci(ob, rgb, tipo, m @ Matrix.Translation((0, 0, spesso / 2)), k, 30)


def rett(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def sposta(p, x, y, s=1.0, gira=0):
    c, n = math.cos(math.radians(gira)), math.sin(math.radians(gira))
    return [(x + s * (a * c - b * n), y + s * (a * n + b * c)) for a, b in p]


def tondo(r, x=0, y=0, n=24):
    return [(x + r * math.cos(2 * math.pi * i / n), y + r * math.sin(2 * math.pi * i / n)) for i in range(n)]


CASA = [(-.5, 0), (.5, 0), (.5, .55), (.62, .55), (0, 1.05), (-.62, .55), (-.5, .55)]
ALBERO = [(-.08, 0), (.08, 0), (.08, .22), (.42, .22), (.2, .52), (.32, .52), (.13, .8), (.2, .8), (0, 1.12), (-.2, .8), (-.13, .8), (-.32, .52), (-.2, .52), (-.42, .22), (-.08, .22)]
FIAMMA = [(-.16, 0), (.16, 0), (.33, .2), (.34, .42), (.2, .62), (.17, .82), (.24, 1.02), (.02, .86), (-.1, .64), (-.16, .78), (-.3, .5), (-.32, .2)]
PEDONE = [(-.3, 0), (.3, 0), (.26, .12), (.14, .2), (.12, .5), (.2, .56), (.12, .62), (.2, .74), (.17, .9), (0, .98), (-.17, .9), (-.2, .74), (-.12, .62), (-.2, .56), (-.12, .5), (-.14, .2), (-.26, .12)]

BALSA, BALSA2, OTTONE, ACCIAIO, SCURO = 0xD9BC8C, 0xCDA974, 0xB59A5C, 0x9AA3A2, 0x4B4640


# ---------------------------------------------------------------- lato sud: si taglia
def foglio(m, w, d, buchi, k=1.0):
    sagoma([rett(-w / 2, -d / 2, w / 2, d / 2)] + buchi, 0.09, BALSA, LEGNO, m, 0.012, k)


def taglierina(m):
    # Il bisturi da modellista: manico zigrinato, ghiera, lama.
    a = m @ T(0, 0, 0.17, ry=90)
    tornio([(0.0, 0), (.11, 0), (.15, .05), (.15, 1.05), (.13, 1.1), (.13, 1.2), (.15, 1.25), (.15, 2.1), (.125, 2.2)], ACCIAIO, LISCIO, a, 20, .82)
    for i in range(9):
        tornio([(.152, 1.32 + i * .08), (.166, 1.34 + i * .08), (.166, 1.36 + i * .08), (.152, 1.38 + i * .08)], SCURO, LISCIO, a, 20)
    tornio([(.13, 2.2), (.17, 2.24), (.17, 2.5), (.09, 2.62), (.07, 2.72)], OTTONE, LISCIO, a, 20)
    sagoma([[(2.68, -.075), (3.05, -.09), (3.5, .1), (2.68, .085)]], .035, 0xC9CFCC, LISCIO, m @ T(0, 0, .15), .008)


def riga(m, lungo=7.0):
    scatola(lungo, .72, .05, ACCIAIO, LISCIO, m, .015, .94)
    for i in range(int(lungo * 5) - 1):
        l = .3 if i % 5 == 4 else .17
        scatola(.022, l, .004, SCURO, LISCIO, m @ T(-lungo / 2 + (i + 1) * .2, .36 - l / 2 - .02, .049), 0)
    tornio([(0, 0), (.12, 0), (.12, .003)], SCURO, LISCIO, m @ T(lungo / 2 - .3, -.12, .05), 20)


def riccioli(cx, cy, quanti, largo):
    # I trucioli: strisce sottili arrotolate.
    for _ in range(quanti):
        r0, giri, w = random.uniform(.09, .17), random.uniform(1.1, 2.0), random.uniform(.12, .24)
        n = 26
        v, f = [], []
        for i in range(n + 1):
            t = i / n
            a, r = t * giri * 2 * math.pi, r0 * (.45 + .75 * t)
            for sp in (0, .012):
                for y in (-w / 2, w / 2):
                    v.append((math.cos(a) * (r + sp), y + t * .16, math.sin(a) * (r + sp)))
        for i in range(n):
            q = i * 4
            f += [(q, q + 1, q + 5, q + 4), (q + 2, q + 6, q + 7, q + 3), (q, q + 4, q + 6, q + 2), (q + 1, q + 3, q + 7, q + 5)]
        f += [(0, 2, 3, 1), (n * 4, n * 4 + 1, n * 4 + 3, n * 4 + 2)]
        finisci(oggetto("truciolo", v, f), BALSA, LEGNO,
                T(cx + random.uniform(-largo, largo), cy + random.uniform(-largo, largo) * .7, r0 * 1.18, random.uniform(0, 360)), random.uniform(.95, 1.1))


def segatura(cx, cy, r):
    p = []
    for i in range(26):
        a = 2 * math.pi * i / 26
        q = r * random.uniform(.62, 1)
        p.append((cx + q * math.cos(a) * 1.4, cy + q * math.sin(a)))
    sagoma([p], .02, 0xCBAE7C, LEGNO, T(), .006)


S = -13.4
foglio(T(-1.7, S - .5, .001, 4), 5.4, 3.3, [sposta(CASA, -1.7, .1, 1.1)[::-1], sposta(ALBERO, -.2, .15, 1.15)[::-1], sposta(FIAMMA, 1.05, .2, 1.05)[::-1],
                                       sposta(PEDONE, -1.75, -1.35, 1.05)[::-1], sposta(CASA, -.25, -1.35, .95)[::-1]])
foglio(T(-3.9, S - 1.1, .092, 17), 3.6, 1.5, [], .93)
sagoma([sposta(CASA, 0, 0, 1.06)], .09, BALSA2, LEGNO, T(2.1, S + .55, .001, -18), .014)
sagoma([sposta(ALBERO, 0, 0, 1.1)], .09, BALSA2, LEGNO, T(3.5, S + .2, .001, 24), .014)
sagoma([sposta(PEDONE, 0, 0, 1.0)], .09, BALSA2, LEGNO, T(4.6, S - .9, .001, -40), .014)
riga(T(1.9, S - 2.5, .001, -7))
taglierina(T(2.0, S - .9, .001, 28))
riccioli(5.8, S + .2, 6, .75)
segatura(5.7, S + .1, .75)

# ---------------------------------------------------------------- lato ovest: si dipinge
W = -13.3


def barattolo(m, colore, aperto):
    tornio([(.0, 0), (.5, 0), (.56, .05), (.56, .62), (.5, .72), (.47, .74), (.47, .86), (.42, .86), (.42, .7), (.0, .7)] if aperto else
           [(.0, 0), (.5, 0), (.56, .05), (.56, .62), (.5, .72), (.0, .72)], 0xD8D2C2, LISCIO, m)
    tornio([(.566, .12), (.572, .14), (.572, .5), (.566, .52)], colore, LISCIO, m)
    if aperto:
        tornio([(0, .7), (.425, .7), (.425, .73), (0, .735)], colore, LUCIDO, m, k=1.06)
    else:
        coperchio(m @ T(0, 0, .7), colore)


def coperchio(m, colore):
    tornio([(0, 0), (.53, 0), (.56, .03), (.56, .22), (.52, .27), (.42, .27), (.4, .25), (0, .25)], colore, LISCIO, m, k=.86)
    for i in range(24):
        a = 15 * i
        scatola(.02, .05, .17, colore, LISCIO, m @ T(gira=a) @ T(.562, 0, .035), 0, .78)


def pennello(m, manico, punta):
    a = m @ T(0, 0, .1, ry=90)
    tornio([(.0, 0), (.035, .02), (.06, .4), (.095, 1.5), (.075, 2.3), (.07, 2.4)], manico, LUCIDO, a, 16)
    tornio([(.07, 2.4), (.085, 2.42), (.085, 2.5), (.075, 2.52), (.085, 2.56), (.09, 2.9), (.1, 2.92)], ACCIAIO, LISCIO, a, 16)
    tornio([(.09, 2.92), (.125, 3.05), (.12, 3.2), (.07, 3.42), (0, 3.55)], punta, LEGNO, a, 16)


barattolo(T(W + .3, -2.6), 0xA84A38, False)
barattolo(T(W - .8, -1.4), 0xC9A24A, True)
coperchio(T(W + .85, -.85, .27, 0, rx=180), 0xC9A24A)
barattolo(T(W - 1.7, -3.1), 0x5F8A5E, False)
barattolo(T(W - 1.2, .4), 0xE9DCBF, True)
pennello(T(W - .75, 1.2, 0, 68), 0x7A3B2C, 0xC9A24A)
pennello(T(W + .75, 1.3, 0, 92), 0x3F5A46, 0xE9DCBF)
# La tavoletta delle prove di colore, con le pennellate.
scatola(1.5, 2.3, .08, BALSA, LEGNO, T(W - 2.6, 3.0, 0, 12), .015)
for i, c in enumerate((0xA84A38, 0xC9A24A, 0x5F8A5E, 0x8C3142, 0xE9DCBF)):
    p = [(-.5, -.12), (-.2, -.15), (.3, -.12), (.52, -.05), (.45, .03), (.55, .1), (.2, .13), (-.3, .12), (-.54, .07)]
    sagoma([p], .012, c, LEGNO, T(W - 2.6, 3.0, .078, 12) @ T(random.uniform(-.06, .06), -.85 + i * .42), .003)


def pedina(m, corpo, testa, k=1.0):
    tornio([(0, 0), (.36, 0), (.38, .04), (.36, .1), (.27, .14), (.24, .5), (.17, .78), (.12, .84), (0, .84)], corpo, LEGNO, m, 24, k)
    tornio([(0, .8), (.12, .82), (.22, .93), (.25, 1.07), (.21, 1.22), (.11, 1.31), (0, 1.33)], testa, LEGNO, m, 24, k)


pedina(T(W + 1.0, 5.6), BALSA2, BALSA)
pedina(T(W - .5, 5.4), 0x5F8A5E, BALSA)
pedina(T(W + .5, 6.9, .36, 60, rx=90), BALSA2, BALSA, .96)

# ---------------------------------------------------------------- lato nord: si disegna
N = 13.7
CARTA, INCHIOSTRO = 0xC2B797, 0x6A7672
fogli = T(-.8, N, .001, -5)
sagoma([rett(-3.3, -2.0, 3.3, 2.0)], .02, CARTA, LISCIO, fogli @ T(.25, .12, 0, 3), .004, .93)
sagoma([rett(-3.3, -2.0, 3.3, 2.0)], .02, CARTA, LISCIO, fogli @ T(0, 0, .021), .004)
su = fogli @ T(0, 0, .04)


def linea(x0, y0, x1, y1, w=.035, c=INCHIOSTRO):
    l = math.hypot(x1 - x0, y1 - y0)
    scatola(l + w, w, .006, c, LISCIO, su @ T((x0 + x1) / 2, (y0 + y1) / 2, 0, math.degrees(math.atan2(y1 - y0, x1 - x0))), 0)


for q in ((-3.1, -1.8, 3.1, -1.8), (3.1, -1.8, 3.1, 1.8), (3.1, 1.8, -3.1, 1.8), (-3.1, 1.8, -3.1, -1.8)):
    linea(*q, w=.025)
# La pianta del quartiere: nove isolati, e a destra un prospetto di casa.
for i in range(3):
    for j in range(3):
        x, y = -2.85 + i * 1.08, -1.6 + j * 1.08
        for q in ((x, y, x + .85, y), (x + .85, y, x + .85, y + .85), (x + .85, y + .85, x, y + .85), (x, y + .85, x, y)):
            linea(*q)
        linea(x + .08, y + .58, x + .77, y + .58, .02)
c = [(1.85 + a * 1.5, -.9 + b * 1.6) for a, b in CASA]
for i in range(len(c)):
    linea(*c[i], *c[(i + 1) % len(c)])
linea(1.2, -1.25, 2.5, -1.25, .02, 0x9C5A48)
for x in (1.2, 2.5):
    linea(x, -1.35, x, -1.15, .02, 0x9C5A48)
for x in (1.45, 2.0):
    for q in ((x, -.6, x + .28, -.6), (x + .28, -.6, x + .28, -.28), (x + .28, -.28, x, -.28), (x, -.28, x, -.6)):
        linea(*q, w=.022)


def matita(m, colore):
    a = m @ T(0, 0, .13, ry=90)
    tornio([(0, 0), (.1, 0), (.125, .03), (.125, .3)], 0xB9776B, LISCIO, a, 6 * 3)
    tornio([(.13, .3), (.14, .32), (.13, .36), (.14, .4), (.14, .5), (.13, .55)], OTTONE, LISCIO, a, 18)
    tornio([(.14, .55), (.14, 3.4)], colore, LUCIDO, a, 6, liscia=20)
    tornio([(.139, 3.4), (.045, 3.85)], BALSA, LEGNO, a, 18)
    tornio([(.045, 3.85), (0.004, 4.05)], SCURO, LISCIO, a, 12)


matita(T(-.4, N + .1, .045, 154), 0x9C7A2E)
scatola(.95, .5, .3, 0xDCCFC0, LISCIO, T(3.3, N - .9, .001, 25), .07)
scatola(.5, .53, .32, 0x6A7F74, LISCIO, T(3.3, N - .9, 0, 25) @ T(-.24, 0, -.005), .05)
# La squadra di legno, col buco.
sagoma([[(0, 0), (3.2, 0), (0, 3.2)], [(.55, .5), (.55, 1.85), (1.9, .5)]], .07, BALSA2, LEGNO, T(4.4, N + .2, .001, 12), .015, .95)

# ---------------------------------------------------------------- lato est: si incolla
E = 13.5


def colla(m):
    tornio([(0, 0), (.46, 0), (.52, .06), (.52, 1.15), (.44, 1.38), (.2, 1.5), (.2, 1.6), (0, 1.6)], 0xE6DEC9, LISCIO, m)
    tornio([(.525, .3), (.53, .32), (.53, .98), (.525, 1.0)], 0x8F5E3C, LISCIO, m)
    tornio([(.532, .5), (.536, .51), (.536, .78), (.532, .79)], 0xE6D3A4, LISCIO, m)
    tornio([(.24, 1.52), (.25, 1.55), (.23, 1.74), (.1, 2.05), (.06, 2.12), (0, 2.13)], 0x9E3F36, LISCIO, m)


colla(T(E + .2, 2.6))
p = [(.9 * math.cos(a) * (.5 + .12 * math.sin(3 * a)), .8 * math.sin(a) * (.5 + .1 * math.cos(2 * a))) for a in [i * math.pi / 12 for i in range(24)]]
sagoma([p], .03, 0xE9E2CF, LUCIDO, T(E - .9, 1.5), .013)
# Un fascio di listelli e qualche scarto.
for i in range(9):
    scatola(4.4 - (i % 3) * .35, .13, .13, BALSA if i % 2 else BALSA2, LEGNO,
            T(E + 1.5 + (i % 5) * .16 + (.08 if i > 4 else 0), -1.2 + (i % 3) * .1, .131 if i > 4 else .001, 90 + random.uniform(-2, 2)), .012, random.uniform(.93, 1.05))
for _ in range(7):
    scatola(random.uniform(.2, .5), random.uniform(.12, .22), .09, BALSA, LEGNO, T(E + random.uniform(-1.2, .6), random.uniform(-4.6, -3.2), .001, random.uniform(0, 180)), .012, random.uniform(.9, 1.05))
riccioli(E - .3, -4.9, 4, .6)
# Una casetta ancora da dipingere: due muri montati, il terzo in presa col morsetto, il tetto accanto.
casa = T(E - .3, -1.3, 0, 14)
scatola(2.0, 1.4, .08, BALSA2, LEGNO, casa, .015)
for lato in (-1, 1):
    sagoma([[(-.6, 0), (.6, 0), (.6, .75), (0, 1.25), (-.6, .75)]], .08, BALSA, LEGNO, casa @ T(lato * .86 - .04, 0, .08) @ Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "X"), .012)
sagoma([rett(-.8, 0, .8, .74), rett(-.55, .25, -.2, .55)[::-1], rett(.2, .25, .55, .55)[::-1]], .08, BALSA, LEGNO, casa @ T(0, .6, .08) @ Matrix.Rotation(math.radians(90), 4, "X"), .012, .96)
sagoma([rett(-1.05, -.45, 1.05, .45)], .07, 0xA9573C, LEGNO, T(E - 1.0, .35, .001, -12), .014)
# Il morsetto a C sul muro dietro.
mo = casa @ T(0, .56, .8, 90)
sagoma([[(-.35, -.3), (-.2, -.3), (-.2, .35), (.32, .35), (.32, -.3), (.47, -.3), (.47, .5), (-.35, .5)]], .12, 0x54605C, LISCIO, mo @ T(-.06, .06, 0) @ Matrix.Rotation(math.radians(90), 4, "X"), .02)

# ---------------------------------------------------------------- un oggetto solo, girato per Unity
bpy.ops.object.select_all(action="DESELECT")
for o in pezzi:
    o.select_set(True)
bpy.context.view_layer.objects.active = pezzi[0]
bpy.ops.object.join()
banco = bpy.context.view_layer.objects.active
banco.name = banco.data.name = "Banco"
banco.data.name = "Banco"
t = bpy.context.object.modifiers.new("triangoli", "TRIANGULATE")
bpy.ops.object.modifier_apply(modifier=t.name)
print("BANCO vertici", len(banco.data.vertices), "triangoli", len(banco.data.polygons), "alto", max(v.co.z for v in banco.data.vertices))

if len(argomenti) > 1:
    # Un'anteprima veloce, per guardarlo senza Unity.
    mat = bpy.data.materials.new("v")
    mat.use_nodes = True
    nodi = mat.node_tree
    a = nodi.nodes.new("ShaderNodeVertexColor")
    a.layer_name = "Col"
    g = nodi.nodes.new("ShaderNodeGamma")
    g.inputs[1].default_value = 2.2
    b = next(n for n in nodi.nodes if n.type == "BSDF_PRINCIPLED")
    nodi.links.new(a.outputs[0], g.inputs[0])
    nodi.links.new(g.outputs[0], b.inputs[0])
    banco.data.materials.append(mat)
    bpy.ops.mesh.primitive_plane_add(size=80)
    piano = bpy.context.object
    pm = bpy.data.materials.new("p")
    pm.use_nodes = True
    next(n for n in pm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (.05, .13, .11, 1)
    piano.data.materials.append(pm)
    sole = bpy.data.objects.new("sole", bpy.data.lights.new("sole", "SUN"))
    sole.data.energy, sole.data.angle, sole.rotation_euler = 3.5, .1, (math.radians(40), math.radians(15), math.radians(20))
    bpy.context.collection.objects.link(sole)
    mondo = bpy.data.worlds.new("m")
    bpy.context.scene.world = mondo
    mondo.use_nodes = True
    next(n for n in mondo.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.5, .5, .5, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    bpy.context.collection.objects.link(cam)
    sc = bpy.context.scene
    sc.camera = cam
    cam.data.type = "ORTHO"
    sc.render.resolution_x, sc.render.resolution_y = 1100, 620
    sc.render.engine = "BLENDER_EEVEE"
    for i, (x, y) in enumerate(((0, S - .6), (W - .8, 1.2), (.6, N + .4), (E + .3, -.8))):
        cam.data.ortho_scale = 13
        ang = math.radians((0, 90, 0, 90)[i])
        cam.location = Vector((x, y, 0)) + Vector((math.sin(ang), -math.cos(ang), 1.1)) * 30
        cam.rotation_euler = (Vector((x, y, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = argomenti[1].replace(".png", f"_{i}.png")
        bpy.ops.render.render(write_still=True)
    piano.select_set(False)
    banco.data.materials.clear()

bpy.ops.object.select_all(action="DESELECT")
banco.select_set(True)
bpy.context.view_layer.objects.active = banco
banco.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
bpy.ops.export_scene.fbx(filepath=argomenti[0], use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                         bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF", colors_type="LINEAR", add_leaf_bones=False)
print("BANCO scritto")
