using System;
using UnityEngine;
using UnityEngine.UI;

namespace OccultNews
{
    /// <summary>
    /// Shows a headline vertically while idle. Focusing the underlying input field
    /// swaps in its ordinary horizontal editing view.
    /// </summary>
    public class HeadlineInput : MonoBehaviour
    {
        public InputField Input;
        public RectTransform Idle;
        public GameObject Editing;
        public Action<RectTransform, string> Draw;
        bool? shown;

        void LateUpdate()
        {
            var on = Input.isFocused;
            if (shown == on) return;
            shown = on;
            Editing.SetActive(on);
            Idle.gameObject.SetActive(!on);
            if (!on)
            {
                for (var i = Idle.childCount - 1; i >= 0; i--)
                {
                    var child = Idle.GetChild(i).gameObject;
                    child.SetActive(false);
                    Destroy(child);
                }
                Draw(Idle, Input.text);
            }
            NotebookApp.WarmFonts(transform);
        }
    }
}
