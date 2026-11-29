import pathlib,re,shutil,json
base=pathlib.Path(__file__).parent/'AssetLab'/'Free Slash VFX'
dest=pathlib.Path(r'C:\Users\GSS\RIMSHOT\Assets\Editor\_LocalAssetReview\Slash')
byguid={}
for meta in base.rglob('*.meta'):
 m=re.search(r'^guid: ([0-9a-f]{32})',meta.read_text(errors='replace'),re.M)
 if m:byguid[m[1]]=meta.with_suffix('')
seeds=[base/'Assets/Free Slash VFX/Prefabs'/n for n in ['Impact.prefab','Slash VFX.prefab','Slash Eletric VFX.prefab']]
todo=seeds[:];chosen=set();unresolved=set()
while todo:
 p=todo.pop()
 if p in chosen or not p.is_file():continue
 chosen.add(p)
 if p.suffix.lower() in {'.prefab','.mat','.anim','.controller','.shadergraph','.shadersubgraph','.asset'}:
  txt=p.read_text(errors='replace').replace(chr(92)+chr(34),chr(34))
  for guid in re.findall(r'(?:guid:\s*|"guid"\s*:\s*")([0-9a-f]{32})',txt):
   if guid in byguid:todo.append(byguid[guid])
   elif not guid.startswith('000000'):unresolved.add(guid)
chosen.update(p for p in base.rglob('*.hlsl') if 'Demo' not in p.parts);chosen.update(p for p in base.rglob('*.cginc') if 'Demo' not in p.parts)
for p in sorted(chosen):
 if p.suffix in {'.cs','.dll','.exe'}:continue
 out=dest/p.relative_to(base);out.parent.mkdir(parents=True,exist_ok=True)
 shutil.copy2(p,out)
 meta=p.with_name(p.name+'.meta')
 if meta.exists():shutil.copy2(meta,out.with_name(out.name+'.meta'))
result={'selectedFiles':[str(p.relative_to(base)) for p in sorted(chosen)],'unresolvedGUIDs':sorted(unresolved),'bytes':sum(p.stat().st_size for p in chosen)}
(base.parent/'slash-selection.json').write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(result,indent=2))
