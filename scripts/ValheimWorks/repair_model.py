"""Bake the repair bench, static far mesh and build icon using the workshop atlas."""
from pathlib import Path
import sys
import numpy as np
from PIL import Image
from workshop_models import X, Y, Z, group, face, block, box, beam, taper, unit, bake, render, RES


def frame(far):
    # Full two-metre skid ends keep all four grid snap corners on the floor.
    for s in (-1, 1):
        x = s*.87
        box((x,.06,0),(.26,.12,1),3)
        if far:
            box((x,.425,0),(.18,.61,.81),1)
            continue
        box((x,.154,0),(.21,.068,.91),2)
        for h in (-1,1):
            z = .345*h
            box((x,.46,z),(.18,.56,.18),1)
            for y in (.23,.659):
                box((x,y,z),(.198,.081,.198),26)
                taper((x,y,z+h*.097),(x,y,z+h*.11),.026,.019,11,6)
            beam((x,.34,z),(s*.51,.713,z),.1,.105,0)
        box((x,.701,0),(.226,.084,.93),3)
    if far:
        box((0,.8,0),(1.98,.16,.97),2)
        box((0,.29,0),(1.62,.08,.78),0)
        return
    for i in (-1,0,1):
        box((0,.29,i*.248),(1.61,.081,.24),0 if i else 1)
        box((0,.80,i*.327),(1.976,.16,.321),2 if i else 1)
    for s in (-1,1):
        box((s*.865,.803,0),(.093,.179,.99),26)
        for z in (-.39,.39):
            taper((s*.865,.89,z),(s*.865,.906,z),.032,.023,11,6)
        box((0,.679,.36*s),(1.57,.11,.12),3)
    # Stock stored on the lower shelf.
    for i in range(3):
        for j in range(3-i):
            x = .225 + .18*j + .09*i
            taper((x,.415+i*.143,-.32+.034*j),(x,.415+i*.143,.32),.089,.083,1+j%2,7)


def anvil(far):
    # Forged waist with a flared foot, hard face, heel and tapered bick.
    x,z = -.32,.105
    box((x,.917,z),(.56,.074,.396),26)
    if not far:
        for y,h,w,d,k in [(.954,.068,.44,.331,8),(1.022,.073,.31,.204,26),(1.095,.065,.30,.197,26)]:
            for s in (-1,1):
                beam((x+s*w*.32,y,z),(x+s*(w*.32+(.059 if y<1 else -.055)),y-h,z),.104,d,k)
        for s in (-1,1):
            for h in (-1,1):
                taper((x+s*.236,.954,z+h*.147),(x+s*.236,.981,z+h*.147),.029,.023,10,6)
    box((x,1.021,z),(.244,.174,.195),8)
    if far:
        box((x+.055,1.169,z),(.60,.18,.34),24)
        taper((x-.227,1.176,z),(x-.581,1.235,z),.09,.014,24,5)
        return
    box((x+.02,1.111,z),(.448,.113,.289),26)
    box((x+.055,1.188,z),(.596,.104,.331),24)
    box((x+.055,1.248,z),(.605,.025,.342),13)
    taper((x-.227,1.183,z),(x-.581,1.235,z),.102,.014,24,8)
    if not far:
        box((x+.29,1.262,z),(.053,.006,.053),9)
        for s in (-1,1):
            # Brass strips on the leather chisel holster.
            box((-.727,.939,s*.21),(.128,.111,.092),17)
            box((-.727,.965,s*.21),(.131,.023,.097),11)
            for j in (-1,1):
                a=np.array([-.727+.029*j,.99,s*.21])
                b=a+Y*(.126+.04*j)+X*.033*j
                taper(a,b,.02,.019,24,5)
                taper(b,b+Y*.017,.025,.024,13,5)


def grindstone(far):
    x,y=.535,1.247
    n=8 if far else 16
    if far:
        taper((x,y,-.135),(x,y,.135),.335,.335,6,n)
        for s in (-1,1):
            box((x,1.076,s*.189),(.155,.392,.104),2)
        taper((x,y,-.279),(x,y,.279),.086,.086,11,6)
        return
    for h in (-1,1):
        z=h*.194
        box((x,.919,z),(.634,.074,.117),3)
        for s in (-1,1):
            beam((x+s*.234,.936,z),(x+s*.025,y,z),.085,.088,2)
    taper((x,y,-.118),(x,y,.118),.335,.335,5,n)
    for h in (-1,1):
        taper((x,y,h*.118),(x,y,h*.137),.335,.308,6,n)
        taper((x,y,h*.137),(x,y,h*.147),.162,.155,8,n)
    taper((x,y,-.304),(x,y,.277),.08,.08,10,8)
    for h in (-1,1):
        taper((x,y,h*.231),(x,y,h*.262),.103,.091,11,8)
    end=(x+.142,y-.136,-.294)
    beam((x,y,-.294),end,.053,.05,26)
    taper((x,y,-.315),(x,y,-.333),.045,.04,13,6)
    taper(end,(end[0],end[1],-.474),.029,.039,20,7)
    taper((end[0],end[1],-.466),(end[0],end[1],-.487),.04,.037,11,7)


def apron(far):
    x=-.256
    box((x,.886,-.303),(.48,.012,.367),22)
    box((x,.649,-.491),(.48,.482,.012),22)
    if far: return
    for s in (-1,1):
        box((x+s*.202,.649,-.498),(.018,.482,.003),11)
        box((x+s*.202,.894,-.298),(.018,.004,.355),11)
    for y in (.437,.471):
        box((x,y,-.498),(.41,.014,.003),11)
    # A diagonal hammer mark, with non-overlapping brass inlay.
    grip, head = .6*X+.8*Y, .8*X-.6*Y
    center = np.array([x-.009,.657,-.498])
    for u,v,w,h in [(0,-.022,.044,.165),(0,.099,.162,.077),(-.1,.099,.038,.102),
                    (.1,.099,.038,.102),(0,-.121,.071,.033)]:
        block(center+head*u+grip*v,head*w*.5,grip*h*.5,Z*.0015,15)


def hammer():
    a=np.array([-.55,.954,-.26])
    u=unit(np.array([1.,-.068,-.13]))
    v=unit(np.cross(u,Y))
    w=np.cross(v,u)
    taper(a-u*.117,a+u*.80,.034,.028,20,8)
    taper(a+u*.52,a+u*.805,.037,.041,18,8)
    for d in (.51,.79):
        taper(a+u*d,a+u*(d+.027),.043,.043,11,8)
    block(a,u*.091,w*.071,v*.121,26)
    block(a,u*.033,w*.077,v*.124,10)
    for s in (-1,1):
        block(a+v*.132*s,u*.081,w*.066,v*.016,13)


def main():
    for far in (False,True):
        group('far' if far else 'bench')
        frame(far)
        anvil(far)
        grindstone(far)
        apron(far)
        if not far: hammer()
    bake('repair')
    image = render(896,'repair')
    image.resize((128,128),Image.Resampling.LANCZOS).save(RES/'repair.png')
    if len(sys.argv)>1:
        path=Path(sys.argv[1])
        path.parent.mkdir(parents=True,exist_ok=True)
        image.save(path)


if __name__ == '__main__':
    main()
