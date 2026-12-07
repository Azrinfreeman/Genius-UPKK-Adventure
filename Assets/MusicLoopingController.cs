using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class MusicLoopingController : MonoBehaviour
    {
        public List<AudioSource> audioSources;
        public int currentAudio;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            if (audioSources == null || audioSources.Count == 0)
            {
                return;
            }

            currentAudio = 0;
            AudioSource source = audioSources[currentAudio];
            if (source != null && source.clip != null && source.enabled && source.gameObject.activeInHierarchy)
            {
                source.Play();
            }
        }

        // Update is called once per frame

        public void CheckForLoopingAudio()
        {
            if (audioSources == null || audioSources.Count == 0 || audioSources[0] == null || audioSources[0].clip == null)
            {
                return;
            }

            audioSources[0].time = audioSources[0].clip.length;
        }

        void Update()
        {
            if (audioSources == null || audioSources.Count == 0)
            {
                return;
            }

            AudioSource current = audioSources[currentAudio];
            if (current == null || current.clip == null || current.clip.length <= 0f)
            {
                return;
            }

            if (current.time >= current.clip.length && !current.isPlaying)
            {
                currentAudio++;
                if (currentAudio > audioSources.Count - 1)
                {
                    currentAudio = 0;
                }

                AudioSource next = audioSources[currentAudio];
                if (next != null && next.clip != null && next.enabled && next.gameObject.activeInHierarchy)
                {
                    next.Play();
                }
            }
        }
    }
}
