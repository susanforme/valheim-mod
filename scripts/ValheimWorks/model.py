"""Bake the vaulted stone foundry, oak atlas and hammer icon. Run with Python, NumPy and Pillow."""
from pathlib import Path
import struct
import sys
from math import sin, cos, pi
import numpy as np
from PIL import Image
from mesh_tools import hearth, tile_uv

ROOT = Path(__file__).resolve().parents[2] / 'src/ValheimWorks'
RES = ROOT / 'Resources'
rng = np.random.default_rng(401)
# Each 32px swatch is padded by a half texel. The in-game material uses nearest filtering.
palette = ['754831','985d32','ac7340','4f3223', '514b45','766b5a','948571','3f3937',
           '4c4846','282426','957045','d69c54', 'ca6038','c1bcb6','ffa128','ffe492',
           '774021','633522','513122','34221e', 'b27a3d','79522e','c64e1a','39302e',
           '656056','534a40','383539','934820','e59061','f1dfc7','ff7616','ffce45']
atlas = np.zeros((128,256,3),dtype='uint8')
for k,col in enumerate(palette):
    base = np.frombuffer(bytes.fromhex(col),np.uint8).astype(float)
    shade = rng.normal(0,.065,(32,32))
    if k in [0,1,2,3,16,17,18,19,20,21]:
        shade += rng.normal(0,.13,(32,1))
        for j in range(32):
            a,b=rng.integers(0,32,2)
            shade[a,b:b+rng.integers(3,20)] += rng.choice([-.28,.15])
    else:
        shade += np.repeat(np.repeat(rng.normal(0,.09,(8,8)),4,axis=1),4,axis=0)
    y,x=32*(k//8),32*(k%8)
    atlas[y:y+32,x:x+32] = np.clip(base*(1+shade[:,:,None]),0,255)
# The atlas is shared with workshop_models.py. Preserve the existing file on rebake.
if not (RES/'oak.png').exists():
    Image.fromarray(atlas).save(RES/'oak.png')
else:
    atlas = np.array(Image.open(RES/'oak.png').convert('RGB'))

parts={k:([],[]) for k in ['frame','wood','stone','pot','melt','embers','stream','copper','tin','far']}
part='frame'
X,Y,Z=np.eye(3)
def unit(x):
    return x/np.linalg.norm(x)

def face(positions,k,normal):
    group=part
    if part=='frame':
        if k in (4,5,6,24,25): group='stone'
        if k in (1,2): group='wood'
    vertices,triangles=parts[group]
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

def band(y,r,t,w,k,n=12):
    def p(i,R,H):return (R*cos(2*pi*i/n),H,R*sin(2*pi*i/n))
    for i in range(n):
        j=i+1
        face([p(i,r,y),p(j,r,y),p(j,r-w,y),p(i,r-w,y)],k,Y)
        face([p(i,r,y),p(j,r,y),p(j,r,y-t),p(i,r,y-t)],k,p(i,1,0))

def ingot(c,w,h,d,k):
    x,y,z=c
    # Cast bars have a wider foot, a raised lip and a bright top plane.
    b=np.array([[-1,0,-1],[1,0,-1],[1,0,1],[-1,0,1]])*[w/2,0,d/2]
    for i in range(4):
        a,j=b[i-1],b[i]
        face([a+c,j+c,j*.82+c+h*Y,a*.82+c+h*Y],k,a+j)
    face([p*.82+c+h*Y for p in b],{12:28,13:29}.get(k,k),Y)

# Six joined 1 m flagstones. A single continuous bed carries the pillars and hearth.
box((0,.035,0),(3,.07,2),25)
for z in [-.5,.5]:
    for i in range(3):
        k = [5,24,6][i if z>0 else 2-i]
        base = np.array([[-1,0,-1],[1,0,-1],[1,0,1],[-1,0,1]])*.5
        centre = np.array([i-1,.328,z])
        for j in range(4):
            a,b = base[j-1],base[j]
            face([centre+a,centre+b,centre+b-.258*Y,centre+a-.258*Y],k,a+b)
            face([centre+a,centre+b,centre+.94*b+.032*Y,centre+.94*a+.032*Y],k,a+b+Y)
        face(centre+.94*base+.032*Y,k,Y)
hearth(face, 10, .605, .36, .35, .246)
taper((0,.36,0),(0,.58,0),.42,.39,9,10)

# Shared cross sections close the vault across its entire depth. Shallow bevels
# give the joints relief without opening sight lines between individual stones.
def vault(count, detailed):
    profiles = []
    for i in range(count):
        key = i == count//2
        for t in ([0,.075,.925] if detailed else [0]):
            angle = (i+t)*pi/count
            radial = X*cos(angle)+Y*sin(angle)
            def point(r,z):
                return Y*1.414 + radial*r + Z*z
            radius = (1.275 if key else 1.218) if t else 1.195
            front = (-.836 if key else -.79) if t else -.755
            inside = .752 if key and t else .795
            profiles.append([point(inside,front),point(radius,front),point(radius,.86),point(inside,.86)])
    profiles.append([np.array([-v[0],v[1],v[2]]) for v in profiles[0]])
    for i,(a,b,c,d) in enumerate(profiles[:-1]):
        e,f,g,h = profiles[i+1]
        out = (a+e-Y*2.828)*[1,1,0]
        j = i//3 if detailed else i
        k = 6 if j==count//2 else (5,24,6,25)[j%4]
        face([a,b,f,e],k,-Z)
        face([b,c,g,f],k,out)
        face([c,d,h,g],k,Z)
        face([d,a,e,h],4,-out)
    for section in (profiles[0],profiles[-1]):
        face(section,4,-Y)

vault(11,True)
# Solid backing behind the crucible from the base to the crown.
box((0,.96,.707),(1.68,1.22,.284),7)
box((0,1.693,.7),(1.614,.325,.258),7)
box((0,1.992,.7),(1.26,.305,.258),26)
box((0,2.185,.7),(.78,.15,.258),7)
# Inset, forged bronze lozenge on the projecting keystone.
for s in [-1,1]:
    beam((0,2.223,-.846),(s*.107,2.394,-.846),.043,.039,10)
    beam((s*.107,2.394,-.846),(0,2.565,-.846),.043,.039,11)
    beam((s*.143,2.32,-.857),(s*.235,2.463,-.783),.036,.032,10)
beam((0,2.142,-.874),(0,2.578,-.874),.027,.032,11)
for s in [-1,1]:
    # Broad stone springers and iron bearing caps seat the tilting crucible.
    x=1.016*s
    for j in range(3):
        for t in [-1,1]:
            box((x,.50+.28*j,.405*t+.045),(.518-.028*j,.28,.81),[24,5,4][(t+j)%3])
    box((x,1.266,.05),(.545,.14,1.663),6)
    box((x,1.375,.05),(.476,.096,1.64),24)
    box((s*1.261,.553,.049),(.259,.394,1.73),4)
    box((s*1.259,.806,.045),(.249,.12,1.691),5)
    # Bronze studs and iron side straps.
    for t in [-1,1]:
        box((s*1.226,1.218,t*.464),(.08,.582,.147),8)
        for y in [1.025,1.399]:
            taper((s*1.249,y,t*.464),(s*1.309,y,t*.464),.052,.036,10,6)
    taper((s*.495,1.52,0),(s*1.336,1.52,0),.066,.068,8)
    for r,inner,outer,k in [(.197,.69,.867,8),(.152,.645,.725,10),
                            (.214,1.155,1.273,8),(.153,1.271,1.326,10)]:
        taper((s*inner,1.52,0),(s*outer,1.52,0),r,r,k,10)
    # Pier returns and bronze brackets carry a single shared charging shelf.
    box((s*1.017,.61,-.82),(.57,.5,.19),5)
    beam((s*.96,.482,-.863),(s*.606,.758,-.863),.087,.085,10)
    box((s*.808,.76,-.82),(.12,.272,.289),8)
    taper((s*.81,.796,-.96),(s*.81,.796,-.989),.054,.042,11,6)
box((0,.777,-.805),(1.585,.126,.295),9)
box((0,.78,-.951),(1.512,.194,.045),8)
for y in (.687,.872):
    box((0,y,-.958),(1.58,.034,.057),10)
for x,k in [(-.292,12),(-.053,12),(.29,13)]:
    ingot((x,.719,-.981),.196,.118,.036,k)
part='copper'
for x in (-.286,-.052):
    ingot((x,.841,-.794),.215,.126,.222,12)
part='tin'
ingot((.286,.841,-.794),.215,.126,.222,13)
part='frame'

# The wooden grip is the only timber in the stone enclosure.
beam((1.34,1.522,0),(1.34,1.137,-.351),.078,.063,8)
taper((1.318,1.143,-.35),(1.48,1.143,-.35),.055,.063,2)
taper((1.46,1.143,-.35),(1.50,1.143,-.35),.065,.065,10)
# Casting trough, front rim and black interior.
box((0,.37,-.727),(.615,.11,.54),9)
for s in [-1,1]:
    box((s*.277,.442,-.727),(.066,.124,.54),8)
    box((0,.442,-.727+s*.23),(.5,.124,.07),8)
part='pot'
for y,Y2,r,r2,k in [(-.565,-.45,.225,.355,9),(-.45,-.27,.355,.425,8),(-.27,.035,.425,.448,23)]:
    taper((0,y,0),(0,Y2,0),r,r2,k,12,False)
band(.055,.482,.102,.095,10)
band(-.351,.421,.064,.049,8)
taper((0,-.014,0),(0,.006,0),.397,.397,9,12)
for i in range(12):
    a=2*pi*(i+.5)/12
    box((.47*cos(a),.003,.47*sin(a)),(.047,.042,.047),11)
for s in [-1,1]:
    taper((.413*s,0,0),(.565*s,0,0),.101,.082,8)
    box((s*.555,0,0),(.045,.084,.084),10)
box((0,.021,-.492),(.178,.078,.165),10)
part='melt'
taper((0,.017,0),(0,.025,0),.395,.395,15,12)
part='embers'
for i in range(13):
    a=i*2*pi/13
    taper((.34*cos(a),.58,.34*sin(a)),(.27*cos(a),.74+(i%4)*.044,.27*sin(a)),.093,.027,14 if i%3 else 30,5)
part='stream'
taper((0,1.264,-.44),(0,.49,-.617),.069,.037,15,7)
ingot((0,.425,-.717),.42,.105,.369,14)

# A single static far mesh. No inventory variants, moving parts or emissive surfaces.
part='far'
box((0,.18,0),(3,.36,2),5)
box((0,.54,0),(1.25,.36,1),4)
vault(7,False)
box((0,1.163,.694),(1.598,1.542,.265),7)
box((0,1.994,.694),(.967,.36,.265),7)
box((0,1.524,0),(2.624,.158,.162),8)
for s in [-1,1]:
    box((s*1.026,.87,.05),(.515,1.095,1.58),24)
    box((s*1.023,1.264,.05),(.562,.138,1.649),6)
box((0,.777,-.82),(1.66,.202,.32),8)
for x,k in [(-.292,12),(-.053,12),(.29,13)]:
    box((x,.775,-.983),(.196,.118,.033),k)
taper((0,.96,0),(0,1.52,0),.26,.463,23,8)
taper((0,1.45,0),(0,1.56,0),.486,.486,10,8)
box((0,.417,-.72),(.61,.132,.55),8)

with (RES/'foundry.mesh').open('wb') as f:
    f.write(struct.pack('<ii',1,len(parts)))
    for key,(vertices,faces) in parts.items():
        assert len(vertices)<65536 and np.isfinite(vertices).all()
        f.write(struct.pack('<B',len(key))+key.encode()+struct.pack('<i',len(vertices)))
        f.write(np.asarray(vertices,dtype='<f4').tobytes())
        f.write(struct.pack('<i',len(faces)*3))
        f.write(np.asarray(faces,dtype='<u2').tobytes())
print('triangles', {k:len(f) for k,(_,f) in parts.items()})

# Rasterize the actual triangles and UVs for the hammer menu and optional model preview.
def render(size):
    look=unit(np.array([.35,.25,-1]))
    right=unit(np.cross(look,Y))
    rotation=np.stack([right,np.cross(right,look),look],axis=1)
    light=unit(np.array([-.49,.9,-.62]))
    depth=np.full((size,size),-np.inf)
    out=np.zeros((size,size,4),np.uint8)
    for key,(verts,faces) in parts.items():
        if key=='far': continue
        v=np.array(verts)
        p=v[:,:3]
        if key in ('pot','melt'):
            a=-34*pi/180
            p=p@np.array([[1,0,0],[0,cos(a),sin(a)],[0,-sin(a),cos(a)]])+[0,1.52,0]
        screen=(p-[0,1.31,0])@rotation*[size/3.74,-size/3.74,1]+[size/2,size/2,0]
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
            dist=np.sum((weights@p[indices]-[0,.87,-.53])**2,axis=1)
            glow=np.exp(-dist*1.75)[:,None]
            color=rgb*(.64+.70*max(0,normal@light)+.14*normal[1])+glow*[122,52,9]
            if key in ('embers','melt','stream'): color=rgb*1.22+[70,12,0]
            out[y0:y1,x0:x1][mask]=np.column_stack([np.clip(color,0,255),np.full(len(color),255)])
    return Image.fromarray(out)

size=1280
model=render(size)
model.resize((128,128),Image.Resampling.LANCZOS).save(RES/'foundry.png')
y,x=np.ogrid[-.5:.5:size*1j,-.5:.5:size*1j]
background=np.array([16,23,28])+np.exp(-6*(x*x+y*y))[:,:,None]*[65,79,77]
background*=1-.79*np.exp(-((y-.359)**2*167+x*x*13))[:,:,None]
preview=Image.fromarray(background.astype(np.uint8))
preview.paste(model,mask=model)
if len(sys.argv)>1:
    preview.resize((960,960),Image.Resampling.LANCZOS).save(sys.argv[1])
