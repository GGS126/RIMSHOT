"""Stream a Unity package once to catalogue paths, sizes and YAML references.
Never extracts the whole archive. Text capture is bounded per asset.
"""
import argparse,tarfile,pathlib,json,re,collections
p=argparse.ArgumentParser();p.add_argument('package');p.add_argument('output');a=p.parse_args()
records={}
with tarfile.open(a.package,'r|gz') as tar:
 for member in tar:
  if not member.isfile():continue
  parts=member.name.removeprefix('./').split('/')
  if len(parts)!=2:continue
  guid,kind=parts;record=records.setdefault(guid,{'guid':guid,'bytes':0,'refs':[]})
  if kind=='pathname':
   record['path']=tar.extractfile(member).read().decode('utf-8',errors='replace').splitlines()[0].strip().rstrip(chr(0))
  elif kind=='asset':
   record['bytes']=member.size
   if member.size<2_000_000:
    stream=tar.extractfile(member);prefix=stream.read(32)
    if prefix.startswith(b'%YAML') or prefix.lstrip().startswith(b'{'):
     text=(prefix+stream.read()).decode('utf-8',errors='replace').replace(chr(92)+chr(34),chr(34))
     record['refs']=sorted(set(re.findall(r'(?:guid:\s*|"guid"\s*:\s*")([0-9a-f]{32})',text)))
     record['text']=text
  elif kind=='asset.meta':
   record['meta']=tar.extractfile(member).read().decode('utf-8',errors='replace')
   record['refs']=sorted(set(record.get('refs',[]))|set(re.findall(r'guid:\s*([0-9a-f]{32})',record['meta']))-{guid})
items=[r for r in records.values() if r.get('path')]
summary={'package':a.package,'bytes':pathlib.Path(a.package).stat().st_size,'assetBytes':sum(r['bytes'] for r in items),'extensions':dict(collections.Counter(pathlib.PurePosixPath(r['path']).suffix.lower() for r in items)),'files':items}
pathlib.Path(a.output).write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in summary.items() if k!='files'},ensure_ascii=False),flush=True)
