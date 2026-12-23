from pathlib import Path
import numpy as np,wave
out=Path('Assets/Cay/Source/Sounds')
def save(p,a,sr):
 with wave.open(str(p),'wb') as f:
  f.setparams((1,2,sr,0,'NONE','NONE'));f.writeframes(np.clip(a,-32767,32767).astype('<i2').tobytes())
for p in Path('ProductionTools/Audio').glob('*.wav'):
 with wave.open(str(p)) as f:
  sr=f.getframerate();a=np.frombuffer(f.readframes(f.getnframes()),'<i2').reshape(-1,2).mean(1)
  print(p,sr,len(a)/sr,np.max(abs(a)),np.sqrt((a*a).mean()))
  save('Temp/'+p.name.split('-')[1]+'.wav',a.reshape(-1,3).mean(1),sr//3)
  if len(a)/sr<30:
   print('levels 50ms')
   for i in range(24):print(i,''.join(' .:-=+*#%@'[min(9,int(np.log10(1+x)*2.3))] for x in abs(a[i*sr:i*sr+sr]).reshape(20,-1).max(1)))
  if len(a)/sr>30:
   clips=dict(menu=(0,24),duel=(24,48),danger=(48,60),win=(60,64),lose=(64,68),prize=(68,72))
  else:
   clips=dict(bolt=(.24,.88),rifle=(1.99,3.5),cannon=(3.94,5.87),reload=(6.30,7.18),debris=(7.94,9.35),tap=(9.94,10.38),boom=(11.94,13.55),wood=(13.95,14.7),click=(15.91,16.3),step=(18.03,18.37),rustle=(19,19.76),ping=(21.97,23.86))
  for key,(l,r) in clips.items():
   b=a[round(l*sr):round(r*sr)].copy()
   b*=min(30,24500/max(abs(b)))
   b[:180]*=np.linspace(0,1,180);n=min(len(b)//6,3600); b[-n:]*=np.linspace(1,0,n)
   save(out/(key+'.wav'),b[:len(b)//2*2].reshape(-1,2).mean(1),24000)
