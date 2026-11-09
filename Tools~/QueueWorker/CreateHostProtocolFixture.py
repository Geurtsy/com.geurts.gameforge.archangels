"""Create a marked disposable protocol project for independent-host lifecycle proof; no live queue or model."""
import argparse
import json
from pathlib import Path
import subprocess
import uuid

RUNNER = r'''import argparse,ctypes,json,os,subprocess,sys,time
from pathlib import Path
from ctypes import wintypes

def processor_running(pid):
    if not pid:return False
    k=ctypes.WinDLL('kernel32',use_last_error=True);k.OpenProcess.argtypes=[wintypes.DWORD,wintypes.BOOL,wintypes.DWORD];k.OpenProcess.restype=wintypes.HANDLE;k.GetExitCodeProcess.argtypes=[wintypes.HANDLE,ctypes.POINTER(wintypes.DWORD)];k.CloseHandle.argtypes=[wintypes.HANDLE]
    h=k.OpenProcess(0x1000,False,pid)
    if not h:return False
    try:
        code=wintypes.DWORD();return bool(k.GetExitCodeProcess(h,ctypes.byref(code))) and code.value==259
    finally:k.CloseHandle(h)
def processor_status(control):
    state=json.loads((control/'processor-state.json').read_text()) if (control/'processor-state.json').exists() else {}
    state['running']=processor_running(state.get('pid'));state['status']='running' if state['running'] else 'stopped';return state
def stop_processor(control):
    (control/'stop').write_text('Harmless fixture graceful stop');return {'status':'stop_requested'}
def start_processor(args,control):
    before=processor_status(control)
    if before['running']:return before
    if (control/'stop').exists() and not(args.resume and args.operator):return {'status':'stopped'}
    (control/'stop').unlink(missing_ok=True)
    with (control/'fixture-publisher.log').open('ab') as log:
        p=subprocess.Popen([sys.executable,__file__,'--repo',args.repo,'processor-serve'],stdin=subprocess.DEVNULL,stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
    count=json.loads((control/'launch-count.json').read_text())['launches'] if (control/'launch-count.json').exists() else 0
    (control/'launch-count.json').write_text(json.dumps({'launches':count+1}))
    (control/'processor-state.json').write_text(json.dumps({'pid':p.pid,'running':True,'status':'running','phase':'Harmless fixture wait','active_id':None}))
    return {'status':'starting','pid':p.pid}
p=argparse.ArgumentParser();p.add_argument('--repo',required=True);p.add_argument('action');p.add_argument('--resume',action='store_true');p.add_argument('--operator',action='store_true');a=p.parse_args();c=Path(a.repo)/'.git/integration_processor'
if a.action=='processor-status':out=processor_status(c)
elif a.action=='processor-start':out=start_processor(a,c)
elif a.action=='processor-stop':out=stop_processor(c)
elif a.action=='processor-serve':
    while not(c/'stop').exists():
        (c/'publisher-heartbeat.json').write_text(json.dumps({'pid':os.getpid(),'epoch':time.time(),'purpose':'Harmless fixture; no Git/ref/model/native game work'}));time.sleep(.25)
    out={'status':'stopped'}
else:raise SystemExit(2)
print(json.dumps(out))
'''

def create(destination):
    root=Path(destination).resolve()
    if root.exists():raise ValueError('Fresh marked fixture root required; existing files preserved')
    root.mkdir();repo=root/('ArchangelsHostFixture-'+uuid.uuid4().hex[:8]);repo.mkdir()
    for folder in ('Assets','Packages','ProjectSettings','Tools/IntegrationQueue'):(repo/folder).mkdir(parents=True,exist_ok=True)
    (repo/'HostProtocolFixture.marker').write_text('Owned disposable protocol fixture. Simulated resolver metadata only; not a Unity package installation or live queue.')
    (repo/'.gitignore').write_text('Library/\n__pycache__/\n')
    (repo/'Tools/IntegrationQueue/integration_queue.py').write_text(RUNNER,encoding='utf-8',newline='\r\n')
    package='com.geurts.gameforge.gitflow';identity='a'*40
    (repo/'Packages/packages-lock.json').write_text(json.dumps({'dependencies':{package:{'source':'git','hash':identity}}}))
    cache=repo/('Library/PackageCache/'+package+'@'+identity[:12]);cache.mkdir(parents=True);(cache/'package.json').write_text(json.dumps({'name':package,'version':'0.4.0','fixtureOnly':True}))
    def git(*args):subprocess.run(['git','-C',str(repo),*args],check=True,capture_output=True)
    git('init','--quiet');git('config','user.name','Owned host fixture');git('config','user.email','fixture@example.invalid');git('add','.');git('commit','--quiet','-m','Owned harmless protocol fixture')
    workspace=root/'w';git('worktree','add','--detach',str(workspace))
    control=repo/'.git/integration_processor';control.mkdir();(control/'config.json').write_text(json.dumps(dict(repo=str(repo),runner=str(repo/'Tools/IntegrationQueue/integration_queue.py'),integration_root=str(workspace),codex_repair=False)))
    (control/'stop').write_text('Explicit resume required by protocol fixture')
    value=dict(root=str(root),repository=str(repo),workspace=str(workspace),hostState=str(Path('C:/ProgramData/GeurtsGameForge/Archangels')/repo.name),taskName='Geurts Archangels Queue - '+repo.name,purpose='Isolated native Task Scheduler + actual bounded GitFlow transport proof, harmless runner only',resolverMetadata='Simulated test fixture; no real Unity/GitFlow installation claimed',liveQueueTouched=False)
    (root/'fixture.json').write_text(json.dumps(value,indent=2));print(json.dumps(value))

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--destination',required=True);create(parser.parse_args().destination)
