from pathlib import Path
import wave
import numpy as np
root=Path('Assets/Cay/Source/Sounds')
key=('menu','duel','danger','win','lose','prize','rifle','bolt','cannon','reload','boom','debris','wood','ping','rustle','tap','click','step')
parts=[]
for id in key:
 with wave.open(str(root/(id+'.wav'))) as f:
  assert f.getframerate()==24000 and f.getnchannels()==1
  a=np.frombuffer(f.readframes(f.getnframes()),'<i2').astype(float)
  peak=np.max(abs(a))/32768
  rms=(np.mean(a*a)**.5)/32768
  print(f'{id:10} {len(a)/24000:5.2f}s   peak {20*np.log10(peak):6.2f} dBFS   RMS {20*np.log10(rms):6.2f} dBFS')
  parts.append(a)
a=np.concatenate(parts)
for i in range(0,len(a),240000):
 with wave.open('Temp/check'+str(i//240000)+'.wav','wb') as f:
  f.setparams((1,2,24000,0,'NONE','NONE'));f.writeframes(a[i:i+240000].astype('<i2').tobytes())
