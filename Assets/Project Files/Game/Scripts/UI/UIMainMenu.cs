using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Watermelon
{
    public class UIMainMenu : UIPage
    {
        [SerializeField]
        RectTransform safeAreaRectTransform;

        [Space]
        [SerializeField]
        Button current;

        [SerializeField]
        Button level1;

        [Space]
        [SerializeField]
        Button level2;

        [SerializeField]
        Button level3;

        [SerializeField]
        Button level4;

        [SerializeField]
        Button quitButton;

        private VideoPlayer backgroundVideo;
        private RawImage backgroundImage;
        private Vector2 fittedParentSize;

        public void ResetData()
        {
            StartCoroutine(Reset());
        }

        public void RestartApp()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>(
                "currentActivity"
            );

            activity.Call("finish"); // close Unity activity

            AndroidJavaObject pm = activity.Call<AndroidJavaObject>("getPackageManager");
            AndroidJavaObject intent = pm.Call<AndroidJavaObject>(
                "getLaunchIntentForPackage",
                activity.Call<string>("getPackageName")
            );
            intent.Call<AndroidJavaObject>("addFlags", 0x10000000); // FLAG_ACTIVITY_NEW_TASK
            activity.Call("startActivity", intent);
#else
            SceneManager.LoadScene(0);
#endif
        }

        IEnumerator Reset()
        {
            ResetMissionController.instance.ResetLevel();
            PlayerPrefs.DeleteAll();
            SaveController.DeleteSaveFile();

            // DDOLCleaner.Instance.DestroyRegisteredDDOLObjects();
            Debug.Log("Save files are removed!");
            yield return new WaitForSeconds(1f);
            SceneManager.LoadScene(0);
            yield return new WaitForSeconds(1f);
            //DDOLCleaner.Instance.Reinit();
            yield return !Application.isPlaying;
        }

        public override void Init()
        {
            NotchSaveArea.RegisterRectTransform(safeAreaRectTransform);

            current.onClick.AddListener(OnPlayButtonClicked1);
            level1.onClick.AddListener(OnPlayButtonClicked1);
            level2.onClick.AddListener(OnPlayButtonClicked2);
            level3.onClick.AddListener(OnPlayButtonClicked3);
            level4.onClick.AddListener(OnPlayButtonClicked4);
#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR
            if (quitButton != null)
            {
                Destroy(quitButton.gameObject);
            }
#else
            quitButton.onClick.AddListener(OnQuitButtonClicked);
#endif
        }

        #region Show/Hide

        public override void PlayShowAnimation()
        {
            SetBackgroundVideoPlaying(true);

            UIController.OnPageOpened(this);
        }

        public override void PlayHideAnimation()
        {
            SetBackgroundVideoPlaying(false);

            UIController.OnPageClosed(this);
        }

        // The menu background video must not keep decoding (and holding its render texture) while a world is loaded
        private void SetBackgroundVideoPlaying(bool isPlaying)
        {
            if (backgroundVideo == null)
            {
                backgroundVideo = FindAnyObjectByType<VideoPlayer>(FindObjectsInactive.Include);

                if (backgroundVideo == null)
                {
                    return;
                }

                // The video fills its render texture exactly, the image below then covers the screen
                backgroundVideo.aspectRatio = VideoAspectRatio.Stretch;

#if UNITY_WEBGL && !UNITY_EDITOR
                backgroundVideo.source = VideoSource.Url;
                backgroundVideo.url = System.IO.Path.Combine(Application.streamingAssetsPath, "mainmenu.mp4");
                backgroundVideo.audioOutputMode = VideoAudioOutputMode.None;
                backgroundVideo.prepareCompleted -= OnBackgroundVideoPrepared;
                backgroundVideo.prepareCompleted += OnBackgroundVideoPrepared;
#endif
            }

            if (isPlaying)
            {
                FitBackgroundVideo();

                if (!backgroundVideo.isPlaying)
                {
                    backgroundVideo.Play();
                }
            }
            else
            {
                backgroundVideo.Stop();

                if (backgroundVideo.targetTexture != null)
                {
                    backgroundVideo.targetTexture.Release();
                }
            }
        }

        private void OnBackgroundVideoPrepared(VideoPlayer source)
        {
            FitBackgroundVideo();
        }

        // Scales the video image to cover the whole parent (like CSS "cover"), so any screen shape or resolution stays filled
        private void FitBackgroundVideo()
        {
            if (backgroundVideo == null || backgroundVideo.targetTexture == null)
            {
                return;
            }

            float videoWidth = backgroundVideo.clip != null ? backgroundVideo.clip.width : backgroundVideo.width;
            float videoHeight = backgroundVideo.clip != null ? backgroundVideo.clip.height : backgroundVideo.height;
            if (videoWidth <= 0 || videoHeight <= 0)
            {
                videoWidth = 538f;
                videoHeight = 720f;
            }

            if (backgroundImage == null)
            {
                foreach (RawImage image in GetComponentsInChildren<RawImage>(true))
                {
                    if (image.texture == backgroundVideo.targetTexture)
                    {
                        backgroundImage = image;

                        break;
                    }
                }

                if (backgroundImage == null)
                {
                    return;
                }
            }

            RectTransform imageRect = backgroundImage.rectTransform;
            RectTransform parentRect = imageRect.parent as RectTransform;

            if (parentRect == null)
            {
                return;
            }

            Vector2 parentSize = parentRect.rect.size;

            if (parentSize.x <= 0 || parentSize.y <= 0)
            {
                return;
            }

            float videoAspect = videoWidth / videoHeight;
            float width = parentSize.x;
            float height = width / videoAspect;

            if (height < parentSize.y)
            {
                height = parentSize.y;
                width = height * videoAspect;
            }

            imageRect.anchorMin = imageRect.anchorMax = imageRect.pivot = new Vector2(0.5f, 0.5f);
            imageRect.anchoredPosition = Vector2.zero;
            imageRect.sizeDelta = new Vector2(width, height);

            fittedParentSize = parentSize;
        }

        private void Update()
        {
            // Screen size or orientation changed while the menu is visible
            if (backgroundImage != null && backgroundImage.rectTransform.parent is RectTransform parentRect && parentRect.rect.size != fittedParentSize)
            {
                FitBackgroundVideo();
            }
        }

        #endregion

        #region Buttons

        public void OnPlayButtonClick0()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            Overlay.Show(
                0.3f,
                () =>
                {
                    UIController.HidePage<UIMainMenu>();

                    GameController.LoadCurrentWorld();

                    Overlay.Hide(0.3f, null);
                }
            );
        }

        public void OnPlayButtonClicked1()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            Overlay.Show(
                0.3f,
                () =>
                {
                    UIController.HidePage<UIMainMenu>();

                    GameController.LoadLevel1();

                    Overlay.Hide(0.3f, null);
                }
            );
        }

        public void OnPlayButtonClicked2()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            Overlay.Show(
                0.3f,
                () =>
                {
                    UIController.HidePage<UIMainMenu>();

                    GameController.LoadLevel2();

                    Overlay.Hide(0.3f, null);
                }
            );
        }

        public void OnPlayButtonClicked3()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            Overlay.Show(
                0.3f,
                () =>
                {
                    UIController.HidePage<UIMainMenu>();

                    GameController.LoadLevel3();

                    Overlay.Hide(0.3f, null);
                }
            );
        }

        public void OnPlayButtonClicked4()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            Overlay.Show(
                0.3f,
                () =>
                {
                    UIController.HidePage<UIMainMenu>();

                    GameController.LoadLevel4();

                    Overlay.Hide(0.3f, null);
                }
            );
        }

        public void OnQuitButtonClicked()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        #endregion
    }
}
