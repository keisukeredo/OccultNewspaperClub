using UnityEngine;
using UnityEngine.UI;

namespace OccultNews
{
    /// <summary>
    /// Slides the page up while the on-screen keyboard would cover the focused input field.
    /// </summary>
    public class KeyboardAvoider : MonoBehaviour
    {
        const float Margin = 56f; // Room below the field for wrapped lines, in design units.
        const float PollInterval = 0.1f;

        public InputField Input;
        public RectTransform Page;

        readonly Vector3[] corners = new Vector3[4];
        float covered;
        float nextPoll;

        void LateUpdate()
        {
            if (Input == null || Page == null) return;
            var editing = Input.isFocused && TouchScreenKeyboard.isSupported;
            if (!editing) covered = 0;
            else if (Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + PollInterval;
                covered = CoveredHeight();
            }

            var lift = 0f;
            var parentScale = Page.parent.lossyScale.y;
            if (covered > 0 && parentScale > 0)
            {
                // Overlay canvas: world units are screen pixels from the bottom.
                ((RectTransform)Input.transform).GetWorldCorners(corners);
                var resting = corners[0].y - Page.anchoredPosition.y * parentScale;
                var needed = covered + Margin * Page.lossyScale.y - resting;
                lift = Mathf.Max(0, needed) / parentScale;
            }

            var now = Page.anchoredPosition.y;
            if (Mathf.Approximately(now, lift)) return;
            now = Mathf.Abs(now - lift) < 0.5f ? lift : Mathf.Lerp(now, lift, 1 - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            Page.anchoredPosition = new Vector2(0, now);
        }

        /// <summary>Height of the screen, in pixels, hidden behind the keyboard.</summary>
        static float CoveredHeight()
        {
            var height = TouchScreenKeyboard.visible ? TouchScreenKeyboard.area.height : 0f;
#if UNITY_ANDROID && !UNITY_EDITOR
            height = Mathf.Max(height, AndroidImeHeight());
#endif
            return height;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static int imeType = -1;

        static float AndroidImeHeight()
        {
            try
            {
                if (imeType < 0)
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        imeType = version.GetStatic<int>("SDK_INT") >= 30 ? 0 : int.MaxValue;
                    if (imeType == 0)
                        using (var type = new AndroidJavaClass("android.view.WindowInsets$Type"))
                            imeType = type.CallStatic<int>("ime");
                }
                if (imeType == int.MaxValue) return 0;

                using (var window = UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow"))
                using (var decor = window.Call<AndroidJavaObject>("getDecorView"))
                using (var insets = decor.Call<AndroidJavaObject>("getRootWindowInsets"))
                {
                    if (insets == null || !insets.Call<bool>("isVisible", imeType)) return 0;
                    using (var ime = insets.Call<AndroidJavaObject>("getInsets", imeType))
                    {
                        var windowHeight = decor.Call<int>("getHeight");
                        if (windowHeight <= 0) return 0;
                        return ime.Get<int>("bottom") * (float)Screen.height / windowHeight;
                    }
                }
            }
            catch (AndroidJavaException)
            {
                return 0;
            }
        }
#endif
    }
}
