using System;
using OccultNews.Adapters;
using OccultNews.Application;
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
        [Tooltip("いま追っている怪異のID。下の一覧の Kaii と対応します。")]
        [SerializeField] string kaiiId = "betobeto-san";
        [Tooltip("怪異ごと、日ごとの条件。Day は1から数え、0なら全日です。")]
        [SerializeField] SceneSchedule placeSchedule = new SceneSchedule();
        [Tooltip("一覧に当てはまるものがない日の条件。")]
        [SerializeField] SceneRequirement placeRequirement = SceneRequirement.Of(SceneChannel.Ground);
        [Tooltip("画面のうち、この割合以上を占めたら見つかったとみなします。")]
        [SerializeField, Range(0.01f, 1f)] float placeMinCoverage = 0.1f;
        [Tooltip("この秒数だけ映り続けたら見つかったとみなします。")]
        [SerializeField, Min(0f)] float placeHoldSeconds = 0.6f;

        SceneGateController gateController;
        IPlaceGate gate;
        RectTransform searchBar;
        string searchShown;
        bool askingToGiveUp;

        /// <summary>Requirements per kaii and day. Outdoor channels may be required like any other.</summary>
        public SceneSchedule PlaceSchedule => placeSchedule;

        /// <summary>Today's requirement. Setting it changes only today for the current kaii.</summary>
        public SceneRequirement PlaceRequirement
        {
            get => state.Day.Requirement;
            set
            {
                placeSchedule.Set(kaiiId, state.Day.Day, value);
                state.Day.Forget();
            }
        }

        /// <summary>Channels found and the kind of ground seen, for choosing how traces look.</summary>
        public SceneChannel FoundPlace => gate.Flow.Found;
        public SceneChannel FoundGround => gate.Flow.Ground;

        void EnsureGate()
        {
            gateController = SceneGateController.Create(gameObject, placeMinCoverage, placeHoldSeconds);
            gate = new SceneGateAdapter(gateController);
            look = new PointerLookInput();
            session = new NotebookSession(new MemoryNotebookStore(), gate, Settings());
            StartDay();
        }

        PlaceSettings Settings() => new PlaceSettings
        {
            RequirePlace = requirePlace,
            KaiiId = kaiiId,
            Schedule = placeSchedule,
            Fallback = placeRequirement,
            MinCoverage = placeMinCoverage,
            HoldSeconds = placeHoldSeconds
        };

        void StartDay()
        {
            HoldSearch(false);
            session.StartDay();
        }

        void BeginSearch()
        {
            HoldSearch(false);
            session.BeginSearch(OpenField);
            if (state.Screen == NotebookScreen.Search) RequestRefresh();
        }

        void AskToGiveUp(bool ask)
        {
            HoldSearch(ask);
            RequestRefresh();
        }

        void HoldSearch(bool ask)
        {
            askingToGiveUp = ask;
            gate.Paused = ask;
        }

        void GiveUpSearch()
        {
            HoldSearch(false);
            session.GiveUpSearch();
            RequestRefresh();
        }

        string SearchKey()
        {
            var f = gate.Flow;
            return f.State + "/" + f.StepIndex + "/" + f.ShowAdvice + "/" + askingToGiveUp + "/" +
                   (gate.Simulation != null ? gate.Simulation.Shown : SceneChannel.None);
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
            var veil = Hex(0x121214, .82f);
            Box(p, 0, 0, W, 96, veil, "Top");
            var title = f.StepCount > 1 ? (Mathf.Min(f.StepIndex + 1, f.StepCount) + " / " + f.StepCount) : state.PageTitle;
            Line(p, 20, 52, title, 16, White);
            if (!askingToGiveUp) Chip(p, 374, 44, SceneGuide.GiveUp, () => AskToGiveUp(true), true);

            Box(p, 0, 616, W, H - 616, veil, "Bottom");
            var plain = Hex(0xe4e4e0);

            if (askingToGiveUp)
            {
                Wrapped(p, SceneGuide.GiveUpQuestion, 28, 636, W - 56, 56, 18, White, true);
                SearchButton(p, 704, SceneGuide.KeepLooking, Yellow, () => AskToGiveUp(false));
                SearchButton(p, 764, SceneGuide.GiveUpConfirm, Paper, GiveUpSearch);
                return;
            }

            switch (f.State)
            {
                case SceneGateState.Searching:
                    var words = Glyphs.Clean(f.Current.GuideText);
                    var style = InkStyle.Ghost(GhostLight, false, -0.03f);
                    if (words.Length > 0) Inked(p, 28, 646, words, Fit(words, 28, W - 56, style), style);
                    Wrapped(p, f.ShowAdvice ? f.Current.AdviceText : SceneGuide.Caution, 28, 710, W - 56, 70, 15, plain, false);
                    break;
                case SceneGateState.Unavailable:
                    Wrapped(p, SceneGuide.Unavailable, 28, 646, W - 56, 100, 17, White, true);
                    SearchButton(p, 764, SceneGuide.Retry, Yellow, f.Retry);
                    return;
                default:
                    Wrapped(p, SceneGuide.Preparing, 28, 646, W - 56, 100, 17, White, true);
                    break;
            }
            Box(p, 28, 796, W - 56, 6, Hex(0x3a3a3e), "Track");
            searchBar = Box(p, 28, 796, 0, 6, Yellow, "Progress").rectTransform;
        }

        static void SearchButton(RectTransform p, float y, string label, Color c, Action action)
        {
            var b = Box(p, 28, y, W - 56, 48, c, label);
            Click(b, action);
            Label(b.rectTransform, label, 0, 0, W - 56, 48, 17, Ink, true, TextAnchor.MiddleCenter);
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
