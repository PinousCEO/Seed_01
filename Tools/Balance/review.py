"""Build an offline, self-contained report. Run with the summary CSV and output HTML path."""
import base64
import csv
import json
from pathlib import Path
import sys

here = Path(__file__).resolve().parent
art = here.parents[1] / 'Codex_01/Assets/SevenBells/Content/Library/Watermill/GuildUI'
keys = ('vault','engraving','belfry','stoneworks','glasshouse','lampworks','garden','ferry')

def embed(name):
    kind = 'jpeg' if name.endswith('.jpg') else 'png'
    return 'data:image/' + kind + ';base64,' + base64.b64encode((art/name).read_bytes()).decode('ascii')

def build(source, output):
    headings = ['chapter','mode','stage'] + [t+'_'+s for t in ('start','mid','high') for s in ('wins_of_100','median_turns','max_turns')]
    with source.open(encoding='utf-8-sig',newline='') as f:
        rows = csv.reader(f)
        if next(rows) != headings:
            raise ValueError('Expected the report.py summary')
        stages = []
        for ch in (1,6,20):
            for m in range(1,9):
                for stage in range(1,31 if m==3 else 11):
                    line = next(rows)
                    if len(line)!=12 or list(map(int,line[:3]))!=[ch,m,stage]:
                        raise ValueError((ch,m,stage))
                    values = list(map(float,line[3:]))
                    for i in (0,3,6):
                        if not (0<=values[i]<=100 and values[i].is_integer() and 1<=values[i+1]<=values[i+2]<=240):
                            raise ValueError(line)
                    stages.append([ch,m,stage,*values])
        if next(rows,None) is not None:
            raise ValueError('Excess rows')
    if source.resolve()==output.resolve() or output.suffix.lower()!='.html' or output.resolve()==here/'review.html':
        raise ValueError('Use a separate .html output file')
    html = (here/'review.html').read_text(encoding='utf-8')
    html = html.replace('__STAGES__',json.dumps(stages,separators=(',',':')))
    trips=[]
    with (here/'Journeys.csv').open(encoding='utf-8-sig') as f:
        for n,row in enumerate(csv.DictReader(f)):
            stage,tier,runs,wins,mean,longest=(int(row[k]) for k in ('stage','tier','runs','wins','meanTurns','maxTurns'))
            chapter=n<60
            if row['trip']!=('chapter' if chapter else 'tower') or stage!=(n//3+1 if chapter else n-59):
                raise ValueError('Out of order journey')
            if runs!=30 or not 0<=wins<=runs or not 0<mean<=longest<=700 or tier!=(n%3 if chapter else 0 if stage<=5 else 1 if stage<=30 else 2):
                raise ValueError('Bad journey sample')
            trips.append([stage,tier,wins,mean,longest])
    if len(trips)!=160:
        raise ValueError('Missing journey')
    html=html.replace('__TRIPS__',json.dumps(trips,separators=(',',':')))
    # Keep the growth curve distinct from fixed gear samples. A cell always
    # represents the same number of attempts, including on fixed tower boards.
    expected=[(mode,stage) for mode,last in [('story',20),('elite',20),
              *((f'd{m}',30 if m==3 else 10) for m in range(1,9)),('tower',100)]
              for stage in range(1,last+1)]
    progress={}
    for sheet in ('Progression.csv','Elite.csv'):
        with (here/sheet).open(encoding='utf-8-sig',newline='') as f:
            for row in csv.DictReader(f):
                mode=row['mode']
                values=[int(row[k]) for k in ('stage','cleared','atk','hp','runs','wins','median','longest')]
                stage,cleared,attack,hp,runs,wins,median,longest=values
                if (mode,stage) not in expected or stage!=len(progress.get(mode,[]))+1:
                    raise ValueError('Unexpected or duplicate growth sample')
                if runs!=(40 if mode=='elite' else 100) or not (0<=wins<=runs and
                        0<=cleared<=19 and min(attack,hp)>0 and 1<=median<=longest<=600):
                    raise ValueError(row)
                progress.setdefault(mode,[]).append(values)
    if sum(map(len,progress.values()))!=len(expected):
        raise ValueError('Incomplete growth curve')
    html=html.replace('__PROGRESS__',json.dumps(progress,separators=(',',':')))
    html = html.replace('__ART__',json.dumps([embed(k+'.jpg') for k in keys])).replace('__COMPASS__',embed('Compass.png'))
    output.write_text(html,encoding='utf-8')

if __name__=='__main__':
    if len(sys.argv)!=3:
        sys.exit(__doc__)
    build(Path(sys.argv[1]),Path(sys.argv[2]))
