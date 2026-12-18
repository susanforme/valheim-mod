"""Shared geometry and low-resolution material mapping for workshop equipment."""
from math import cos, sin, tau
import numpy as np


def hearth(face, count, outer, inner, base, height):
    up = np.array([0, 1, 0])
    # Every wedge reuses both boundary profiles, including the closing edge.
    profiles = []
    for i in range(count):
        angle = tau*i/count
        radial = np.array([cos(angle), 0, sin(angle)])
        foot = up*base
        top = foot + up*(height + .008*(i % 3))
        profiles.append((foot + outer*radial, top + outer*radial,
                         top + inner*radial, foot + inner*radial))
    for i, (a,b,c,d) in enumerate(profiles):
        e,f,g,h = profiles[i-1]
        out = (a+e)*[1,0,1]
        k = 4+i%3
        face([a,b,f,e],k,out)
        face([b,c,g,f],k,up)
        face([c,d,h,g],k,-out)
        face([d,a,e,h],k,-up)

def tile_uv(p, k):
    """Keep square pixels on narrow beams, stones and straps. Grain follows the longer edge."""
    a = np.linalg.norm(p[1]-p[0])
    b = np.linalg.norm(p[2]-p[1])
    scale = min(32, 30/max(a,b))
    w,h = max(1, a*scale), max(1, b*scale)
    # Vary the crop without changing it across rebakes or crossing a swatch edge.
    u,v = (np.abs(p[0,:2]*3.71) % 1) * [30-w,30-h] + 1
    if b > a and k in (0,1,2,3,16,17,18,19,20,21):
        return [(v,u),(v,u+w),(v+h,u+w),(v+h,u)]
    return [(u,v),(u+w,v),(u+w,v+h),(u,v+h)]
