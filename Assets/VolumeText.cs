using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class VolumeText : MonoBehaviour
    {
        public float value;

        private Slider slider;
        private TextMeshProUGUI label;
        private float shownValue = -1f;

        void Awake()
        {
            slider = transform.parent.transform.parent.GetComponent<Slider>();
            label = GetComponent<TextMeshProUGUI>();
        }

        void Update()
        {
            value = slider.value * 100;

            // Only rebuild the text when the slider actually moved
            if (value == shownValue)
            {
                return;
            }

            shownValue = value;
            label.text = value.ToString("00") + "%";
        }
    }
}
