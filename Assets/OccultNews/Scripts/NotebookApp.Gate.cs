using OccultNews.SceneGate;
using UnityEngine;
using UnityEngine.UI;

namespace OccultNews
{
    // The search that comes before the field, and the NSDK credit on the cover.
    public partial class NotebookApp
    {
        const string CreditText = "場所の認識にNiantic Spatialを使用";
        const string CreditLogo = "OccultCredits/niantic-spatial-logo";

        [Header("場所の条件")]
        [Tooltip("オフにすると、場所を探さずに現場へ進みます。")]
        [SerializeField] bool requirePlace = true;
        [SerializeField] SceneRequirement placeRequirement = SceneRequirement.Of(SceneChannel.Ground);
        [Tooltip("画面のうち、この割合以上を占めたら見つかったとみなします。")]
        [SerializeField, Range(0.01f, 1f)] float placeMinCoverage = 0.1f;
        [Tooltip("この秒数だけ映り続けたら見つかったとみなします。")]
        [SerializeField, Min(0f)] float placeHoldSeconds = 0.6f;

        SceneGateController gate;
        RectTransform searchBar;
        string searchShown;

        /// <summary>What the next visit to the field requires. Later issues can set their own.</summary>
        public SceneRequirement PlaceRequirement
        {
            get => placeRequirement;
            set
            {
                placeRequirement = value;
                state.PlaceFound = false;
            }
        }

        /// <summary>Channels found and the kind of ground seen, for choosing how traces look.</summary>
        public SceneChannel FoundPlace => gate.Flow.Found;
        public SceneChannel FoundGround => gate.Flow.Ground;

        bool NeedsSearch => requirePlace && !state.PlaceFound && !state.Thin &&
                            placeRequirement != null && !placeRequirement.IsEmpty;

        void EnsureGate()
        {
            gate = SceneGateController.Create(gameObject, placeMinCoverage, placeHoldSeconds);
        }

        void BeginSearch()
        {
            state.Screen = NotebookScreen.Search;
            gate.Require(placeRequirement, () =>
            {
                state.PlaceFound = true;
                OpenField();
            });
            if (state.Screen == NotebookScreen.Search) RequestRefresh();
        }

        void LeaveSearch()
        {
            gate.Cancel();
            state.Screen = state.TodayScreen();
            RequestRefresh();
        }

        string SearchKey()
        {
            var f = gate.Flow;
            return f.State + "/" + f.StepIndex + "/" + f.ShowAdvice + "/" + (gate.Simulation != null ? gate.Simulation.Shown : SceneChannel.None);
        }

        void Update()
        {
            if (state.Screen != NotebookScreen.Search || refreshQueued) return;
            if (gate.Flow.State == SceneGateState.Passed) return;
            if (searchShown != SearchKey())
            {
                RefreshNow();
                return;
            }
            if (searchBar != null) searchBar.sizeDelta = new Vector2((W - 56) * gate.Flow.Progress, searchBar.sizeDelta.y);
        }

        void BuildSearch()
        {
            var p = screenRoot;
            var f = gate.Flow;
            searchShown = SearchKey();
            searchBar = null;

            if (gate.Simulation != null) BuildSimulation(p);

            // Translucent, so ground and sky behind the panels stay in view.
            var veil = Hex(0x121214, .78f);
            Box(p, 0, 0, W, 96, veil, "Top");
            Chip(p, 16, 44, "‹ 手帳に戻る", LeaveSearch, false);
            if (f.StepCount > 1) Line(p, 370, 51, Mathf.Min(f.StepIndex + 1, f.StepCount) + " / " + f.StepCount, 16, White, true, -1);

            Box(p, 0, 616, W, H - 616, veil, "Bottom");
            string head, body = "";
            switch (f.State)
            {
                case SceneGateState.Searching:
                    head = f.Current.GuideText;
                    body = f.ShowAdvice ? f.Current.AdviceText : "周りに人や物がないか確かめてから映してください。";
                    break;
                case SceneGateState.Unavailable:
                    head = "場所を確かめられません";
                    body = "カメラの使用を許可し、通信できる状態でもう一度試してください。";
                    break;
                default:
                    head = "周りを確かめる準備をしています";
                    body = "初めて使うときは、通信して準備をします。";
                    break;
            }
            Wrapped(p, head, 28, 636, W - 56, 62, 19, White, true);
            Wrapped(p, body, 28, 702, W - 56, 64, 15, Hex(0xe4e4e0), false);

            if (f.State == SceneGateState.Unavailable)
            {
                var retry = Box(p, 28, 772, W - 56, 48, Yellow, "Retry");
                Click(retry, f.Retry);
                Label(retry.rectTransform, "もう一度試す", 0, 0, W - 56, 48, 17, Ink, true, TextAnchor.MiddleCenter);
            }
            else
            {
                Box(p, 28, 790, W - 56, 6, Hex(0x3a3a3e), "Track");
                searchBar = Box(p, 28, 790, 0, 6, Yellow, "Progress").rectTransform;
            }
        }

        static void Wrapped(RectTransform p, string value, float x, float y, float w, float h, int size, Color c, bool heavy)
        {
            var t = Label(p, value, x, y, w, h, size, c, heavy, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = size;
        }

        void BuildSimulation(RectTransform p)
        {
            Box(p, 0, 96, W, 520, Hex(0x26262a), "Simulation");
            Line(p, 28, 124, "開発用：映す場所を選ぶ", 15, Hex(0xc8c8c4), false);
            var sim = gate.Simulation;
            for (var i = 0; i < SceneChannels.Count; i++)
            {
                var c = SceneChannels.All[i];
                var on = (sim.Shown & c) != 0;
                var row = Box(p, 28, 168 + i * 64, W - 56, 52, on ? Yellow : Paper, SceneChannels.Id(c));
                Click(row, () => sim.Shown ^= c);
                Label(row.rectTransform, SceneGuide.Name(c), 16, 0, 200, 52, 16, Ink);
                Label(row.rectTransform, SceneChannels.Id(c), 16, 0, W - 88, 52, 13, Ink, false, TextAnchor.MiddleRight);
            }
        }

        /// <summary>NSDK terms ask for the logo on the landing screen and the brand name in the app.</summary>
        static void BuildCredit(RectTransform p)
        {
            const float x = 66, y = 606, w = 250, h = 120;
            Shadow(p, x, y, w, h, 5, 1, .5f);
            Box(p, x, y, w, h, White, "Credit");
            var logo = Resources.Load<Texture2D>(CreditLogo);
            if (logo != null)
            {
                const float lh = 84;
                var lw = lh * logo.width / logo.height;
                Add<RawImage>(p, "Niantic Spatial Logo", x + (w - lw) / 2, y + 6, lw, lh, Color.white).texture = logo;
            }
            Line(p, x + w / 2, y + 92, CreditText, 12, Ink, false, 1);
        }
    }
}
