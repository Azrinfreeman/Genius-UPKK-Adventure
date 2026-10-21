"""Builds the review table and validates the Ibadah Tahap 1 draft. Does NOT touch Assets/."""
import random, re, difflib, sys, collections
sys.path.insert(0, 'Docs')
from ibadah_tahap1_data import QUESTIONS

# balanced, reproducible spread of the correct answer over positions 0/1/2
n = len(QUESTIONS)
positions = [i % 3 for i in range(n)]
random.Random(7).shuffle(positions)

rows = []
for (topic, q, correct, wrong), pos in zip(QUESTIONS, positions):
    opts = list(wrong)
    opts.insert(pos, correct)
    rows.append((topic, q, opts, pos))


def norm(t):
    return re.sub(r'[^a-z0-9]', '', t.lower())


# existing bank (the level 2 block, lines 399-688, is the one being replaced, so it is excluded)
src = open('Assets/QuestionClasses.cs', encoding='utf-8').read().split('\n')
pat = re.compile(r'new Question\(\s*"(.*?)",\s*new List<string>', re.S)
bank = collections.Counter(pat.findall('\n'.join(src)))
for t in pat.findall('\n'.join(src[398:688])):
    bank[t] -= 1
bank_texts = [t for t, c in bank.items() if c > 0]
bank_norm = {norm(t): t for t in bank_texts}

problems = []
if n != 50:
    problems.append(f"count is {n}, expected 50")
seen = set()
for i, (topic, q, opts, pos) in enumerate(rows, 1):
    if len(opts) != 3:
        problems.append(f"#{i}: not 3 options")
    if len({o.strip().lower() for o in opts}) != 3:
        problems.append(f"#{i}: duplicate options")
    if any(not o.strip() for o in opts) or not q.strip():
        problems.append(f"#{i}: empty text")
    k = norm(q)
    if k in seen:
        problems.append(f"#{i}: duplicate within draft: {q}")
    seen.add(k)
    if k in bank_norm:
        problems.append(f"#{i}: EXACT duplicate of existing question: {q}")
    else:
        best = max(((difflib.SequenceMatcher(None, k, b).ratio(), t) for b, t in bank_norm.items()), default=(0, ''))
        if best[0] >= 0.85:
            problems.append(f"#{i}: near-duplicate ({best[0]:.2f}) of existing: {best[1]}  <-  {q}")
    if '"' in q or any('"' in o for o in opts):
        problems.append(f"#{i}: contains a double quote (needs escaping)")

dist = collections.Counter(pos for *_, pos in rows)
topics = collections.Counter(t for t, *_ in rows)
longest = sum(1 for _, q, opts, pos in rows if len(opts[pos]) == max(len(o) for o in opts))

with open('Docs/ibadah_tahap1_review.md', 'w', encoding='utf-8') as f:
    f.write("# Ibadah Tahap 1: draft for review\n\n")
    f.write("Status: **DRAFT, not in the game yet.** Please check every row for correctness against the "
            "KAFA syllabus (Syafie mazhab). Mark corrections next to the row number.\n\n")
    f.write(f"- Questions: {n}\n- Topics: " + ", ".join(f"{k} ({v})" for k, v in topics.items()) + "\n")
    f.write(f"- Correct-answer positions (0/1/2): {dict(sorted(dist.items()))}\n")
    f.write(f"- Questions where the correct answer is also the longest option: {longest}\n\n")
    f.write("| No | Topic | Question | Option A | Option B | Option C | Correct |\n|---|---|---|---|---|---|---|\n")
    for i, (topic, q, opts, pos) in enumerate(rows, 1):
        cells = [f"**{o}**" if j == pos else o for j, o in enumerate(opts)]
        f.write(f"| {i} | {topic} | {q} | {cells[0]} | {cells[1]} | {cells[2]} | {'ABC'[pos]} |\n")

print("questions:", n, "| positions:", dict(sorted(dist.items())), "| topics:", dict(topics))
print("correct == longest option:", longest, "of", n)
print("existing bank questions compared:", len(bank_texts))
print("PROBLEMS:" if problems else "No problems found.")
for p in problems:
    print(" -", p)
