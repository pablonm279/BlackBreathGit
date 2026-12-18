"""Cliente stdio del relay oficial de Unity de este proyecto."""
import json, subprocess, queue, threading, time, os
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]

class Unity:
    def __enter__(self):
        exe = Path.home()/'.unity/relay/relay_win.exe'
        server = json.loads((ROOT/'.mcp.json').read_text(encoding='utf-8-sig'))['mcpServers']['unity-mcp']
        if Path(server['command']).resolve() != exe.resolve() or server['args'] != ['--mcp','--project-path',str(ROOT)]:
            raise RuntimeError("Revisar la ruta del proyecto y el relay de Unity en .mcp.json")
        self.proc = subprocess.Popen([str(exe), *server['args']], cwd=ROOT, stdin=subprocess.PIPE,
            stdout=subprocess.PIPE, creationflags=subprocess.CREATE_NO_WINDOW if os.name=='nt' else 0)
        self.inbox = queue.Queue()
        self.seq = 0
        threading.Thread(target=self.read,daemon=True).start()
        try:
            self.rpc('initialize',dict(protocolVersion='2025-06-18',capabilities={},
                clientInfo=dict(name='Black Breath Auditor UI',version='1.0')))
            self.rpc('notifications/initialized',{},notify=True)
            self.tools={t['name']:t for t in self.rpc('tools/list',{})['tools']}
            return self
        except BaseException:
            self.close()
            raise

    def read(self):
        for line in self.proc.stdout:
            try: self.inbox.put(json.loads(line))
            except ValueError: continue
        self.inbox.put(None)

    def rpc(self,method,params,notify=False):
        msg=dict(jsonrpc='2.0',method=method,params=params)
        self.seq+=1
        if not notify: msg['id']=self.seq
        self.proc.stdin.write((json.dumps(msg)+'\n').encode())
        self.proc.stdin.flush()
        if notify: return
        end=time.monotonic()+90
        while True:
            try: response=self.inbox.get(timeout=max(0,end-time.monotonic()))
            except queue.Empty: raise TimeoutError('Sin respuesta del MCP de Unity: '+method)
            if response is None: raise RuntimeError('El relay cerró la conexión')
            if response.get('id')!=self.seq: continue
            if 'error' in response: raise RuntimeError(response['error'])
            return response['result']

    def call(self,name,**args):
        if name not in self.tools: raise RuntimeError('Herramienta no disponible: '+name)
        r=self.rpc('tools/call',dict(name=name,arguments=args))
        s='\n'.join(c['text'] for c in r.get('content',[]) if c['type']=='text')
        if r.get('isError'): raise RuntimeError(s)
        return s

    def close(self):
        self.proc.stdin.close()
        try: self.proc.wait(timeout=4)
        except subprocess.TimeoutExpired: self.proc.terminate()

    def __exit__(self,*exc): self.close()

if __name__=='__main__':
    with Unity() as u:
        print(list(u.tools))
        for name in ('Unity_ManageEditor','Unity_ManageMenuItem'):
            if name in u.tools: print(u.tools[name]['inputSchema'])
