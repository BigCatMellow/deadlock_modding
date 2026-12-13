"""Rebuild research indexes from pinned Git objects. Python 3.10+ and Git."""
import csv, re, subprocess, sys
from pathlib import Path
from urllib.parse import quote

out = Path(__file__).resolve().parents[1] / 'docs/reference/catalog'
out.mkdir(parents=True, exist_ok=True)
root = Path(sys.argv[1])
sources = {
    'dw': ('Deadworks-net/deadworks','6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f'),
    'modlock': ('paralin/modlock','3944cbe98b0928451fc50390d442b73f8d5d1ab0'),
    'GameTracking-Deadlock': ('SteamDatabase/GameTracking-Deadlock','f01138fa6ce761352d3e3cc76661d6b9731602ad'),
    'ValveResourceFormat': ('ValveResourceFormat/ValveResourceFormat','6043291e86287bf0d55e7023e3f4634ff959f740'),
    'deadlock-api': ('Deadlock-API/deadlock-api','f2ea65b929ae1e929cb2334477e587ac1221d8eb')
}
def git(key,*args):
    return subprocess.check_output(['git','-C',str(root/key),*args]).decode('utf-8-sig').splitlines()
def lines(k,p):
    return git(k,'show',sources[k][1]+':'+p)
def link(k,p,n=None):
    repo,sha=sources[k]
    return f'https://github.com/{repo}/blob/{sha}/'+quote(p)+(f'#L{n}' if n else '')
def save(name,header,rows):
    assert rows, name
    with (out/(name+'.csv')).open('w',encoding='utf-8',newline='') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow(header.split())
        for row in sorted(rows):
            assert len(row)==len(header.split()) and not any(str(x).startswith(('=','+','-','@')) for x in row)
            w.writerow(row)
    print(name,len(rows))

files=[]
api=[]
hooks=[]
for k,(_,sha) in sources.items():
    for p in git(k,'ls-tree','-r','--name-only',sha):
        if k=='dw' and p.startswith(('managed/DeadworksManaged.Api/','examples/plugins/')) and p.endswith('.cs'):
            for n,line in enumerate(lines(k,p),1):
                m=re.search(r'^\s*public\s+[^=;()]*?\b(\w+)(?:<[^>]+>)?\s*\(',line)
                if m and m[1] not in ('new','delegate'):
                    (hooks if p.startswith('examples/') else api).append((m[1],Path(p).stem,n,link(k,p,n)))
        match = {
          'dw':p.startswith(('managed/DeadworksManaged.Api/','managed/DeadworksManaged.Tests/','examples/plugins/','docker/','game_exported/','managed/protos/')) and p.endswith(('.cs','.csproj','.gameevents','.proto','.yaml','.jsonc','.sh')),
          'modlock':p.startswith(('examples/','src/wasm/')) and p.endswith(('.proto','.ts','.tsx','.go','.py','.luau','mod.json')),
          'ValveResourceFormat':p.startswith('docs/') and p.endswith('.md'),
          'deadlock-api':p.startswith('api/src/') and p.endswith('.rs'),
          'GameTracking-Deadlock':p.startswith(('Protobufs/','game/citadel/pak01_dir/scripts/','game/citadel/pak01_dir/soundevents/','game/citadel/pak01_dir/resource/')) and p.endswith(('.proto','.vdata','.gameevents','.vsndevts'))
        }[k]
        if match or p in ('README.md','LICENSE','LICENSE.txt','THIRD_PARTY_NOTICES.txt','ATTRIBUTION.md','game/citadel/pak01_dir.txt'):
            files.append((k,p,link(k,p)))
save('source-files','Source Path URL',files)
save('deadworks-methods','Name File Line URL',api)
save('plugin-methods','Name File Line URL',hooks)
p='src/wasm/wasm.proto'
rpc=[]
for n,l in enumerate(lines('modlock',p),1):
    if l.startswith('service '): service=l.split()[1]
    if m:=re.match(r'\s*rpc (\w+)\(',l): rpc.append((service,m[1],n,link('modlock',p,n)))
save('modlock-rpc','Service Name Line URL',rpc)
k='GameTracking-Deadlock'
base='game/citadel/pak01_dir/'
slots=[]
refs=[]
for file in ['heroes','abilities']:
    p=base+'scripts/'+file+'.vdata'
    owner=None
    for n,l in enumerate(lines(k,p),1):
        if m:=re.match(r'^\t(\w+) =',l): owner=m[1]
        if not owner: continue
        if file=='heroes' and (m:=re.search(r'(ESlot_\w+) = "([^"]+)"',l)):
            slots.append((owner,m[1],m[2],n))
        if file=='abilities' and (m:=re.search(r'(\w+) = (soundevent|resource_name):"([^"]+)"',l)):
            if re.search('beam|laser|lightning|tether|shock|electric|tesla|chain_|zap|bebop|hitconfirm|hitmarker|crosshair|tracer',l,re.I):
                refs.append((owner,m[1],m[2],m[3],n))
save('hero-slots','Record Slot Ability HeroesLine',slots)
save('effect-bindings','Record Field Kind Resource AbilitiesLine',refs)
events=[]
p=base+'resource/game.gameevents'
for n,l in enumerate(lines(k,p),1):
    if m:=re.match(r'^\t"([^"]+)"',l): events.append((m[1],n,link(k,p,n)))
save('events','Name Line URL',events)
buckets={}
for n,l in enumerate(lines(k,base[:-1]+'.txt'),1):
    path=l.partition(' CRC:')[0]
    folder=path.split('/')[0]
    if folder not in ('particles','sounds','panorama','materials','models'): continue
    if re.search(r'beam|lightning|laser|tether|electric|arc_|chain_|zap|shock|hitconfirm|hitmarker|tracking|crosshair|reticle|duel|respawn|tesla|tracer|hit_confirm|hit_marker|scoreboard|countdown|stamina|killfeed|dash_|walljump|slide_|jump_pad|teleport|spawnpoint',path,re.I):
        buckets.setdefault(folder,[]).append((path,n))
for folder,rows in buckets.items(): save(folder,'PackagePath ManifestLine',rows)
fields='m_eBulletHandlerType m_flRange m_flCycleTime m_iClipSize m_flBulletSpeed m_flBulletRadius m_Spread m_flShootMoveSpeedPercent'.split()
weapons={}
active=False
for n,l in enumerate(lines(k,base+'scripts/abilities.vdata'),1):
    if m:=re.match(r'^\t(\w+) =',l):
        owner=m[1]
        active=False
    if re.match(r'^\t\t\tprimary =',l):
        active=True
        weapons[owner]={'line':n}
    if l=='\t\t\t}': active=False
    if active and (m:=re.match(r'^\t{4}(\w+) = (.+)',l)):
        weapons[owner][m[1]]=m[2].strip('"')
rows=[]
for hero,slot,ability,n in slots:
    if slot!='ESlot_Weapon_Primary': continue
    w=weapons.get(ability,{})
    rows.append([hero,ability,n,w.get('line','')]+[w.get(f,'') for f in fields])
save('primary','Record Ability HeroesLine AbilitiesLine '+' '.join(fields),rows)
assert any(r[0]=='hero_bebop' and r[4]=='EBulletHandler_Beam' for r in rows)
assert any(r[0]=='SetEndpoints' and r[1]=='CBeam' for r in api)
assert {'Trace','WatchInput','BlockPlayerInput','Buttons'} <= {r[1] for r in rpc}
