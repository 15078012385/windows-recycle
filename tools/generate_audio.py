from pathlib import Path
import math, random, wave, struct
rng=random.Random(918)
rate=22050
phase=low=prev=0
data=bytearray()
for i in range(int(rate*1.63)):
    t=i/rate
    speed=min(1,.4+t*3.6)*min(1,.42+max(0,1.63-t)*2.8)
    phase+=2*math.pi*82*speed/rate
    n=rng.uniform(-1,1)
    low+=.15*(n-low)
    pulse=(.5+.5*math.sin(phase*.41))**3
    feed=min(1,max(0,(t-.16)*11),max(0,(1.45-t)*9))
    amp=min(1,t*16,(1.63-t)*5)
    motor=.10*math.sin(phase)+.055*math.sin(phase*2)+.035*math.sin(phase*5)
    tear=feed*(.30*low+.105*(n-prev)*pulse)
    data.extend(struct.pack('<h',int(32767*amp*(motor+tear))))
    prev=n
with wave.open(str(Path(__file__).resolve().parents[1] / 'assets' / 'shred.wav'),'wb') as w:
    w.setparams((1,2,rate,0,'NONE',''));w.writeframes(data)


