using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class QuestionController : MonoBehaviour
    {
        private const int QUESTIONS_PER_ROUND = 5;
        private const int MAX_LEVEL_WITH_THREE_OPTIONS = 12;
        private const int STARS_PER_CORRECT_ANSWER = 10;

        private static readonly Color32 NormalColor = new Color32(255, 255, 255, 255);
        private static readonly Color32 DisabledColor = new Color32(77, 99, 243, 255);
        private static readonly Color32 CorrectColor = new Color32(54, 217, 42, 255);

        public static System.Random rnd = new();

        public int level;

        public int questionNumber;
        public int numCount;
        public TextMeshProUGUI textNumCount;
        public TextMeshProUGUI questionText;
        public List<Transform> buttonParents;

        public int buttonNum;

        public Transform tick;
        public Transform cross;

        //hold answers in array
        public List<string> answerArray = new List<string>();

        private AudioSource rewardedSound;
        private AudioSource yaySound;
        private AudioSource wrongSound;
        private AudioSource awwSound;
        private AudioSource notificationSound;

        // Shuffled question indexes for the current round, so a question is not repeated within it
        private readonly List<int> questionDeck = new List<int>();

        private int OptionCount => level <= MAX_LEVEL_WITH_THREE_OPTIONS ? 3 : 4;

        void Start()
        {
            numCount = 0;
            UpdateCounterText();
        }

        public void showQuestion()
        {
            StartCoroutine(showQuest());
        }

        public void ResetButton()
        {
            for (int i = 0; i < OptionCount; i++)
            {
                SetButtonState(i, true, NormalColor);
            }
        }

        public void CorrectButtonFunction(int buttonNum)
        {
            StartCoroutine(roundCollected(buttonNum));
        }

        IEnumerator roundCollected(int buttonNum)
        {
            DisableAllButtons();

            AudioSource rewarded = GetSound(ref rewardedSound, "rewarded");
            if (rewarded != null && !rewarded.isPlaying)
            {
                rewarded.Play();
                GetSound(ref yaySound, "yay")?.Play();
            }

            buttonParents[buttonNum].GetComponent<Image>().color = CorrectColor;

            ScoreController.instance.AddScore(STARS_PER_CORRECT_ANSWER);
            tick.gameObject.SetActive(true);
            yield return new WaitForSeconds(2f);
            tick.gameObject.SetActive(false);

            yield return new WaitForSeconds(0.3f);

            RepeatQuestion();
        }

        public void RepeatQuestion()
        {
            numCount++;
            if (numCount < QUESTIONS_PER_ROUND)
            {
                UpdateCounterText();
                showQuestion();
            }
            else
            {
                numCount = 0;
                questionDeck.Clear();
                transform.GetComponent<Animator>().Play("QuestionHide");
            }
        }

        void DisableAllButtons()
        {
            for (int i = 0; i < OptionCount; i++)
            {
                SetButtonState(i, false, DisabledColor);
            }
        }

        void EnableAllButtons()
        {
            for (int i = 0; i < OptionCount; i++)
            {
                buttonParents[i].GetComponent<Button>().enabled = true;
            }
        }

        private void SetButtonState(int index, bool enabled, Color32 color)
        {
            buttonParents[index].GetComponent<Button>().enabled = enabled;
            buttonParents[index].GetComponent<Image>().color = color;
        }

        private void UpdateCounterText()
        {
            textNumCount.text = (Mathf.Min(numCount, QUESTIONS_PER_ROUND - 1) + 1).ToString();
        }

        private AudioSource GetSound(ref AudioSource cache, string objectName)
        {
            if (cache == null)
            {
                GameObject soundObject = GameObject.Find(objectName);

                if (soundObject != null)
                {
                    cache = soundObject.GetComponent<AudioSource>();
                }
            }

            return cache;
        }

        // Draws the next question index from a shuffled deck, refilling it when it runs out
        private int DrawQuestionIndex(int questionCount)
        {
            if (questionDeck.Count == 0)
            {
                for (int i = 0; i < questionCount; i++)
                {
                    questionDeck.Add(i);
                }

                Shuffle(questionDeck);
            }

            int index = questionDeck[questionDeck.Count - 1];
            questionDeck.RemoveAt(questionDeck.Count - 1);

            return index;
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);

                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        IEnumerator showQuest()
        {
            if (
                QuestionClasses.instance == null
                || level < 1
                || level > QuestionClasses.instance.levels.Count
                || QuestionClasses.instance.levels[level - 1].questions.Count == 0
            )
            {
                Debug.LogError("[QuestionController] No questions available for level " + level);

                HideQuestion();

                yield break;
            }

            List<QuestionClasses.Question> questions = QuestionClasses
                .instance
                .levels[level - 1]
                .questions;

            // A new round starts a fresh deck
            if (numCount == 0)
            {
                questionDeck.Clear();
            }

            questionNumber = DrawQuestionIndex(questions.Count);

            QuestionClasses.Question question = questions[questionNumber];

            int optionCount = OptionCount;

            if (question.answerButton.Count < optionCount)
            {
                Debug.LogError(
                    "[QuestionController] Question has fewer than "
                        + optionCount
                        + " options: "
                        + question.question
                );

                HideQuestion();

                yield break;
            }

            questionText.text = question.question;

            // Shuffle the options, then find where the correct one ended up
            List<int> optionOrder = new List<int>();
            for (int i = 0; i < optionCount; i++)
            {
                optionOrder.Add(i);
            }

            Shuffle(optionOrder);

            answerArray.Clear();
            buttonNum = 0;

            for (int i = 0; i < optionCount; i++)
            {
                answerArray.Add(question.answerButton[optionOrder[i]]);

                if (optionOrder[i] == question.AnswerOnButton)
                {
                    buttonNum = i;
                }
            }

            int correctButton = buttonNum;

            for (int i = 0; i < buttonParents.Count; i++)
            {
                buttonParents[i].gameObject.SetActive(i < optionCount);
            }

            for (int i = 0; i < optionCount; i++)
            {
                Button button = buttonParents[i].GetComponent<Button>();
                button.onClick.RemoveAllListeners();

                if (i == correctButton)
                {
                    button.onClick.AddListener(() => CorrectButtonFunction(correctButton));
                }
                else
                {
                    button.onClick.AddListener(() => buttonFunction());
                }

                buttonParents[i].GetChild(0).GetComponent<TextMeshProUGUI>().text = answerArray[i];
                buttonParents[i].GetComponent<Image>().color = NormalColor;
            }

            AudioSource notification = GetSound(ref notificationSound, "Notification");
            if (notification != null && !notification.isPlaying)
            {
                notification.Play();
            }

            yield return new WaitForSeconds(1.2f);
            EnableAllButtons();
        }

        private void buttonFunction()
        {
            StartCoroutine(incorrectAnswer());
        }

        IEnumerator incorrectAnswer()
        {
            DisableAllButtons();

            AudioSource wrong = GetSound(ref wrongSound, "wrong");
            if (wrong != null && !wrong.isPlaying)
            {
                wrong.Play();
                GetSound(ref awwSound, "aww")?.Play();
            }

            // Show the right answer
            buttonParents[buttonNum].GetComponent<Image>().color = CorrectColor;
            cross.gameObject.SetActive(true);
            yield return new WaitForSeconds(2f);
            cross.gameObject.SetActive(false);

            RepeatQuestion();
        }

        public void HideQuestion()
        {
            transform.gameObject.SetActive(false);
        }
    }
}
