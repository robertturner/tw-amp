"""Worst-case stack depth per entry point, from an ARMv6-M ELF's disassembly.

Frame size per function = push{...}*4 + sub sp,#N. Indirect calls (blx rN) are
conservatively assumed to reach every function whose address is taken (appears
in a literal pool or initialised data). Exception entry adds 32 bytes.

usage: python stackdepth.py <objdump> <nm> <elf>
"""
import re, subprocess, sys
from functools import lru_cache

objdump, nm, elf = sys.argv[1:4]
dis = subprocess.run([objdump, '-d', '-C', '--no-show-raw-insn', elf], capture_output=True, text=True).stdout
full = subprocess.run([objdump, '-s', '-j', '.data', '-j', '.text', elf], capture_output=True, text=True).stdout

funcs, order = {}, []
cur = None
for line in dis.splitlines():
    m = re.match(r'^([0-9a-f]+) <(.+)>:$', line)
    if m:
        cur = m.group(2)
        funcs[cur] = dict(addr=int(m.group(1), 16), frame=0, calls=set(), indirect=False, dynamic=False)
        order.append(cur)
        continue
    if not cur or ':' not in line:
        continue
    ins = line.split(':', 1)[1].strip()
    f = funcs[cur]
    if m := re.match(r'push\s+\{([^}]*)\}', ins):
        f['frame'] += 4 * len(m.group(1).split(','))
    elif m := re.match(r'sub\s+sp,\s*#(\d+)', ins):
        f['frame'] += int(m.group(1))
    elif re.match(r'(sub\s+sp,\s*r|mov\s+sp,\s*r)', ins):
        f['dynamic'] = True
    if m := re.match(r'bl\s+[0-9a-f]+ <([^+>]+)>', ins):
        f['calls'].add(m.group(1))
    elif re.match(r'blx\s+r', ins):
        f['indirect'] = True
    elif m := re.match(r'b(?:\.n|\.w)?\s+[0-9a-f]+ <([^+>]+)>', ins):  # tail call
        if m.group(1) != cur:
            f['calls'].add(m.group(1))

# address-taken functions: any word in .text literal pools / .data equal to a function address|1
words = set()
for line in full.splitlines():
    m = re.match(r'^\s*[0-9a-f]+ ((?:[0-9a-f]{2,8} ?){1,4})', line)
    if m:
        for w in m.group(1).split():
            if len(w) == 8:
                words.add(int.from_bytes(bytes.fromhex(w), 'little'))
by_addr = {v['addr']: k for k, v in funcs.items()}
taken = {by_addr[w & ~1] for w in words if (w & 1) and (w & ~1) in by_addr}
# Vector-table entries and static constructors are address-taken but never called indirectly.
not_callbacks = re.compile(r'(_Handler|^EXTINT\d+|^_GLOBAL__sub_I|^frame_dummy|^register_tm_clones|^__do_global)$|^_GLOBAL__sub_I')
taken = {t for t in taken if not not_callbacks.search(t)}

@lru_cache(None)
def depth(fn, stack=()):
    f = funcs.get(fn)
    if f is None:
        return 0, [fn + '?']
    if fn in stack:
        return 0, [fn + ' (recursion)']
    targets = set(f['calls'])
    if f['indirect']:
        targets |= taken
    best, path = 0, []
    for t in targets:
        d, p = depth(t, stack + (fn,))
        if d > best:
            best, path = d, p
    return f['frame'] + best, [f"{fn}[{f['frame']}{'+VLA' if f['dynamic'] else ''}]"] + path

vectors = [l.split()[-1] for l in subprocess.run([nm, elf], capture_output=True, text=True).stdout.splitlines()]
roots = ['main'] + sorted({n for n in funcs if n.endswith('_Handler') or n.startswith('EXTINT')} - {'EXTINT0'})
print(f'address-taken (indirect targets): {sorted(taken)}')
for r in roots:
    d, p = depth(r)
    extra = 0 if r == 'main' else 32
    print(f'{r:22s} {d + extra:4d} bytes  ' + ' > '.join(p))
dyn = [n for n, f in funcs.items() if f['dynamic']]
print('functions with dynamic stack (VLA/alloca):', dyn)
