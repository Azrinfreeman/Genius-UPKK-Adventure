# Implementation Plan: Ibadah Tahap 1 Questions

Status: **PROPOSED. Nothing has been generated or changed yet.**
Target: `Assets/QuestionClasses.cs`, level 2 (`//level 2 IBADAH 1`, lines ~399-688).

---

## 1. What is wrong today
Level 2 (Ibadah Tahap 1) is a copy of level 3 (Sirah Tahap 1): the same 50 Sirah questions.
Anyone picking **Ibadah > Tahap 1** gets Sirah questions. The bank needs real Ibadah content.

## 2. Scope
**In scope (required):** replace the level 2 block with ~50 new Ibadah Tahap 1 questions.

**Needs your decision (Section 8):** whether you also want new questions for the other Tahap 1 topics
(Akidah, Sirah, Adab). They exist already, so the default is **no**. I'd audit them instead (see 6).

## 3. Format (matched to the existing bank)
Each question is one entry in the existing C# shape:

```csharp
new Question(
    "Apakah maksud solat?",
    new List<string> { "Doa dan pujian kepada Allah", "Berlari", "Tidur" },
    0
),
```

Rules, copied from how the current levels behave:
- Level 2 is <= 12, so **exactly 3 options** per question.
- The last number is the index (0-2) of the correct option.
- Bahasa Malaysia, short stems (existing average is ~37 characters; I'll keep most under 60).
- The code shuffles option order at runtime, so source order does not decide the answer position.
  Even so, I'll spread the correct index roughly evenly over 0/1/2. The current Tahap 1 banks are skewed
  (Adab T1 has the correct answer at index 0 in all 49 questions).
- Same 50-question size as the other Tahap 1 levels, in a `new Levels { questions = new List<Question> { ... } }` block.

## 4. Content plan (Tahap 1 = beginner level)
Draft topic split, to be **replaced by your syllabus if you have one**:

| Area | Approx. count | Examples of what it covers |
|---|---|---|
| Rukun Islam | 8 | the five pillars, their order, the meaning of each |
| Bersuci basics | 10 | clean vs unclean, water for purifying, istinjak (simple), washing hands |
| Wuduk (introductory) | 8 | when and why we make wuduk, simple steps. Details stay in Tahap 2 |
| Solat basics | 14 | 5 daily prayers, rough times, rakaat counts, azan/iqamah, facing the Kiblat |
| Puasa, zakat, haji (intro) | 7 | Ramadan, fasting basics, meaning of zakat and haji |
| Adab ibadah / doa asas | 3 | simple everyday supplications and conduct linked to ibadah |

To avoid overlap, I'll keep wuduk, tayamum, najis and hadas to the **intro** level, because Tahap 2 (level 6) and
Tahap 3 (level 10) already cover those in detail. I'll also check the new questions against every existing level
for exact or near-duplicate wording.

## 5. Workflow (nothing touches the game until you approve)
1. **Backup** `QuestionClasses.cs` to `Backups/QuestionClasses.cs.bak` (outside `Assets/`, so Unity ignores it).
   This project has no git history, so this is the only undo.
2. **Draft** the 50 questions into a plain review file: `Docs/ibadah_tahap1_review.md`
   (a table: no. / question / 3 options / correct answer / topic). Not in `Assets/`.
3. **You (or a qualified ustaz/ustazah) review** the draft. I flag anything I'm less sure of.
4. **Revise** from your feedback.
5. **Convert and insert:** a small script turns the approved table into the C# block and replaces lines 399-688.
6. **Validate with a script:**
   - exactly 50 questions, exactly 3 options each, answer index 0-2;
   - no empty text, no duplicate options inside a question;
   - no question text duplicated anywhere in the other 19 levels;
   - quotes and apostrophes are escaped so the C# still compiles.
7. **Check in Unity** (the same MCP method as before):
   - compile with 0 errors;
   - pick **Ibadah > Tahap 1** from the menu, and confirm level 2 loads and the questions are Ibadah;
   - run an automated pass of the full level, with no freeze and the correct answer on the right button;
   - the cross-level duplicate scan reports 0 duplicates for level 2.

## 6. Follow-up audit (optional, read-only)
While reading the Tahap 1 banks I noticed likely stray questions, for example Adab T1 starts with
*"Kita mesti mencintai Nabi dengan cara..."* (reads like Sirah) and Ibadah T2 starts with
*"Contoh meneladani Ulul Azmi..."* (reads like Akidah). I can list every question whose wording looks off-topic for
its level, as a report only, so you can decide what to move. It would not change any file.

## 7. Accuracy and responsibility
I can draft fluent Malay quiz questions, but I'm not a religious authority. Fiqh details (wuduk, solat, puasa) must
be **checked by a qualified teacher against the Syafie mazhab and your textbook/KAFA syllabus** before release.
These questions teach children, so **step 3 is not optional**. I'll mark any item I'm unsure about instead of
guessing, and I won't invent hadith or Quran citations.

## 8. Open questions (defaults in bold)
1. Do you have the **KAFA Tahap 1 Ibadah syllabus or textbook outline** I should follow? **If not, I use the topic split in Section 4.**
2. Question count: **50** (like the other levels), or a different number?
3. Scope: **Ibadah Tahap 1 only**, or also regenerate Akidah/Sirah/Adab Tahap 1?
4. Language style: **simple Bahasa Malaysia for young children** (as in the existing banks).
5. Who reviews the content before it goes in? **You or a ustaz/ustazah.**
