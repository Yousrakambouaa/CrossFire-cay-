from pathlib import Path
from zipfile import ZipFile
from PIL import Image
import shutil
root=Path.home()/'Downloads/crossFire'
dest=Path('Assets/Cay/Source')
for d in ('Art','Props','Cast','Motions','Compare','Sounds'): (dest/d).mkdir(exist_ok=True,parents=True)
for z in root.rglob('*.zip'):
 with ZipFile(z) as f:
  for fname in f.namelist():
   p=Path(fname)
   if 'kenney' in z.name:
    if fname=='License.txt':Path('ProductionTools/Kenney-License.txt').write_bytes(f.read(fname))
    if 'FBX format/' in fname and p.stem in ('boat-row-large','structure-platform-dock','structure-fence','ship-large','ship-wreck','tower-watch','colormap','flag-high','structure-roof','mast-ropes'):
     (dest/'Props'/p.name).write_bytes(f.read(fname))
    continue
   if p.suffix not in ('.fbx','.png','.jpg'):continue
   target='Props';name=z.stem
   if 'characters' in z.parts:
    target='Cast' if p.suffix=='.png' else 'Compare'
    name=z.parent.name
    shutil.copy(z.with_suffix('.fbx'),dest/'Cast'/(name+'.fbx'))
   elif 'chest' in name and p.suffix=='.jpg':name+=p.stem.split('_')[-2]
   (dest/target/(name+p.suffix)).write_bytes(f.read(fname))
for p in (root/'characters'/'characters animations').glob('*.fbx'):shutil.copy(p,dest/'Motions'/p.name.split('@')[1])
for i,p in enumerate(sorted(root.rglob('*.png'))):
 if i in (0,1,12):shutil.copy(p,dest/'Art'/(['BackdropShop','BackdropCay','Scope'][min(i,2)]+'.png'))
 if i in (8,9,10):shutil.copy(p,dest/'Props'/(['Sand','Stone','Wave'][i-8]+'.png'))
 if i in (6,7,11,13,14,15):
  a=Image.open(p)
  for j in range(9):
   x=j%3*418;y=j//3*418
   if i==14:
    rows=[0,530,810,1254];cols=[[0,442,885,1254],[0,422,830,1254],[0,438,885,1254]][j//3]
    b=a.crop((cols[j%3],rows[j//3],cols[j%3+1],rows[j//3+1]))
   else:b=a.crop((x,y,x+418,y+418))
   box=b.getchannel('A').point(lambda x:255 if x>85 else 0).getbbox()
   if box:
    b=b.crop(box);b.thumbnail((360,360))
    b.save(dest/'Art'/('%s%d.png'%({6:'Word',7:'Burst',11:'Icon',13:'Badge',14:'Plate',15:'Gear'}[i],j)))
for name in ('Roboto-BlackItalic.ttf','Roboto-Bold.ttf'):
 p=next(Path('Library/PackageCache').rglob(name));print(p);shutil.copy(p,dest/'Art'/name)
