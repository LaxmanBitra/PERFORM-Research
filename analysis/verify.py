"""Recalculate the paired comparisons directly from the archived k6 summaries."""
import json
import math
from pathlib import Path
from statistics import mean, stdev
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
PAIRS = [('baseline','consolidated'), ('consolidated','projected'),
         ('nonsargable','sargable'), ('baseline','indexed')]

def check(actual, target):
    if not math.isclose(actual, target, abs_tol=1e-9, rel_tol=1e-10):
        raise ValueError(f'Mismatch: {actual} vs {target}')

def main():
    with ZipFile(ROOT/'data/PERFORM_Benchmark_Data.zip') as archive:
        refs = json.loads(archive.read('comparisons.json'))
        names = archive.namelist()
        used = set()
        print('Experiment | VUs | Latency reduction | Throughput gain | Rate ratio')
        for i, pair in enumerate(PAIRS, 1):
            for vu in (10,25,50,100):
                ref, = [r for r in refs if r['experiment']==f'E{i}' and r['virtual_users']==vu]
                values = []
                for side, cond in zip(('baseline','treatment'), pair):
                    runs = []
                    for repeat in range(1,6):
                        prefix = f'measured/E{i}/e{i}-{vu}vu-{cond}-r{repeat}'
                        name, = [s for s in names if s in (prefix+'.json',prefix+'-retry.json')]
                        used.add(name)
                        runs.append(json.loads(archive.read(name))['metrics'])
                    for label, metric, field in [('latency_ms','http_req_duration','avg'),
                                                  ('requests_per_second','http_reqs','rate')]:
                        obs = [m[metric]['values'][field] for m in runs]
                        for key, func in [('mean',mean),('sample_sd',stdev)]:
                            check(func(obs), ref[side][label][key])
                        values.append(mean(obs))
                a,x,b,y = values
                red, gain, ratio = 100*(1-b/a),100*(y/x-1),y/x
                check(red, ref['latency_reduction_percent'])
                check(gain, ref['throughput_increase_percent'])
                check(ratio, ref['throughput_ratio'])
                print(f'E{i:1} {vu:12} {red:17.2f}% {gain:17.2f}% {ratio:11.2f}x')
        if len(refs)!=16 or len(used)!=160 or used!={s for s in names if s.startswith('measured/')}:
            raise ValueError('Incomplete or duplicate run set')
        print('Verified 160 measured summaries and 16 comparisons.')
if __name__ == '__main__':
    main()
