"""Private opt-in Seven Bells group. Bind only to loopback. Use a TLS gateway for other devices."""
from datetime import datetime, timezone, timedelta
from hashlib import sha256
from http.server import BaseHTTPRequestHandler, HTTPServer
import json
import os
from pathlib import Path
import re
import sqlite3
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
RESOURCES = ROOT/'Codex_01/Assets/SevenBells/Resources'
PETS = {p['id']+1 for p in json.loads((RESOURCES/'GuildCollection.json').read_text(encoding='utf-8-sig'))['pets'] if not p.get('reserve')}
DB = Path.home()/'.seven-bells'/'league.sqlite'
KST = timezone(timedelta(hours=9))

def digest(text):
    return sha256(text.encode()).hexdigest()

class Rules:
    def __init__(self, work):
        env = dict(os.environ, SEVENBELLS_RULES=str(work), DOTNET_PROCESSOR_COUNT='1')
        subprocess.run([sys.executable, ROOT/'Tools/Balance/run.py', 'compile'], env=env, check=True)
        self.program = work/'Analyze.dll'

    def verify(self, week, rows):
        jobs = [(mode, rows[mode]) for mode in (0,1,5,8) if rows[mode]]
        if not jobs:
            return {}
        for _, line in jobs:
            if not isinstance(line,str) or len(line)>3000 or not re.fullmatch(r'[0-9]{1,4}(,[0-9]{1,4}){0,599}',line):
                raise ValueError('bad record')
        out = subprocess.run(['dotnet',self.program,'verify'],cwd=RESOURCES,input=''.join(
            f'{week} {mode} {line}\n' for mode,line in jobs),text=True,capture_output=True,timeout=5,check=True)
        return {mode:int(score) for (mode,_),score in zip(jobs,out.stdout.splitlines(),strict=True) if int(score)>0}

def initialize(c):
    c.executescript("""
        CREATE TABLE IF NOT EXISTS members(id TEXT PRIMARY KEY,team TEXT NOT NULL,pet INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS results(id TEXT, week INTEGER, mode INTEGER, score INTEGER,PRIMARY KEY(id,week,mode));
        CREATE TABLE IF NOT EXISTS gifts(sender TEXT,day INTEGER,recipient TEXT,PRIMARY KEY(sender,day));
    """)

def submit(c, rules, data, now):
    today=now.date().toordinal()-1
    week=today//7
    if not isinstance(data,dict) or data.get('week')!=week:
        raise ValueError('wrong week')
    if not re.fullmatch(r'[0-9a-f]{32}',str(data.get('token',''))) or not re.fullmatch(r'[a-zA-Z0-9_-]{4,24}',str(data.get('team',''))):
        raise ValueError('invalid group')
    player=digest(data['token'])
    team=digest(data['team'])
    pet=data.get('pet',0)
    if pet not in PETS:
        pet=0
    rows=data.get('records')
    if not isinstance(rows,list) or len(rows)!=9:
        raise ValueError('invalid records')
    if now.weekday()<5:
        rows=[rows[0]]+[None]*8
    previous=c.execute('SELECT team FROM members WHERE id=?',(player,)).fetchone()
    if previous and previous[0]!=team:
        raise ValueError('already joined')
    scores=rules.verify(week,rows)
    with c:
        c.execute('INSERT INTO members VALUES(?,?,?) ON CONFLICT(id) DO UPDATE SET pet=excluded.pet',(player,team,pet))
        for mode,score in scores.items():
            c.execute("""INSERT INTO results VALUES(?,?,?,?) ON CONFLICT(id,week,mode) DO UPDATE SET score=
                CASE WHEN excluded.mode=0 THEN max(results.score,excluded.score) ELSE min(results.score,excluded.score) END""",
                (player,week,mode,score))
        members=c.execute('SELECT id,pet FROM members WHERE team=? ORDER BY id',(team,)).fetchall()
        others=[x for x in members if x[0]!=player]
        friend=others[(today+int(player[:5],16))%len(others)] if others else None
        if friend and data.get('gift') is True:
            c.execute('INSERT OR IGNORE INTO gifts VALUES(?,?,?)',(player,today,friend[0]))
        gifts=c.execute('SELECT count(*) FROM gifts WHERE recipient=?',(player,)).fetchone()[0]
        sent=c.execute('SELECT 1 FROM gifts WHERE sender=? AND day=?',(player,today)).fetchone()
        results=c.execute('SELECT id,mode,score FROM results JOIN members USING(id) WHERE team=? AND week=?',(team,week)).fetchall()
        board=sorted([v for _,mode,v in results if not mode],reverse=True)
        mine=next((v for p,mode,v in results if p==player and mode==0),None)
        return dict(week=week,users=len(members),received=gifts,sent=bool(sent),guest=friend[1] if friend else 0,
                    raid=sum(board),leaders=board[:3],rank=board.index(mine)+1 if mine else 0,progress=len(results),
                    weekend=[min((v for _,mode,v in results if mode==i),default=0) for i in (1,5,8)])

class Handler(BaseHTTPRequestHandler):
    def setup(self):
        super().setup()
        self.connection.settimeout(8)
    def log_message(self,*_):
        pass
    def do_POST(self):
        if self.path!='/v1/sync' or self.headers.get_content_type()!='application/json':
            self.send_error(404)
            return
        try:
            n=int(self.headers['Content-Length'] or '')
            if not 0<n<=16384:
                raise ValueError()
            data=json.loads(self.rfile.read(n))
            result=submit(self.server.connection,self.server.rules,data,datetime.now(KST))
            payload=json.dumps(result).encode()
            self.send_response(200)
            self.send_header('Content-Type','application/json')
            self.send_header('Content-Length',str(len(payload)))
            self.end_headers()
            self.wfile.write(payload)
        except (TypeError,KeyError,ValueError,RecursionError):
            self.send_error(400)
        except (sqlite3.Error,subprocess.SubprocessError):
            self.send_error(503)

if __name__=='__main__':
    DB.parent.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp, HTTPServer(('127.0.0.1',8766),Handler) as server:
        server.rules=Rules(Path(tmp))
        server.connection=sqlite3.connect(DB)
        initialize(server.connection)
        try:
            server.serve_forever()
        finally:
            server.connection.close()

