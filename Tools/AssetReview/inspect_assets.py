import tarfile,pathlib,json,collections,shutil
root=pathlib.Path(r'C:\Users\GSS\AppData\Roaming\Unity\Asset Store-5.x')
out=pathlib.Path(__file__).parent/'AssetLab'
out.mkdir(exist_ok=True)
reports=[]
for pkg in root.rglob('*.unitypackage'):
 if not any(s.lower() in pkg.name.lower() for s in ['Warrior','Frame In','Circle UI','Cartoon FX','Fantasy SFX','Elemental','Slash','Factory','Cyberpunk']):continue
 dest=out/pkg.stem
 report={'package':str(pkg),'bytes':pkg.stat().st_size,'files':[]}
 with tarfile.open(pkg,'r:gz') as t:
  members={m.name:m for m in t.getmembers() if m.isfile()}
  for key,m in members.items():
   if not key.endswith('/pathname'):continue
   name=t.extractfile(m).read().decode('utf-8',errors='replace').splitlines()[0].strip().rstrip(chr(0))
   p=pathlib.PurePosixPath(name)
   if p.is_absolute() or '..' in p.parts:continue
   asset=members.get(key.rsplit('/',1)[0]+'/asset')
   if not asset:continue
   report['files'].append({'path':name,'bytes':asset.size,'guid':key.split('/')[0]})
   # Extract inert art/data for offline inspection, never execute package scripts.
   if p.suffix.lower() in ['.cs','.dll','.exe']:continue
   target=dest.joinpath(*p.parts);target.parent.mkdir(parents=True,exist_ok=True)
   with t.extractfile(asset) as src,target.open('wb') as dst:shutil.copyfileobj(src,dst)
   meta=members.get(key.rsplit('/',1)[0]+'/asset.meta')
   if meta: target.with_name(target.name+'.meta').write_bytes(t.extractfile(meta).read())
 report['extensions']=dict(collections.Counter(pathlib.Path(x['path']).suffix.lower() for x in report['files']))
 reports.append(report)
 print(pkg.stem,report['extensions'])
(out/'inventory.json').write_text(json.dumps(reports,ensure_ascii=False,indent=2),encoding='utf-8')

