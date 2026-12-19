import datetime
import json
import sqlite3
import subprocess
import tempfile
import threading
import unittest
import urllib.request
import urllib.error
from pathlib import Path
from unittest.mock import patch
from serve import Handler,HTTPServer,KST,RESOURCES,Rules,initialize

class Group(unittest.TestCase):
    def test_submit(self):
        with tempfile.TemporaryDirectory() as work,HTTPServer(('127.0.0.1',0),Handler) as server:
            now=datetime.datetime(2026,12,19,12,tzinfo=KST)
            week=(now.toordinal()-1)//7
            server.rules=Rules(Path(work))
            conn=server.connection=sqlite3.connect(':memory:',check_same_thread=False)
            initialize(conn)
            demo=subprocess.check_output(['dotnet',server.rules.program,'verify','example',str(week)],cwd=RESOURCES,text=True)
            records=['']*9
            expected=0
            for line in demo.splitlines():
                mode,score,seq=line.split(' ')
                if int(score)>0:
                    records[int(mode)]=seq
                if mode=='0':
                    expected=int(score)
            self.assertGreater(expected,0)
            self.assertEqual(sum(bool(x) for x in records),4)
            self.assertEqual(server.rules.verify(week,['1000']+['']*8),{})
            self.assertEqual(server.rules.verify(week,[records[0]+',500']+['']*8),{})
            worker=threading.Thread(target=server.serve_forever,daemon=True)
            worker.start()
            def join(i,gift=False,inputs=records,team='test'):
                data=json.dumps(dict(token=f'{i:032x}',week=week,team=team,pet=1,records=inputs,gift=gift)).encode()
                req=urllib.request.Request(f'http://127.0.0.1:{server.server_port}/v1/sync',data,{'Content-Type':'application/json'})
                with urllib.request.urlopen(req,timeout=12) as r:
                    return json.load(r)
            try:
                with patch('serve.datetime') as clock:
                    clock.now.return_value=now
                    first=join(1)
                    self.assertEqual(first['progress'],4)
                    self.assertEqual(first['rank'],1)
                    self.assertEqual(first['raid'],expected)
                    self.assertEqual(join(1)['raid'],expected)
                    self.assertEqual(join(2,True)['guest'],1)
                    self.assertTrue(join(2,True)['sent'])
                    self.assertEqual(join(1)['received'],1)
                    third=join(3)
                    self.assertEqual(third['progress'],12)
                    self.assertEqual(third['raid'],expected*3)
                    self.assertEqual(join(4,team='else')['users'],1)
                    def reject(*args,**kwargs):
                        with self.assertRaises(urllib.error.HTTPError) as rejected:
                            join(*args,**kwargs)
                        rejected.exception.close()
                    reject(3,team='else')
                    reject(1,inputs=['bad']*9)
                    clock.now.return_value=now+datetime.timedelta(days=2)
                    reject(1)
            finally:
                server.shutdown()
                worker.join()
                conn.close()

if __name__=='__main__':
    unittest.main()

