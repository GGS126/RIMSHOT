import argparse,json,pathlib,re,tarfile,shutil
p=argparse.ArgumentParser();p.add_argument('catalog');p.add_argument('destination');p.add_argument('seeds',nargs='+');p.add_argument('--max-mb',type=float,default=150);p.add_argument('--skip-shaders',action='store_true');a=p.parse_args()
catalog=json.loads(pathlib.Path(a.catalog).read_text(encoding='utf-8'));files=catalog['files'];byguid={f['guid']:f for f in files}
todo=[f['guid'] for f in files if any(s.lower() in f['path'].lower() for s in a.seeds)];chosen=set();scripts=[];unknown=set()
while todo:
 guid=todo.pop()
 if guid in chosen:continue
 item=byguid[guid]
 suffix=pathlib.PurePosixPath(item['path']).suffix.lower()
 if suffix in {'.cs','.dll','.exe'}:scripts.append(item['path']);continue
 if a.skip_shaders and suffix in {'.shader','.shadergraph','.shadersubgraph','.cginc','.hlsl'}:continue
 chosen.add(guid)
 for ref in item.get('refs',[]):
  if ref in byguid:todo.append(ref)
  elif not ref.startswith('000000'):unknown.add(ref)
total=sum(byguid[g]['bytes'] for g in chosen)
if total>a.max_mb*1024*1024:raise SystemExit(f'Refusing selection {total} bytes over budget')
dest=pathlib.Path(a.destination).resolve();dest.mkdir(parents=True,exist_ok=True)
with tarfile.open(catalog['package'],'r|gz') as tar:
 for m in tar:
  parts=m.name.removeprefix('./').split('/')
  if not m.isfile() or len(parts)!=2 or parts[0] not in chosen or parts[1] not in {'asset','asset.meta'}:continue
  path=pathlib.PurePosixPath(byguid[parts[0]]['path'])
  if path.is_absolute() or '..' in path.parts:raise SystemExit('Unsafe archive path')
  out=dest.joinpath(*path.parts)
  if parts[1]=='asset.meta':out=out.with_name(out.name+'.meta')
  out.parent.mkdir(parents=True,exist_ok=True)
  with tar.extractfile(m) as src,out.open('wb') as target:shutil.copyfileobj(src,target)
report={'files':[{k:byguid[g][k] for k in ['path','guid','bytes']} for g in sorted(chosen)],'bytes':total,'excludedScripts':sorted(set(scripts)),'unknownReferences':sorted(unknown)}
pathlib.Path(a.catalog).with_suffix('.selection.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'count':len(chosen),'bytes':total,'excludedScripts':sorted(set(scripts)),'unknownReferences':sorted(unknown)},ensure_ascii=False))
