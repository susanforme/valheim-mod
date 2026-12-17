"""Bake the vaulted stone foundry, oak atlas and hammer icon. Run with Python, NumPy and Pillow."""
from pathlib import Path
import struct
import sys
from math import sin, cos, pi
import numpy as np
from PIL import Image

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
    for v,(u,w) in zip(p,[(1,1),(31,1),(31,31),(1,31)]):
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

# Rough rubble plinth and a raised bed of furnace stones.
for z in [-.7,-.22,.26,.74]:
    for i in range(5):
        h=rng.uniform(.31,.38)
        box((-.6*2+.6*i,h/2,z),(.59,h,.471),int(rng.choice([4,5,6,24,25])))
for i in range(10):
    a=i*2*pi/10
    block((.48*cos(a),.49,.48*sin(a)),np.array([-sin(a),0,cos(a)])*.145,Y*.14,
          np.array([cos(a),0,sin(a)])*.12,4+i%3)
taper((0,.51,0),(0,.58,0),.42,.39,9,10)
# A barrel vault constructed from wedge-shaped stones, sharing the same profile
# in both LODs. The central opening leaves the pivot and pouring arc unobstructed.
def vault(count, detailed):
    for i in range(count):
        centre = (i+.5)*pi/count
        gap = .006 if detailed else 0
        a,b = i*pi/count+gap, (i+1)*pi/count-gap
        key = i==count//2
        outside = 1.205 + (.067 if key else rng.uniform(-.02,.02) if detailed else 0)
        inside = .799 - (.047 if key else 0)
        def point(angle,r,z):
            return np.array([cos(angle)*r,1.414+sin(angle)*r,z])
        def shell(z0,z1,k):
            f,g = [point(a,inside,z0),point(b,inside,z0)], [point(a,outside,z0),point(b,outside,z0)]
            dz = Z*(z1-z0)
            outward = X*cos(centre)+Y*sin(centre)
            edge = Y*cos(centre)-X*sin(centre)
            quad = [f[0],f[1],g[1],g[0]]
            face(quad,k,-Z)
            face([v+dz for v in quad],k,Z)
            for u,v,n in [(f[0],f[1],-outward),(g[0],g[1],outward),(f[0],g[0],-edge),(f[1],g[1],edge)]:
                face([u,v,v+dz,u+dz],k,n)
        if detailed:
            shell(-.833 if key else -.76+rng.uniform(-.018,.018),-.373,6 if key else (5,24,6,25)[i%4])
            shell(-.365,.365,(24,5,4)[i%3])
            shell(.373,.854,(5,24,6)[i%3])
        else:
            shell(-.755,.836,5 if i%2 else 24)

vault(11,True)
# Soot-dark, stepped rear lining.
for i in range(4):
    box((0,.56+.285*i,.7),(1.659,.28,.258),7 if i%2 else 26)
box((0,1.693,.7),(1.614,.325,.258),7)
box((0,1.992,.7),(1.19,.305,.258),26)
box((0,2.185,.7),(.72,.109,.258),7)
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
            box((x,.53+.275*j,.395*t+.05),(.518-.028*j,.269,.782),[24,5,4][(t+j)%3])
    box((x,1.266,.05),(.545,.131,1.663),6)
    box((x,1.375,.05),(.476,.096,1.629),24)
    box((s*1.261,.563,.049),(.259,.37,1.73),4)
    box((s*1.259,.806,.045),(.249,.11,1.691),5)
    # Bronze studs and iron side straps.
    for t in [-1,1]:
        box((s*1.226,1.218,t*.464),(.08,.582,.147),8)
        for y in [1.025,1.399]:
            taper((s*1.249,y,t*.464),(s*1.309,y,t*.464),.052,.036,10,6)
    taper((s*.495,1.52,0),(s*1.336,1.52,0),.066,.068,8)
    for r,inner,outer,k in [(.197,.69,.867,8),(.152,.645,.725,10),
                            (.214,1.155,1.273,8),(.153,1.271,1.326,10)]:
        taper((s*inner,1.52,0),(s*outer,1.52,0),r,r,k,10)
    # Two open stone troughs. Dark recessed panels contrast with 2 copper / 1 tin.
    x=.91*s
    box((x,.462,-.74),(.833,.188,.772),4)
    box((x,.68,-.757),(.778,.265,.694),24)
    box((x,.823,-.738),(.696,.087,.604),9)
    for t in [-1,1]:
        box((x+.351*t,.794,-.757),(.106,.315,.769),5)
        box((x+.351*t,.959,-.751),(.134,.075,.818),6)
        box((x,.781,-.756+t*.332),(.622,.299,.099),5)
        box((x,.93,-.752+t*.342),(.643,.078,.107),6)
    box((x,.681,-1.136),(.659,.319,.056),8)
    box((x,.681,-1.169),(.541,.249,.034),9)
    for t in [-1,1]:
        for y in [.582,.776]:
            taper((x+t*.29,y,-1.156),(x+t*.29,y,-1.195),.022,.018,10,5)
    for q in ([-.115,.115] if s<0 else [0]):
        ingot((x+q,.617,-1.183),.19,.121,.069,12 if s<0 else 13)
    part='copper' if s<0 else 'tin'
    for dx,dy in [(-.149,0),(.149,0),(0,.129)]:
        ingot((x+dx,.872+dy,-.73),.282,.132,.45,12 if s<0 else 13)
    part='frame'

# The wooden grip is the only timber in the stone enclosure.
beam((1.34,1.522,0),(1.34,1.137,-.351),.078,.063,8)
taper((1.318,1.143,-.35),(1.531,1.143,-.35),.055,.063,2)
taper((1.51,1.143,-.35),(1.546,1.143,-.35),.065,.065,10)
# Casting trough, front rim and black interior.
box((0,.37,-.845),(.615,.11,.71),9)
for s in [-1,1]:
    box((s*.277,.442,-.845),(.066,.124,.74),8)
    box((0,.442,-.845+s*.335),(.5,.124,.07),8)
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
taper((0,1.264,-.44),(0,.49,-.736),.069,.037,15,7)
ingot((0,.425,-.835),.42,.105,.533,14)

# A single static far mesh. No inventory variants, moving parts or emissive surfaces.
part='far'
box((0,.18,0),(3,.36,1.92),5)
box((0,.54,0),(1.25,.36,1),4)
vault(7,False)
box((0,1.163,.694),(1.598,1.542,.265),7)
box((0,1.994,.694),(.967,.36,.265),7)
box((0,1.524,0),(2.624,.158,.162),8)
for s in [-1,1]:
    box((s*1.026,.87,.05),(.515,1.095,1.58),24)
    box((s*1.023,1.264,.05),(.562,.138,1.649),6)
    box((s*.91,.667,-.755),(.797,.583,.759),5)
    box((s*.91,.686,-1.142),(.536,.251,.048),8)
    for q in ([-.115,.115] if s<0 else [0]):
        box((s*.91+q,.682,-1.177),(.175,.118,.04),12 if s<0 else 13)
taper((0,.96,0),(0,1.52,0),.26,.463,23,8)
taper((0,1.45,0),(0,1.56,0),.486,.486,10,8)
box((0,.417,-.84),(.61,.132,.75),8)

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
