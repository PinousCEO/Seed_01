"""Compile the actual battle rules with resource-only Unity adapters. No player save access."""
from pathlib import Path
import subprocess,sys,os,tempfile,json
here=Path(__file__).resolve().parent
src=here.parents[1]/'Codex_01/Assets/SevenBells'
runtime=next(line for line in subprocess.check_output(['dotnet','--list-runtimes'],text=True).splitlines() if line.startswith('Microsoft.NETCore.App 8.'))
runtime=Path(runtime.split('[')[1].split(']')[0])/runtime.split()[1]
editor=Path(os.getenv('UNITY_DATA','C:/Program Files/Unity/Hub/Editor/6000.3.13f1/Editor/Data'))
if sys.argv[1:2]==['stress']:
    # Keep concurrent long runs independent of the quick mobile checks.
    scratch=tempfile.TemporaryDirectory(prefix='SevenBells-Stress-')
    w=Path(scratch.name)
else:
    w=Path(os.getenv('SEVENBELLS_RULES',Path(tempfile.gettempdir())/'SevenBells-RunAnalysis'))
w.mkdir(exist_ok=True)
guild=(src/'GuildCollection.cs').read_text(encoding='utf-8-sig')
(w/'Guild.cs').write_text(guild[:guild.index('static Sprite[] portraits;')]+'}}\n',encoding='utf-8')
main=w/'Analyze.dll'
args=['-target:exe','-nologo','-nostdlib+','-langversion:latest','-optimize+','-nowarn:0649,0169','-out:"'+str(main)+'"']
args+=['-r:"'+str(f)+'"' for f in runtime.glob('*.dll') if f.name.startswith(('System','netstandard','mscorlib')) and 'Native' not in f.name]
sources='BellBattle* BellCodex BellSpells HeroWeave AugmentDefinition AugmentUnlocks BattleCue RaidCodex DungeonChallenge DungeonCourses RuneBoard* WorkshopBoard WorkshopDungeon RegionalEncounter* ExpeditionProfile* EquipmentCodex Belfry'
sources+=' GuildLife GuildMarket GuildOrders RewardedAds TownConstructionPlan'
game_files=[f for pat in sources.split() for f in src.glob(pat+'.cs')]
if sys.argv[1:2]==['earned']:
    # Simulated dates must reach the real caps, cooldowns and construction deadlines.
    # Redirect just the clock reads in temporary compilation inputs for this command.
    for i,f in enumerate(game_files):
        original=f.read_text(encoding='utf-8-sig')
        timed=original.replace('DateTime.Today','EarnedClock.Today').replace('DateTime.UtcNow','EarnedClock.UtcNow')
        if original!=timed:
            game_files[i]=w/('Timed-'+f.name)
            game_files[i].write_text(timed,encoding='utf-8')
    args+=['-define:SEVENBELLS_EARNED','"'+str(here/'Earned.cs')+'"']
    if len(sys.argv)>3:sys.argv[3]=str(Path(sys.argv[3]).resolve())
args+=['"'+str(f)+'"' for f in game_files]
args+=['-define:SEVENBELLS_BALANCE']
args+=['"'+str(f)+'"' for f in [w/'Guild.cs',src/'DungeonChallengeRegression.cs',here/'Adapters.cs',here/'Sample.cs',here/'LeagueRules.cs',here/'Pacing.cs',here/'RoomAudit.cs',*sorted(here.glob('*Check.cs'))]]
rsp=w/'run.rsp'
rsp.write_text('\n'.join(args),encoding='utf-8-sig')
main.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime.name}}}))
host=editor/'NetCoreRuntime/dotnet.exe'
compiler=editor/'DotNetSdkRoslyn/csc.dll'
if not (host.is_file() and compiler.is_file()):
    # Newer Unity installations bundle Roslyn inside the full .NET SDK.
    host=editor/'DotNetSdk/dotnet.exe'
    candidates=list((editor/'DotNetSdk/sdk').glob('*/Roslyn/bincore/csc.dll'))
    if not host.is_file() or not candidates:
        sys.exit(f'Unity Roslyn not found under {editor}. Set UNITY_DATA to Editor/Data.')
    compiler=max(candidates,key=lambda p:tuple(int(v) for v in p.parents[2].name.split('-')[0].split('.')))
result=subprocess.run([host,compiler,'@'+str(rsp)])
if result.returncode:sys.exit(result.returncode)
if sys.argv[1:]==['compile']:sys.exit(0)
os.environ['DOTNET_PROCESSOR_COUNT']='3'
subprocess.run(['dotnet',main,*sys.argv[1:]],cwd=src/'Resources',check=True)

if sys.argv[1]=='earned':
    # Preserve raw account observations in the output directory. The compact
    # tables are suitable for diffing revisions and keeping with the design notes.
    import csv
    from collections import defaultdict
    from statistics import median
    output=Path(sys.argv[3])
    def group_rows(name,key):
        groups=defaultdict(list)
        with (output/name).open(encoding='utf-8',newline='') as handle:
            for row in csv.DictReader(handle):
                for col,value in row.items():
                    if col not in ('arm','result'):row[col]=int(value)
                groups[key(row)].append(row)
        return groups
    def middle(values):
        sample=list(values)
        return f'{median(sample):g}' if sample else ''
    days=group_rows('daily.csv',lambda r:(r['arm'],r['day'],r['activeSec']//60 if r['day']==1 else 0))
    with (output/'EarnedSummary.csv').open('w',encoding='utf-8',newline='') as handle:
        writer=csv.writer(handle,lineterminator='\n')
        counted='storyLosses dungeonLosses anyLossSec recoverySec goldShort stonesShort'.split()
        fields=('activeSec chapters rooms attack hp gold stones keys goldIn stonesIn keysIn goldSpent stonesSpent keysSpent '
                'gearGold gearStones townGold upgrades equippedLevels draws pets orders stamps sweeps builds plaza siteLevels '
                'boosts wood masonry crystals adSingles adDoubles adGold adStones adKeys').split()
        observed=('firstDraftSec firstBuildSec firstUpgradeSec firstDrawSec firstDungeonSec firstBundleSec firstVictorySec '
                  'anyLossSec firstLossChapter firstLossSec firstRetrySec recoverySec').split()
        writer.writerow(['arm','day','cutMinutes','accounts','finished','lostStory','lostDungeon','lostAny','recovered',
                         'shortGold','shortStones',*fields,*observed])
        for (arm,day,cut),rows in days.items():
            writer.writerow([arm,day,cut or '',len(rows),sum(r['chapters']==20 for r in rows),
                             *(sum(r[f]>0 for r in rows) for f in counted),
                             *(middle(r[f] for r in rows) for f in fields),
                             *(middle(r[f] for r in rows if r[f]>0) for f in observed)])
    battles=group_rows('attempts.csv',lambda r:(r['arm'],r['mode'],r['stage']))
    with (output/'EarnedChapters.csv').open('w',encoding='utf-8',newline='') as handle:
        writer=csv.writer(handle,lineterminator='\n')
        writer.writerow(['arm','chapter','accounts','firstTryWins','attempts','wins','firstBelowHalf','firstLowHpPct',
                         'firstAttack','winTurns','clearDay','clearSec','gold','stones','keys'])
        for (arm,mode,chapter),rows in sorted(battles.items()):
            if mode!=0:continue
            first={}
            for r in rows:first.setdefault(r['account'],r)
            won=[r for r in rows if r['result']=='win']
            writer.writerow([arm,chapter,len(first),sum(r['result']=='win' for r in first.values()),len(rows),len(won),
                             sum(r['lowestHpPct']<50 for r in first.values()),
                             *(middle(r[f] for r in first.values()) for f in ('lowestHpPct','attack')),
                             *(middle(r[f] for r in won) for f in ('turns','day','activeSec','gold','stones','keys'))])

