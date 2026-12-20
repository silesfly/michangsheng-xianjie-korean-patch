import UnityPy,sys,struct,re,json,collections,gc
from pathlib import Path
w,d=map(Path,sys.argv[1:])
a=w/'assets'
out=open(w/'unity.jsonl','w')
stats=collections.Counter()
def emit(kind,key,s):
 if kind=='image' or re.search('[㐀-鿿豈-﫿]',s):
  print(json.dumps([kind,key,s],ensure_ascii=False),file=out)
def walk(k,x):
 if isinstance(x,str):emit('TextAsset',k,x)
 elif isinstance(x,dict):
  for t,v in x.items():walk(k+'/'+t,v)
 elif isinstance(x,list):
  for i,v in enumerate(x):walk(k+'/'+str(i),v)
def scan(p):
 e=UnityPy.load(p.read_bytes())
 scripts={}
 for o in e.objects:
  if o.type.name=='MonoScript':scripts[o.path_id]=o.read().m_ClassName
 for o in e.objects:
  t=o.type.name;k=f'{p.name}:{o.path_id}'
  if t=='MonoBehaviour':
   b=o.get_raw_data();fi,si=struct.unpack_from('<iq',b,16)
   cl=scripts.get(si) if fi==0 else {5296:'Text',5297:'Text',3112:'TextMeshPro',5049:'TextMeshProUGUI'}.get(si)
   if cl not in ('Text','TextMeshPro','TextMeshProUGUI'):continue
   stats[cl]+=1
   try:s=o.read_typetree()['m_Text' if cl=='Text' else 'm_text']
   except Exception:
    s=None
    # Supported stripped TMP UGUI layout: UTF-8 byte count at 68, aligned
    # payload followed by 552 bytes of fixed fields. Never hunt for Han
    # across arbitrary serialized fields (empty/Latin text is valid).
    if cl=='TextMeshProUGUI' and len(b)>=624:
     n=struct.unpack_from('<I',b,68)[0]
     if 624+(n+3)//4*4==len(b):
      s=b[72:72+n].decode('utf-8','strict')
      if '\0' in s:raise ValueError('invalid TMP string '+k)
      stats['tmp:empty' if not s else 'tmp:zwsp' if s=='\u200b' else 'tmp:ascii' if s.isascii() else 'tmp:other']+=1
    for i in range(32,len(b)-3,4) if cl=='Text' else ():
     n=struct.unpack_from('<I',b,i)[0]
     if n>len(b)-i-4 or (cl=='Text' and i+4+(n+3)//4*4!=len(b)):continue
     try:v=b[i+4:i+4+n].decode()
     except UnicodeError:continue
     if '\0' not in v and (cl=='Text' or re.search('[㐀-鿿]',v)):s=v;break
    if s is None:stats['unresolved:'+cl]+=1;continue
   emit(cl,k,s)
  if t=='TextMesh':emit(t,k,o.read().m_Text)
  if t=='TextAsset':
   v=o.read();s=v.m_Script;k+=':'+v.m_Name
   try:walk(k,json.loads(s))
   except ValueError:
    for i,l in enumerate(s.splitlines()):emit(t,k+':'+str(i),l.encode('utf8','replace').decode())
  if t=='Texture2D':
   b=o.get_raw_data();n=int.from_bytes(b[:4],'little');emit('image',k,b[4:4+n].decode(errors='replace'))
 stats['files']+=1
files=[d.parent/'michangsheng-data/raw/resources.assets',*a.glob('*.assets'),*a.glob('level*'),*[p for p in (a/'StreamingAssets').rglob('*') if p.is_file() and p.open('rb').read(5)==b'Unity']]
for i,p in enumerate(files):
 try:scan(p)
 except Exception as ex:print(p.name,repr(ex)[:180],flush=True);stats['error']+=1
 if i%20==0:gc.collect();print(i,stats,flush=True)
print(stats)
