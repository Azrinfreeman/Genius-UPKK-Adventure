"""Replaces the level 2 (Ibadah Tahap 1) block in Assets/QuestionClasses.cs with the approved questions."""
import sys, io, contextlib

sys.path.insert(0, 'Docs')
with contextlib.redirect_stdout(io.StringIO()):
    import ibadah_tahap1_build as b

rows = b.rows
assert len(rows) == 50


def esc(s):
    return s.replace(chr(92), chr(92) * 2).replace('"', chr(92) + '"')


block = [' ' * 20 + 'new Levels', ' ' * 20 + '{', ' ' * 24 + 'questions = new List<Question>', ' ' * 24 + '{']
for topic, q, opts, pos in rows:
    block += [
        ' ' * 28 + 'new Question(',
        ' ' * 32 + '"%s",' % esc(q),
        ' ' * 32 + 'new List<string> { ' + ', '.join('"%s"' % esc(o) for o in opts) + ' },',
        ' ' * 32 + str(pos),
        ' ' * 28 + '),',
    ]
block += [' ' * 24 + '},', ' ' * 20 + '},']

p = 'Assets/QuestionClasses.cs'
d = open(p, encoding='utf-8', newline='').read()
L = d.split('\r\n')
i2 = [i for i, l in enumerate(L) if '//level 2 IBADAH 1' in l][0]
i3 = [i for i, l in enumerate(L) if '//level 3 Sirah Tahap 1' in l][0]
assert L[i2 + 1].strip() == 'new Levels' and L[i3 - 1].strip() == '},' and L[i3 - 2].strip() == '},'
new = L[:i2 + 1] + block + L[i3:]
open(p, 'w', encoding='utf-8', newline='').write('\r\n'.join(new))
print('replaced lines', i2 + 2, '-', i3, 'with', len(block), 'lines; file lines', len(L), '->', len(new))
