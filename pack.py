"""Run after build.cmd and dotnet publish. Uses the same allowlist as Bundle.cs."""
from pathlib import Path
import hashlib,io,re,sys,zipfile
base=Path(__file__).resolve().parent
published=Path(sys.argv[1]) if len(sys.argv)>1 else base/'widget/package'
sdk=Path.home()/'.nuget/packages/microsoft.windowsappsdk/1.6.250205002'
source=(base/'src/Bundle.cs').read_text(encoding='utf8')
names=re.findall(r'"([^"]+)"',source.split('string[] Files={')[1].split('};')[0])
size=int(re.search(r'PartSize=(\d+)',source).group(1))
version=re.search(r'AssemblyVersion\("([\d.]+)"',(base/'src/Updates.cs').read_text(encoding='utf8')).group(1)
def digest(b):return hashlib.sha256(b).hexdigest()
(base/'update.txt').write_bytes((version+' '+digest((base/'messengur.exe').read_bytes())+'\n').encode())
files={}
for name in names:
    if name=='bundle.version':continue
    path=base/name
    if name.startswith('widget/package/') and (published/path.name).is_file() and path.suffix in ['.dll','.exe','.json']:
        path=published/path.name
    if name.startswith('widget/WindowsAppSDK-') and not path.is_file():
        path=sdk/name.split('WindowsAppSDK-')[1]
    files[name]=path.read_bytes()
files['bundle.version']=(version+'\n').encode()
out=base/'distribution'
out.mkdir(exist_ok=True)
archive=io.BytesIO()
with zipfile.ZipFile(archive,'w') as z:
    for name in sorted(files,key=lambda k:-len(files[k])):
        z.writestr(zipfile.ZipInfo(name),files[name],compress_type=zipfile.ZIP_DEFLATED,compresslevel=6)
data=archive.getvalue()
parts=[data[i:i+size] for i in range(0,len(data),size)]
for i,payload in enumerate(parts):
    (out/f'bundle.{i:03d}').write_bytes(payload)
for old in out.glob('bundle.[0-9][0-9][0-9]'):
    if int(old.suffix[1:])>=len(parts):old.unlink()
(out/'release.txt').write_bytes(f'{version} {digest(data)} {len(parts)}\n'.encode())
print('Bundle:',len(files),'files,',len(data),'bytes,',len(parts),'parts')
