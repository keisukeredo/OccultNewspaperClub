using System;
using System.Collections.Generic;
using System.Linq;

namespace OccultNews.SceneGate
{
    public enum SceneMatch
    {
        /// <summary>Any one of the channels is enough.</summary>
        Any,
        /// <summary>Every channel has to be on screen at the same time.</summary>
        All
    }

    /// <summary>One thing the player has to find.</summary>
    [Serializable]
    public sealed class SceneStep
    {
        public SceneChannel Channels = SceneChannel.Ground;
        public SceneMatch Match = SceneMatch.Any;
        /// <summary>Short words from the one living in the notebook. Empty uses the standard wording.</summary>
        public string Guide = "";
        /// <summary>Plain instructions shown when it is not found for a while. Empty uses the standard wording.</summary>
        public string Advice = "";

        public SceneStep() { }

        public SceneStep(SceneChannel channels, SceneMatch match = SceneMatch.Any, string guide = "", string advice = "")
        {
            Channels = channels;
            Match = match;
            Guide = guide;
            Advice = advice;
        }

        public SceneChannel Wanted => Channels & SceneChannels.Mask;

        public bool IsMetBy(SceneChannel visible)
        {
            var want = Wanted;
            if (want == SceneChannel.None) return true;
            return Match == SceneMatch.All ? (visible & want) == want : (visible & want) != 0;
        }

        public string GuideText => string.IsNullOrWhiteSpace(Guide) ? SceneGuide.Guide(this) : Guide;
        public string AdviceText => string.IsNullOrWhiteSpace(Advice) ? SceneGuide.Advice(this) : Advice;
    }

    /// <summary>Steps that must be met in order, e.g. sky first and then the ground.</summary>
    [Serializable]
    public sealed class SceneRequirement
    {
        public List<SceneStep> Steps = new List<SceneStep>();

        public SceneRequirement() { }

        public SceneRequirement(params SceneStep[] steps)
        {
            Steps = new List<SceneStep>(steps);
        }

        public static SceneRequirement Of(SceneChannel channels, SceneMatch match = SceneMatch.Any) =>
            new SceneRequirement(new SceneStep(channels, match));

        public IEnumerable<SceneStep> ActiveSteps =>
            (Steps ?? new List<SceneStep>()).Where(s => s != null && s.Wanted != SceneChannel.None);

        public bool IsEmpty => !ActiveSteps.Any();
    }

    /// <summary>
    /// Standard wording. Guides are spoken by the one living in the notebook: short, unexplained, a little unsure.
    /// Advice and the other lines have no speaker and say plainly what to do.
    /// </summary>
    public static class SceneGuide
    {
        public const string Preparing = "準備をしています。初めてのときは通信を使います";
        public const string Unavailable = "場所を確かめられませんでした。通信環境とカメラの許可を確かめて、もう一度お試しください";
        public const string Caution = "周りに人や物がないか確かめてから映してください";
        public const string Retry = "もう一度試す";
        public const string GiveUp = "今日はここまで";
        public const string GiveUpQuestion = "今日は何も記録せずに、次の日へ進みます";
        public const string GiveUpConfirm = "次の日へ進む";
        public const string KeepLooking = "探し続ける";

        public static string Name(SceneChannel channel)
        {
            switch (channel)
            {
                case SceneChannel.Sky: return "空";
                case SceneChannel.Ground: return "地面や床";
                case SceneChannel.NaturalGround: return "土や砂の地面";
                case SceneChannel.ArtificialGround: return "床や舗装された地面";
                case SceneChannel.Grass: return "芝生";
                default: return "";
            }
        }

        public static string Guide(SceneStep step)
        {
            var want = step.Wanted;
            if (want == SceneChannel.None) return "";
            var each = SceneChannels.Each(want).ToList();
            if (each.Count == 1) return One(each[0]);
            var sky = (want & SceneChannel.Sky) != 0;
            if (step.Match == SceneMatch.All)
                return sky ? "空と足元。一緒に" : string.Join("、", each.Select(Short)) + "。一緒に";
            if ((want & SceneChannel.Ground) != 0) return sky ? "空か、足元" : One(SceneChannel.Ground);
            return each.Count == 2 ? Short(each[0]) + "か、" + Short(each[1]) : string.Join("、", each.Select(Short)) + "。どれか";
        }

        static string One(SceneChannel channel)
        {
            switch (channel)
            {
                case SceneChannel.Sky: return "空を探せ";
                case SceneChannel.Ground: return "足元を探せ";
                case SceneChannel.NaturalGround: return "土の上のはず";
                case SceneChannel.ArtificialGround: return "硬い地面のはず";
                default: return "草の上のはず";
            }
        }

        static string Short(SceneChannel channel)
        {
            switch (channel)
            {
                case SceneChannel.Sky: return "空";
                case SceneChannel.Ground: return "足元";
                case SceneChannel.NaturalGround: return "土";
                case SceneChannel.ArtificialGround: return "硬い地面";
                default: return "草";
            }
        }

        public static string Advice(SceneStep step)
        {
            switch (step.Wanted)
            {
                case SceneChannel.None: return "";
                case SceneChannel.Ground: return "明るい場所で、足元の床や地面にカメラを向けてください";
                case SceneChannel.ArtificialGround: return "部屋の床や、舗装された安全な場所を映してください";
                case SceneChannel.Sky: return "安全な場所で立ち止まり、空が見える方にカメラを向けてください";
                case SceneChannel.NaturalGround: return "立ち入れる安全な場所で、土や砂の地面を映してください";
                case SceneChannel.Grass: return "立ち入れる安全な場所で、芝生や草地を映してください";
            }
            var names = SceneChannels.Each(step.Wanted).Select(Name).ToList();
            return step.Match == SceneMatch.All
                ? "安全な場所で、" + string.Join("と", names) + "を一緒に映してください"
                : "安全な場所で、" + string.Join("、", names) + "のどれかを映してください";
        }
    }
}
