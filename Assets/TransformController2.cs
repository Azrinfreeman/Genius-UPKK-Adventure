using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class TransformController2 : MonoBehaviour
{
    //  public static TransformController instance;
    public List<string> userCollection;
    public List<string> userIdCollection;
    public Transform childrenContentPrefab;

    private void Awake()
    {
        // instance = this;
    }

    public Transform contentHeight;

    public int children;

    public List<Transform> listClones;

    public bool isRank;

    [Header("For Ranking")]
    [SerializeField]
    private string rankingEndpoint = "";

    public RankingList rankings = new RankingList();

    [System.Serializable]
    public class Ranking
    {
        public string nama;
        public int score;

        public string id_ingame;
    }

    [System.Serializable]
    public class RankingList
    {
        public Ranking[] ranking;
    }

    // Start is called before the first frame update
    void Start()
    {
        children = 0;
        contentHeight = transform;
    }

    private RectTransform contentRect;
    private int appliedCount = -1;

    // Update is called once per frame
    void Update()
    {
        // Resizing the content every frame forces a UI layout rebuild, so only do it when the list changed
        if (listClones.Count == appliedCount)
        {
            return;
        }

        appliedCount = listClones.Count;
        children = listClones.Count;

        if (contentRect == null || contentRect.transform != contentHeight)
        {
            contentRect = contentHeight.GetComponent<RectTransform>();
        }

        contentRect.sizeDelta = new Vector2(1001, 200 * listClones.Count);
    }

    private void OnDisable()
    {
        if (isRank)
        {
            for (int i = 0; i < listClones.Count; i++)
            {
                //                Debug.Log("wr");
                Destroy(listClones[i].gameObject);
            }
            listClones.Clear();
        }
    }

    private void OnEnable()
    {
        children = 0;
        contentHeight = transform;
        appliedCount = -1;

        children = listClones.Count;

        contentHeight.GetComponent<RectTransform>().sizeDelta = new Vector2(
            1300,
            250 * listClones.Count
        );
        if (!isRank)
        {
            AddPrefab();
        }
        else
        {
            AddPrefabRanking();
        }
    }

    public void AddPrefabRanking()
    {
        StartCoroutine(fetchRanking());
    }

    IEnumerator fetchRanking()
    {
        userIdCollection.Clear();
        userCollection.Clear();

#if !UNITY_WEBGL || UNITY_EDITOR
        if (!string.IsNullOrEmpty(rankingEndpoint))
        {
            using (UnityWebRequest www = UnityWebRequest.Get(rankingEndpoint))
            {
                yield return www.SendWebRequest();
                if (
                    www.result == UnityWebRequest.Result.ConnectionError
                    || www.result == UnityWebRequest.Result.ProtocolError
                )
                {
                    Debug.LogWarning(www.error);
                }
                else
                {
                    rankings = JsonUtility.FromJson<RankingList>(www.downloadHandler.text);
                    if (rankings != null && rankings.ranking != null)
                    {
                        PopulateRankingRows(rankings.ranking);
                    }
                }
            }
            yield break;
        }
#endif
        PopulateLocalRanking();
        yield return null;
    }

    private void PopulateLocalRanking()
    {
        List<Ranking> localEntries = new List<Ranking>();
        for (int i = 0; i < 20; i++)
        {
            string playerName = PlayerPrefs.GetString("Player_" + i);
            if (string.IsNullOrEmpty(playerName))
            {
                continue;
            }

            localEntries.Add(
                new Ranking
                {
                    nama = playerName,
                    id_ingame = PlayerPrefs.GetString("Playerid_" + i),
                    score = PlayerPrefs.GetInt("StarsCollected_" + i),
                }
            );
        }

        localEntries.Sort((a, b) => b.score.CompareTo(a.score));
        rankings = new RankingList { ranking = localEntries.ToArray() };
        PopulateRankingRows(rankings.ranking);
    }

    private void PopulateRankingRows(Ranking[] entries)
    {
        if (entries == null)
        {
            return;
        }

        for (int i = 0; i < entries.Length; i++)
        {
            Transform content = Instantiate(
                childrenContentPrefab,
                new Vector3(0, 0, 0),
                Quaternion.identity
            );
            content.SetParent(transform);
            content.localScale = new Vector3(1, 1, 1);
            content.localPosition = new Vector3(0, 0, 0);

            listClones.Add(content);
        }

        string currentPlayer = PlayerPrefs.GetString("CurrentPlayer_");
        string currentPlayerId = PlayerPrefs.GetString("CurrentPlayerid_");

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].nama.Equals(currentPlayer) && entries[i].id_ingame.Equals(currentPlayerId))
            {
                listClones[i].transform.GetChild(0).GetComponent<Image>().color = new Color32(
                    144,
                    0,
                    255,
                    255
                );
            }

            listClones[i]
                .transform.GetChild(0)
                .transform.GetChild(0)
                .GetComponent<TextMeshProUGUI>()
                .text = (i + 1).ToString() + ". ";
            listClones[i]
                .transform.GetChild(0)
                .transform.GetChild(1)
                .GetComponent<TextMeshProUGUI>()
                .text = entries[i].nama;
            listClones[i]
                .transform.GetChild(0)
                .transform.GetChild(2)
                .GetComponent<TextMeshProUGUI>()
                .text = entries[i].score.ToString();
        }
    }

    public void AddPrefab()
    {
        userIdCollection.Clear();
        userCollection.Clear();
        for (int i = 0; i < 20; i++)
        {
            //Debug.Log(i);
            //Debug.Log(PlayerPrefs.GetString("Player_" + i));

            string str = PlayerPrefs.GetString("Player_" + i);
            if (string.IsNullOrEmpty(str) == true)
            {
                // Debug.Log("null");
            }
            else
            {
                //  Debug.Log("addedd");
                //  Debug.Log(i);

                userCollection.Add("Player_" + i);
                userIdCollection.Add("Playerid_" + i);
                //if not empty add to content
                Transform content = Instantiate(
                    childrenContentPrefab,
                    new Vector3(0, 0, 0),
                    Quaternion.identity
                );
                content.SetParent(transform);
                content.localScale = new Vector3(1, 1, 1);
                content.localPosition = new Vector3(0, 0, 0);
                int l = i + 1;
                content
                    .transform.GetChild(0)
                    .transform.GetChild(0)
                    .GetComponent<TextMeshProUGUI>()
                    .text = userCollection.Count.ToString();
                listClones.Add(content);
            }
        }
    }

    public void ClearChildrenAndDismiss()
    {
        for (int i = 0; i < listClones.Count; i++)
        {
            //            Debug.Log("wr");
            Destroy(listClones[i].gameObject);
        }
        listClones.Clear();
        transform.parent.transform.parent.transform.parent.GetComponent<Animator>().Play("dismiss");
    }

    public void DismissPlayerSelect()
    {
        for (int i = 0; i < listClones.Count; i++)
        {
            Debug.Log("wr");
            Destroy(listClones[i].gameObject);
        }
        listClones.Clear();
        transform.parent.transform.parent.transform.parent.GetComponent<Animator>().Play("dismiss");
    }
}
