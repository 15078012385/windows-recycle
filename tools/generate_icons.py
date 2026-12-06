from PIL import Image, ImageDraw as D, ImageFilter
from pathlib import Path
import random,math
W=256
def metal(im,box,r,stops,axis='x',grain=0):
    mask=Image.new('L',(W,W))
    D.Draw(mask).rounded_rectangle(box,r,fill=255)
    layer=Image.new('RGB',(W,W))
    pix=layer.load(); rng=random.Random(19)
    a,b,c,d=box
    for y in range(b,d+1):
        brush=rng.uniform(-grain,grain)
        for x in range(a,c+1):
            t=(x-a)/(c-a) if axis=='x' else (y-b)/(d-b)
            k=next((i for i in range(1,len(stops)) if stops[i][0]>=t),len(stops)-1)
            l,L=stops[k-1];h,H=stops[k]
            z=(t-l)/(h-l)
            pix[x,y]=tuple(max(0,min(255,round(u+(v-u)*z+brush))) for u,v in zip(L,H))
    im.paste(layer,mask=mask)
for state in ('empty','full'):
    im=Image.new('RGBA',(W,W)); d=D.Draw(im)
    d.rounded_rectangle((27,232,229,251),8,fill='#151a20')
    metal(im,(8,12,248,244),18,[(0,(132,144,152)),(.02,(75,85,95)),(.09,(87,97,105)),(.63,(56,64,72)),(.95,(35,42,51)),(1,(93,106,116))],grain=.9)
    metal(im,(8,10,248,79),16,[(0,(231,232,226)),(.08,(182,190,193)),(.68,(134,147,155)),(1,(100,111,121))],'y',2)
    d.rounded_rectangle((27,40,229,58),7,fill='#d7d9d5')
    d.rounded_rectangle((27,38,229,55),6,fill='#424c53')
    d.rounded_rectangle((31,41,225,53),4,fill='#10161c')
    d.line((13,79,243,79),fill='#1b232b',width=2)
    d.line((19,82,238,82),fill='#8a949c')
    d.rounded_rectangle((196,94,226,98),2,fill='#a9dccd')
    # Recessed smoked-glass inspection window and thin machined bezel.
    d.rounded_rectangle((47,120,209,218),11,fill='#8c959a')
    d.rounded_rectangle((46,118,209,215),11,fill='#252d34')
    metal(im,(50,122,205,212),8,[(0,(32,43,52)),(.48,(42,54,63)),(1,(26,36,45))],'y')
    d.line((61,125,192,125),fill='#5c6870',width=2)
    if state=='full':
        rng=random.Random(41)
        for row in range(3):
            for j in range(12):
                x=58+j*12+rng.randint(-3,3);y=198-row*6+rng.randint(-4,4)
                dx=rng.randint(-5,6);h=rng.randint(7,15)
                d.polygon([(x,y),(x+6,y-2),(x+dx+6,y+h-2),(x+dx,y+h)],fill=rng.choice(['#929fa0','#c1c6bd','#abb5b3','#829091']))
    d.line((22,231,231,231),fill='#283139',width=2)
    p=(Path(__file__).resolve().parents[1] / 'assets')/('shredder-metal-'+state+'.ico')
    im.save(p,sizes=[(n,n) for n in (16,24,32,48,64,72,96,128,256)])

