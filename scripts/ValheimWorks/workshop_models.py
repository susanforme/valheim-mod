"""Bake the four workstations and their hammer icons. Optionally pass a preview PNG path.
Requires NumPy and Pillow. Uses the atlas baked by model.py without rebuilding the foundry.
All measurements are metres. Faces point outwards, the player approaches from negative Z.
"""
from math import cos, sin, pi, tau
from pathlib import Path
import struct
import sys

import numpy as np
from PIL import Image
from mesh_tools import hearth, tile_uv

RES = Path(__file__).resolve().parents[2] / 'src/ValheimWorks/Resources'
atlas = np.array(Image.open(RES/'oak.png').convert('RGB'))
parts = {}
part = 'frame'
X,Y,Z = np.eye(3)


def group(name='frame', pivot=None):
    global part
    part = name if pivot is None else name + '@' + ','.join(f'{x:g}' for x in pivot)


def origin(name):
    if '@' in name:
        return np.array([float(x) for x in name.split('@')[1].split(',')])
    return np.zeros(3)


# Flat shaded primitives and the padded 8 x 4 swatches follow model.py. Keep coordinates
# absolute while designing. Convert animated meshes to their rotation centres on export.
def unit(x):
    return x/np.linalg.norm(x)

def face(positions,k,normal):
    group=part
    if part=='frame':
        if k in (4,5,6): group='stone'
        if k in (1,2): group='wood'
    vertices,triangles=parts.setdefault(group, ([], []))
    p=np.array(positions)
    offset=len(vertices)
    if np.dot(np.cross(p[1]-p[0],p[2]-p[0]),normal)<0: p=p[::-1]
    x,y=32*(k%8),32*(k//8)
    for v,(u,w) in zip(p,tile_uv(p,k)):
        vertices.append((*v,(x+u)/256,1-(y+w)/128))
    triangles.append((offset,offset+1,offset+2))
    if len(p)==4:triangles.append((offset,offset+2,offset+3))

def block(c,a,b,d,k):
    for i,j,h in [(a,b,d),(a,d,b),(b,d,a)]:
        for s in [-1,1]:
            o=np.array(c)+s*h
            face([o-i-j,o+i-j,o+i+j,o-i+j],k,h*s)

def box(c,size,k):
    block(c,X*size[0]/2,Y*size[1]/2,Z*size[2]/2,k)

def axes(a,b):
    v=unit(np.array(b)-a)
    u=unit(np.cross(v,Z if abs(v[2])<.94 else X))
    return u,np.cross(v,u)

def beam(a,b,w,d,k):
    a,b=np.array(a),np.array(b)
    u,v=axes(a,b)
    block((a+b)/2,(b-a)/2,u*w/2,v*d/2,k)

def taper(a,b,r,R,k,n=8,cap=True):
    a,b=np.array(a),np.array(b)
    u,v=axes(a,b)
    ring=[u*cos(2*pi*i/n)+v*sin(2*pi*i/n) for i in range(n)]
    for i,h in enumerate(ring):
        j=ring[i-1]
        face([a+r*j,a+r*h,b+R*h,b+R*j],k,j+h)
        if cap:
            face([a,a+r*j,a+r*h],k,a-b)
            face([b,b+R*j,b+R*h],k,b-a)


def ring(x,y,z,radius,height,width,k,n=12):
    """Hollow raised rim with an inner edge, useful for pots and iron hoops."""
    for i in range(n):
        a,b = tau*i/n, tau*(i+1)/n
        u,v = np.array([sin(a),0,cos(a)]), np.array([sin(b),0,cos(b)])
        c = np.array([x,y,z])
        r = radius-width
        h = height*Y
        face([c+u*radius,c+v*radius,c+v*r,c+u*r], k, Y)
        face([c+u*radius,c+v*radius,c+v*radius-h,c+u*radius-h], k, u+v)
        face([c+u*r,c+v*r,c+v*r-h,c+u*r-h], k, -u-v)


def knob(center,size,k,n=7):
    # A flattened, faceted ellipsoid for food, rivets and bubbles.
    x,y,z = center
    w,h,d = size
    def contour(a):
        return np.array([x+w*cos(a), y, z+d*sin(a)])
    for i in range(n):
        p,q = contour(tau*i/n),contour(tau*(i+1)/n)
        for s in [-1,1]:
            peak = np.array(center)+Y*h*s
            face([peak,p,q], k, Y*s)


def rope(x,y,z,r,n=3):
    for j in range(n):
        taper((x,y+.035*j,z), (x,y+.035*j+.031,z),r,r,10+j%2,8,False)


def crank(x,y,z,radius,rise,angle):
    # A single rotating assembly, with a short counterweighted tail opposite the grip.
    u = X*cos(angle)+Z*sin(angle)
    v = Z*cos(angle)-X*sin(angle)
    c = np.array([x,y,z])
    handle,tail = c+radius*u,c-.59*radius*u
    beam(tail,handle,.061,.069,8)
    block(tail,.05*u,.043*Y,.071*v,10)
    block(tail,.022*u,.048*Y,.075*v,8)
    taper(c-.033*Y,c+.045*Y,.078,.068,10,8)
    taper(c+.045*Y,c+.064*Y,.036,.029,8,6)
    taper(handle-.034*Y,handle+.054*Y,.051,.049,10,7)
    taper(handle+.048*Y,handle+Y*(rise-.022),.038,.045,2,8)
    taper(handle+Y*(rise-.023),handle+Y*rise,.053,.044,11,7)


def plinth(name):
    # A continuous foundation under the hearth, a pegged oak deck under the barrel.
    stone = name == 'kettle'
    base = 5 if stone else 1
    group('far')
    box((0,.12,0),(3,.24,2),base)
    group()
    box((0,.076,0),(3,.152,2),base)
    for s in [-1,1]:
        box((s*1.375,.196,0),(.25,.088,2),6 if stone else 2)
        for t in [-1,1]:
            box((1.375*s,.245,.862*t),(.139,.025,.139),8)
            knob((1.375*s,.26,.862*t),(.033,.022,.033),11,5)
    rows = 3 if stone else 8
    for j in range(rows):
        tile = (4,5,6)[j] if stone else (2,1,21,1)[j%4]
        box((0,.196,(2*j+1)/rows-1),(2.5,.088,2/rows),tile)


def fit(name):
    # Transform pivots together with the meshes. Both gears and the cauldron stay round.
    if name in ('kettle','kneader'):
        scale, offset = np.ones(3), .24*Y
    else:
        scale = np.array([2/2.375, 1, 1 if name == 'fish' else 1/1.265])
        offset = .32*Z if name == 'fish' else np.zeros(3)
    original = list(parts.items())
    parts.clear()
    for key,(vertices,faces) in original:
        if '@' in key:
            pivot = origin(key)*scale+offset
            key = key.split('@')[0]+'@'+','.join(f'{v:g}' for v in pivot)
        v = np.asarray(vertices)
        v[:,:3] = v[:,:3]*scale+offset
        parts[key] = v.tolist(),faces
    if name in ('kettle','kneader'):
        plinth(name)
    else:
        # Long runners support the projecting fish chute. Keep the work surface at elbow height.
        depth = 2 if name == 'fish' else 1
        for layer in ('frame','far'):
            group(layer)
            for side in (-1,1):
                box((side*.86,.06,0),(.28,.12,depth),1)
                box((0,.06,side*(depth/2-.085)),(1.44,.12,.17),2)
            if name == 'fish':
                for i in range(5):
                    box((0,.073,-.66+.33*i),(1.44,.108,.33),21 if i%2 else 0)
                for side in (-1,1):
                    beam((side*.81,.104,-.88),(side*.755,.65,-.067),.105,.112,1)


def kettle():
    # Open field hearth with a short iron grate.
    group()
    taper((0,.04,0),(0,.16,0),.76,.73,7,12)
    hearth(face, 13, .81, .545, 0, .279)
    for j in range(-2,3):
        box((.18*j,.215,0),(.115,.108,1.03),9)
    for s in [-1,1]:
        beam((s*.45,.275,-.32),(-s*.44,.29,.46),.145,.12,18)

    # A riveted copper cauldron with an oxidized lower seam and a hammered lip.
    taper((0,.53,0), (0,.75,0), .36,.64,27,16)
    taper((0,.75,0), (0,.99,0), .64,.743,12,16,False)
    taper((0,.99,0), (0,1.222,0), .743,.692,12,16,False)
    ring(0,.798,0,.659,.048,.036,8,16)
    ring(0,1.265,0,.75,.104,.115,27,16)
    ring(0,1.286,0,.763,.047,.127,28,16)
    ring(0,1.25,0,.662,.45,.028,18,16)
    taper((0,.79,0),(0,.806,0),.646,.644,9,16)
    for i in range(16):
        u = X*sin(tau*i/16)+Z*cos(tau*i/16)
        taper(Y*1.21+u*.728,Y*1.21+u*.783,.031,.021,11,5)
    # Twin A frames and a pegged stirrer guide.
    for s in [-1,1]:
        x = 1.26*s
        for t in [-1,1]:
            beam((x,.042,.825*t),(x,2.09,-.043*t),.157,.163,1)
            box((x,.1,.81*t),(.215,.2,.214),8)
            box((x,.18,.81*t),(.232,.044,.225),10)
        box((x,1.005,0),(.184,.156,.82),0)
        taper((s*.675,1.034,0),(s*1.424,1.034,0),.07,.073,8)
        taper((s*1.37,1.034,0),(s*1.44,1.034,0),.118,.126,10)
        for i in range(3):
            box((x,1.75+.05*i,0),(.228,.04,.35-.024*i),10+i%2)
        beam((x,1.48,0),(.57*s,1.94,0),.106,.105,2)
        box((x,1.989,0),(.161,.243,.235),8)
        knob((x,1.99,-.12),(.049,.049,.042),11)
    box((0,1.985,0),(2.91,.184,.193),2)
    for s in [-1,1]:
        beam((s*1.296,2.013,0),(s*1.438,2.205,0),.087,.158,2)
        beam((s*1.426,2.176,0),(s*1.314,2.209,0),.073,.106,11)
    box((0,1.985,0),(.244,.236,.235),8)
    ring(0,1.874,0,.121,.061,.05,10,8)
    # Honeycomb inlay on the front of the kettle.
    for x,y in [(-.075,1.043),(.075,1.043),(0,.921)]:
        taper((x,y,-.713),(x,y,-.755),.089,.084,10,6)
        taper((x,y,-.755),(x,y,-.763),.062,.062,11,6)
    group('stir',(0,1.985,0))
    taper((0,.875,0),(0,2.167,0),.047,.046,2)
    crank(0,2.151,0,.225,.148,-.42)
    # Triangular brace between the stir shaft and the paddle.
    beam((0,1.376,0),(.39,1.505,0),.045,.049,8)
    taper((0,1.335,0),(0,1.424,0),.069,.069,10,8)
    beam((0,1.655,0),(.39,1.518,0),.068,.079,2)
    beam((.375,1.567,0),(.476,.919,0),.084,.143,2)
    rope(.38,1.456,0,.085,2)
    group('liquid',(0,1.18,0))
    # Planar UVs keep the surface smooth as the pot bubbles.
    vertices,triangles = parts.setdefault(part, ([], []))
    vertices.append((0,1.18,0,6.5/8,1-1.5/4))
    for i in range(16):
        x,z = sin(tau*i/16),cos(tau*i/16)
        vertices.append((.65*x,1.18,.65*z,(6.5+.46*x)/8,1-(1.5+.46*z)/4))
        triangles.append((0,i+1,(i+1)%16+1))
    for i in range(13):
        a,r = tau*i/13,.215+.113*(i%4)
        knob((r*sin(a),1.181,r*cos(a)),(.061,.035,.065),31 if i%3 else 15,5)
    group('embers',(0,.32,0))
    for i in range(15):
        a = tau*i/15
        taper((.444*sin(a),.32,.444*cos(a)),(.382*sin(a+.13),.534+.046*(i%4),.382*cos(a+.13)),
              .108,.015,30 if i%3 else 14,5,False)
    group('far')
    taper((0,0,0),(0,.263,0),.8,.75,5,10)
    taper((0,.528,0),(0,.92,0),.36,.735,27,10)
    taper((0,.92,0),(0,1.25,0),.735,.708,12,10)
    ring(0,1.28,0,.757,.077,.12,28,10)
    for s in [-1,1]:
        for t in [-1,1]:
            beam((s*1.26,.03,.82*t),(s*1.26,2.12,-.02*t),.173,.164,1)
    box((0,1.985,0),(2.91,.184,.194),2)
    box((0,1.665,0),(.099,.942,.1),2)
    box((0,1.035,0),(2.87,.112,.11),8)


def gear(c,r,n):
    # Interlocking pegged timber gears with an open hub.
    x,y,z = c
    ring(x,y+.06,z,r,.12,r*.25,2,n)
    taper((x,y-.105,z),(x,y+.11,z),.123,.106,18)
    ring(x,y+.124,z,.113,.059,.043,8,8)
    for i in range(n):
        angle = tau*(i+(.5 if n==8 else 0))/n
        u,v = X*cos(angle)+Z*sin(angle),Z*cos(angle)-X*sin(angle)
        block(c+u*(r+.046),u*.061,Y*.05,v*.057,20)
        if i%(n//4)==0:
            block(c+.437*r*u,u*.373*r,Y*.042,v*.064,1)
            taper(c+.865*r*u+.05*Y,c+.865*r*u+.082*Y,.027,.025,8,6)


def kneader():
    # A wide barrel, each stave bowed towards the iron hoops.
    group()
    for i in range(16):
        a = tau*i/16
        u,v = X*sin(a)+Z*cos(a),X*cos(a)-Z*sin(a)
        for lo,hi,r0,r1 in [(.117,.69,.697,.788),(.69,1.242,.788,.726)]:
            p = u*r0+Y*lo
            q = u*r1+Y*hi
            side = (q-p)*.5
            block((p+q)*.5,v*.137,side,u*.065,[2,21,1,0][i%4])
    ring(0,1.23,0,.728,1.055,.098,18,16)
    taper((0,.136,0),(0,.188,0),.714,.714,3,16)
    for y,r in [(.298,.806),(.971,.857),(1.187,.846)]:
        ring(0,y,0,r,.103,.077,8,16)
        for i in range(8):
            v = X*sin(tau*i/8)+Z*cos(tau*i/8)
            taper(Y*(y-.05)+v*(r-.018),Y*(y-.05)+v*(r+.025),.029,.02,10,6)
    ring(0,1.275,0,.803,.081,.166,2,16)
    for s in [-1,1]:
        box((0,.094,.45*s),(2.92,.18,.182),0)
        beam((s*1.36,.166,.45),(s*.985,.865,.21),.133,.151,2)
        box((s*.985,.194,0),(.217,.19,1.52),1)
        box((s*.985,.905,.21),(.19,1.452,.225),1)
        box((s*.985,1.498,.21),(.244,.134,.27),8)
        beam((s*.985,.32,-.581),(s*.985,1.07,.216),.136,.131,2)
        beam((s*.985,1.039,.212),(s*.527,1.459,.212),.127,.136,0)
        for i in range(3):
            box((s*.985,1.096+.05*i,.21),(.216,.041,.253),10+i%2)
    box((0,1.487,.21),(2.33,.168,.222),2)
    for x in [-.177,.765]:
        box((x,1.478,.21),(.228,.224,.275),8)
        knob((x,1.489,.065),(.048,.04,.03),11)
        # Lower bearing shoulder and an upper collar under the gear hub.
        taper((x,1.589,.21),(x,1.659,.21),.117,.091,10,8)
        taper((x,1.324,.21),(x,1.374,.21),.091,.117,10,8)
    # Grain-stalk carving.
    beam((0,.412,-.854),(0,.827,-.854),.03,.029,11)
    for i in range(3):
        for s in [-1,1]:
            y = .439+.116*i
            beam((0,y,-.855),(s*.121,y+.115,-.855),.066,.03,11)
    group('paddle',(-.177,1.779,.21))
    gear(np.array([-.177,1.779,.21]),.504,12)
    taper((-.177,.46,.21),(-.177,1.941,.21),.063,.069,1)
    for i in range(4):
        a = i*pi/2+.46
        v = X*cos(a)+Z*sin(a)
        p = np.array([-.177,1.169,.21])
        beam(p+.161*Y,p+v*.224,.051,.046,8)
        beam(p,p+v*.281,.078,.075,21)
        beam(p+v*.257,p+v*.277-Y*.676,.146,.078,2)
    group('gear',(.765,1.779,.21))
    # The 8-tooth driven gear starts half a tooth out of phase.
    gear(np.array([.765,1.779,.21]),.322,8)
    taper((.765,1.298,.21),(.765,1.964,.21),.056,.061,8)
    crank(.765,1.951,.21,.291,.196,-.83)
    group('dough',(0,1.046,0))
    taper((0,.821,0),(0,1.046,0),.693,.685,29,14)
    for j in range(7):
        a = tau*j/7
        knob((.428*sin(a),1.048,.43*cos(a)),(.223,.092,.19),29)
    group('far')
    for s in [-1,1]:
        box((0,.092,.45*s),(2.92,.176,.182),0)
        box((s*.985,.85,.21),(.19,1.52,.225),1)
    taper((0,.13,0),(0,1.231,0),.737,.805,1,12)
    ring(0,1.172,0,.826,.126,.051,8,12)
    ring(0,.319,0,.784,.126,.051,8,12)
    box((0,1.487,.21),(2.33,.168,.222),2)
    for x,r in [(-.177,.563),(.765,.365)]:
        box((x,1.483,.21),(.099,.888,.105),0)
        taper((x,1.715,.21),(x,1.83,.21),r,r,20,10)

def bench(rough=False):
    group()
    for j in range(5):
        box((0,.848,.254*(j-2)),(2.375,.144,.249),[2,1,21,2,1][j])
    for s in [-1,1]:
        box((s*.886,.739,0),(.202,.133,1.265),0)
        box((s*.886,.245,0),(.159,.153,1.155),0)
        for t in [-1,1]:
            beam((s*.96,.02,t*.51),(s*.852,.769,t*.46),.171,.17,1)
            box((s*.949,.095,t*.506),(.218,.115,.203),8)
            if rough:
                for i in range(3):
                    box((s*.894,.586+.043*i,t*.47),(.202,.038,.203),10+i%2)
            else:
                box((s*.897,.619,t*.47),(.207,.12,.208),8)
            beam((s*.92,.326,t*.464),(s*.47,.756,t*.464),.112,.12,2)
        box((0,.745,s*.486),(1.689,.129,.113),18)
        for t in [-1,1]:
            box((s*.916,.853,t*.501),(.139,.16,.211),8)
            knob((s*.917,.844,t*.608),(.038,.039,.024),11)
    for j in range(-1,2):
        box((0,.348,.23*j),(1.68,.104,.22),16+j%2)


def far_bench():
    group('far')
    box((0,.82,0),(2.375,.2,1.265),1)
    for s in [-1,1]:
        for t in [-1,1]:
            beam((s*.96,.02,t*.51),(s*.852,.769,t*.46),.171,.17,0)
    box((0,.312,0),(1.954,.13,.683),18)


def blade(x,z,y,flint):
    # A timber guillotine, iron guides and an exposed sharpened bevel.
    for s in [-1,1]:
        w = x+s*.444
        box((w,1.297,z),(.108,.771,.111),0)
        box((w,1.032,z),(.143,.209,.145),8)
        box((w,1.609,z),(.141,.126,.14),8)
        knob((w,1.61,z-.078),(.031,.031,.017),10)
        # Guide rods carry sliding shoes through the full 180 mm cutting stroke.
        box((w,1.333,z-.082),(.046,.421,.033),8)
        for height in (1.144,1.539):
            box((w,height,z-.077),(.082,.053,.077),10)
        beam((w,1.338,z),(w,.944,z+.359),.081,.087,2)
    box((x,1.662,z),(.997,.098,.122),2)
    box((x,1.655,z),(.163,.132,.168),8)
    group('knife',(x,y,z))
    box((x,1.279,z),(.798,.087,.094),2)
    box((x,1.454,z),(.074,.361,.082),0)
    # A hand grip ahead of the cutting edge transfers the stroke into a braced crosshead.
    for s in [-1,1]:
        beam((x,1.357,z),(x+.288*s,1.304,z),.043,.055,8)
        box((x+s*.427,1.279,z-.061),(.098,.103,.119),8)
        knob((x+s*.444,1.279,z-.124),(.027,.027,.018),11)
        beam((x+s*.151,1.279,z-.035),(x+s*.151,1.337,z-.196),.055,.059,8)
        taper((x+s*.118,1.337,z-.196),(x+s*.196,1.337,z-.196),.052,.047,10,7)
    taper((x-.123,1.337,z-.196),(x+.123,1.337,z-.196),.036,.036,2,8)
    for s in [-1,1]:
        box((x+s*.397,1.279,z),(.059,.114,.131),8)
        knob((x+s*.31,1.286,z-.052),(.026,.026,.019),11)
    box((x,(1.248+y)/2,z),(.712,1.248-y,.045),24 if flint else 8)
    for s in [-1,1]:
        face([(x-.356,y+.054,z+.024*s),(x+.356,y+.054,z+.024*s),
              (x+.356,y-.021,z),(x-.356,y-.021,z)],13 if not flint else 6,Z*s)
    group()


def prep():
    bench()
    # Lower shelf, flour crocks, a stack of plates and a rimmed ingredient tray.
    for x,k in [(-.574,20),(-.237,18)]:
        taper((x,.405,-.087),(x,.594,-.087),.132,.169,k,9)
        taper((x,.594,-.087),(x,.668,-.087),.169,.105,k,9)
        ring(x,.698,-.087,.115,.056,.023,11,9)
    for j in range(4):
        y = .409+j*.055
        taper((.388,y,-.109),(.388,y+.054,-.109),.172,.23,2 if j%2 else 21,9)
    box((-.534,.962,-.156),(1.054,.076,.783),18)
    for s in [-1,1]:
        box((-.534,.999,-.156+.378*s),(1.084,.063,.042),2)
        box((-.534+.515*s,.999,-.156),(.043,.061,.744),2)
    box((-.555,.958,.414),(1.214,.068,.357),0)
    for s in [-1,1]:
        box((-.555,1.013,.414+s*.166),(1.218,.102,.035),2)
        box((-.555+s*.586,1.013,.414),(.046,.102,.334),2)
    for i in range(8):
        x = -1.045+.137*i
        knob((x,1.061,.416+.048*cos(i)),(.101,.124,.105),[27,11,29,28][i%4])
    blade(-.534,-.151,1.027,False)
    # Rolling board and the guide slots for the rolling pin.
    box((.558,.968,-.17),(1.017,.094,.755),21)
    for s in [-1,1]:
        # Axle slides in a bronze pinned slot. Width clears both shoulders on the roller.
        rail = .558+s*.439
        box((rail,1.061,-.17),(.059,.145,.698),0)
        box((rail,1.131,-.17),(.062,.017,.448),8)
        box((rail,1.216,-.17),(.066,.022,.501),8)
        for stop in (-.224,.224):
            knob((rail,1.232,-.17+stop),(.026,.015,.025),11,6)
        for t in [-1,1]:
            box((.558+s*.439,1.132,-.17+t*.224),(.07,.151,.079),10)
    group('roller',(.558,1.172,-.17))
    taper((.195,1.172,-.17),(.921,1.172,-.17),.08,.08,2,10)
    taper((-.012,1.172,-.17),(1.129,1.172,-.17),.031,.031,0,8)
    for s in [-1,1]:
        x = .558+s*.332
        taper((x-.015,1.172,-.17),(x+.015,1.172,-.17),.083,.083,10,10)
        x = .558+s*.519
        taper((x-.047,1.172,-.17),(x+.047,1.172,-.17),.043,.043,2,7)
        for edge in (-1,1):
            taper((x+.035*edge,1.172,-.17),(x+.045*edge,1.172,-.17),.046,.046,10,7)
    group('dough',(.558,1.046,-.17))
    taper((.558,1.017,-.17),(.558,1.095,-.17),.336,.293,29,12)
    for i in range(4):
        knob((-.779+.165*i,1.059,-.356),(.085,.074,.124),[12,28][i%2])
    group()
    for i in range(2):
        x = .39+.453*i
        taper((x,.927,.422),(x,1.14,.422),.137,.178,2,10)
        ring(x,1.116,.422,.184,.056,.026,8,10)
        knob((x,1.151,.422),(.172,.134,.17),29 if i==0 else 11)
        beam((x,1.144,.422),(x+.116,1.434,.5),.043,.039,1)
    far_bench()
    box((-.53,.97,-.151),(1,.097,.744),18)
    for s in [-1,1]:
        box((-.534+s*.444,1.297,-.151),(.108,.771,.111),0)
    box((-.534,1.662,-.151),(.997,.098,.122),2)
    box((-.534,1.166,-.151),(.733,.245,.052),24)
    taper((.123,1.132,-.161),(.992,1.132,-.161),.083,.083,2,8)
    box((0,1.044,.407),(2.24,.261,.359),20)


def fish():
    bench(True)
    # A woven creel with a high handle. Two silver fish tails stick above its rim.
    x,z = -.835,-.012
    taper((x,.924,z),(x,1.432,z),.238,.321,21,12)
    for i in range(12):
        u = X*cos(tau*i/12)+Z*sin(tau*i/12)
        beam(np.array([x,.935,z])+.233*u,np.array([x,1.427,z])+.321*u,.038,.034,18)
    for i in range(6):
        y = .981+i*.087
        ring(x,y,z,.259+i*.015,.041,.028,10+i%2,12)
    ring(x,1.465,z,.348,.058,.071,2)
    taper((x,1.435,z),(x,1.441,z),.287,.287,3)
    for s in [-1,1]:
        beam((x,1.406,z+.317*s),(x,1.765,z+.213*s),.044,.046,2)
        beam((x,1.765,z+.213*s),(x,1.815,z),.044,.046,2)
        t = x+.142*s
        taper((t,1.433,z),(t+.042*s,1.628,z),.094,.043,24,7)
        for edge in [-1,1]:
            beam((t+.042*s,1.609,z),(t+.055*s+edge*.085,1.732,z),.062,.04,13)
    box((0,.968,-.137),(1.018,.093,.911),2)
    for i in range(6):
        x = -.332+i*.138
        beam((x,1.017,-.441),(x+.064,1.017,-.194),.007,.006,0)
    blade(0,-.063,1.036,True)
    # Whole fish resting on the side board, with fins, silver belly, eyes and tail.
    box((.846,.955,-.023),(.582,.071,1.036),18)
    for i in range(2):
        x = .733+i*.22
        taper((x,1.088,-.468),(x,1.088,-.299),.052,.117,24,8)
        taper((x,1.088,-.299),(x,1.088,.026),.117,.113,13,8,False)
        taper((x,1.088,.026),(x,1.088,.279),.113,.046,24,8)
        beam((x,1.176,-.317),(x,1.181,.062),.055,.04,8)
        for s in [-1,1]:
            knob((x+s*.071,1.122,-.392),(.024,.023,.023),9,5)
            beam((x,1.09,.247),(x+s*.088,1.091,.433),.08,.044,24)
        beam((x,1.148,-.121),(x,1.259,-.014),.047,.041,25)
    # Sloping chute and paired raised guides.
    d = np.array([0,-.31,-.55])
    n = unit(np.array([0,.55,-.31]))
    p = np.array([0,.969,-.565])
    block(p+d*.5, X*.294, d*.516, n*.028,0)
    for s in [-1,1]:
        block(p+d*.5+X*.268*s+n*.039, X*.034, d*.531, n*.065,2)
        box((s*.707,.539,-.251),(.315,.276,.328),21)
        ring(s*.707,.639,-.251,.235,.041,.028,8,8)
    group('fillet',(0,1.032,-.555))
    block(p+n*.084,X*.152,d*.126,n*.042,28)
    for i in range(3):
        block(p+n*.129+d*.058*(i-1),X*.118,d*.012,n*.006,29)
    far_bench()
    box((0,.962,-.113),(1.054,.083,.725),2)
    for s in [-1,1]:
        box((s*.444,1.297,-.063),(.108,.771,.111),0)
    box((0,1.662,-.063),(.997,.098,.122),2)
    box((0,1.166,-.063),(.733,.245,.052),24)
    block(p+d*.5,X*.294,d*.516,n*.04,0)
    taper((-.835,.924,0),(-.835,1.455,0),.238,.334,21,9)
    box((.846,1.055,-.023),(.456,.192,.756),13)


def bake(name):
    with (RES/(name+'.mesh')).open('wb') as f:
        f.write(struct.pack('<ii',1,len(parts)))
        for key,(vertices,faces) in parts.items():
            local = np.array(vertices)
            local[:,:3] -= origin(key)
            assert len(vertices)<65536 and np.isfinite(local).all()
            assert np.max(np.asarray(faces))<len(vertices)
            f.write(struct.pack('<B',len(key))+key.encode()+struct.pack('<i',len(vertices)))
            f.write(np.asarray(local,dtype='<f4').tobytes())
            f.write(struct.pack('<i',len(faces)*3))
            f.write(np.asarray(faces,dtype='<u2').tobytes())
    print(name, {k:len(f) for k,(_,f) in parts.items()})


# The same orthographic, nearest-texel rasterizer as the foundry hammer icon,
# framing each model from its actual extents. Only the kettle adds firelight.
def render(size,name):
    look=unit(np.array([.407,.55,-1]))
    right=unit(np.cross(look,Y))
    rotation=np.stack([right,np.cross(right,look),look],axis=1)
    light=unit(np.array([-.49,.9,-.62]))
    depth=np.full((size,size),-np.inf)
    out=np.zeros((size,size,4),np.uint8)
    points = np.concatenate([np.asarray(v)[:,:3] for k,(v,f) in parts.items() if k!='far']) @ rotation
    extent = max(np.ptp(points[:,:2],axis=0))*1.098
    middle = (points.max(0)+points.min(0))*.5
    for key,(verts,faces) in parts.items():
        if key=='far': continue
        v=np.array(verts)
        p=v[:,:3]
        screen=(p@rotation-middle)*[size/extent,-size/extent,1]+[size/2,size/2,0]
        for indices in np.asarray(faces):
            a,b,c=screen[indices]
            u,vv=b-a,c-a
            det=u[0]*vv[1]-u[1]*vv[0]
            if det<=1e-7: continue
            x0,y0=np.maximum(0,np.floor(screen[indices,:2].min(0))).astype(int)
            x1,y1=np.minimum(size,np.ceil(screen[indices,:2].max(0))+1).astype(int)
            y,x=np.ogrid[y0:y1,x0:x1]
            s=((x-a[0])*vv[1]-(y-a[1])*vv[0])/det
            t=((y-a[1])*u[0]-(x-a[0])*u[1])/det
            d=a[2]+u[2]*s+vv[2]*t
            buf=depth[y0:y1,x0:x1]
            mask=(s>=-1e-6)&(t>=-1e-6)&(s+t<=1.000001)&(d>buf)
            if not mask.any(): continue
            buf[mask]=d[mask]
            weights=np.stack([1-s[mask]-t[mask],s[mask],t[mask]],axis=1)
            uv=weights@v[indices,3:]
            rgb=atlas[((1-uv[:,1])*128).astype(int),(uv[:,0]*256).astype(int)]
            p0,p1,p2=p[indices]
            normal=unit(np.cross(p1-p0,p2-p0))
            dist=np.sum((weights@p[indices]-[0,.445,-.344])**2,axis=1)
            glow=np.exp(-dist*2.01)[:,None] if name=='kettle' else 0.
            color=rgb*(.64+.70*max(0,normal@light)+.14*normal[1])+glow*np.array([112,42,7])
            if key.startswith('embers@'): color=rgb*1.22+[70,12,0]
            out[y0:y1,x0:x1][mask]=np.column_stack([np.clip(color,0,255),np.full(len(color),255)])
    return Image.fromarray(out)

def main():
    size = 900
    sheet = Image.new('RGB',(size*2,size*2))
    y,x=np.ogrid[-.5:.5:size*1j,-.5:.5:size*1j]
    for i,build in enumerate((kettle,kneader,prep,fish)):
        name = build.__name__
        parts.clear()
        build()
        fit(name)
        bake(name)
        model = render(size,name)
        model.resize((128,128),Image.Resampling.LANCZOS).save(RES/(name+'.png'))
        ground = model.getbbox()[3]/size-.558
        background=np.array([16,23,28])+np.exp(-6*(x*x+y*y))[:,:,None]*[65,79,77]
        background*=1-.79*np.exp(-((y-ground)**2*167+x*x*13))[:,:,None]
        tile = Image.fromarray(background.astype(np.uint8))
        tile.paste(model,mask=model)
        sheet.paste(tile,(i%2*size,i//2*size))
    if len(sys.argv)>1:
        sheet.resize((1440,1440),Image.Resampling.LANCZOS).save(sys.argv[1])


if __name__ == '__main__':
    main()
