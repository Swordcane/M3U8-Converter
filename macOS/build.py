from zipfile import ZipFile,ZipInfo
from pathlib import Path
with ZipFile('out/M3U8-macOS.zip','w',8) as z:
 i=ZipInfo('M3U8.command')
 i.create_system=3
 i.external_attr=0o100755<<16
 z.writestr(i,Path('macOS/M3U8.command').read_bytes())
 for f in ['README.md','LICENSE','ThirdParty/README.md']:z.write(f)
