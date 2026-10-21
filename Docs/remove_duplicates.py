"""Removes the two cross-level duplicate questions found by the duplicate scan.
Keeps the first (lower-level) occurrence and removes the later one."""
p = 'Assets/QuestionClasses.cs'
d = open(p, encoding='utf-8', newline='').read()
L = d.split('\r\n')


def block_range(text_line_index):
    # walk back to the 'new Question(' line, forward to the closing '),' at the same indent
    s = text_line_index
    while L[s].strip() != 'new Question(':
        s -= 1
    indent = L[s][:len(L[s]) - len(L[s].lstrip())]
    e = text_line_index
    while L[e] != indent + '),':
        e += 1
    return s, e


def find_lines(snippet):
    return [i for i, l in enumerate(L) if snippet in l]


targets = [
    ('"Akibat tidak beradab dengan orang dewasa ialah?",', 0),   # Adab T4 copy of the Adab T3 question
    ('"Mengiringi jenazah hingga ke kubur adalah?",', 1),        # Adab T5 copy of the Adab T4 question
]
ranges = []
for snippet, which in targets:
    hits = find_lines(snippet)
    print(snippet, 'found at lines', [h + 1 for h in hits])
    s, e = block_range(hits[which])
    ranges.append((s, e))
    print('  removing lines', s + 1, '-', e + 1, ':', L[s + 1].strip())

for s, e in sorted(ranges, reverse=True):
    del L[s:e + 1]

open(p, 'w', encoding='utf-8', newline='').write('\r\n'.join(L))
print('done, file lines now', len(L))
