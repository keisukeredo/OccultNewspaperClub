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
        /// <summary>What to look for. Empty uses the standard wording.</summary>
        public string Guide = "";
        /// <summary>What to try when it is not found for a while. Empty uses the standard wording.</summary>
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

    /// <summary>Standard wording for what to look for and what to try next.</summary>
    public static class SceneGuide
    {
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
            var names = SceneChannels.Each(step.Wanted).Select(Name).ToList();
            if (names.Count == 0) return "";
            if (names.Count == 1) return names[0] + "を画面に映してください";
            return step.Match == SceneMatch.All
                ? string.Join("と", names) + "を一緒に映してください"
                : string.Join("、", names) + "のどれかを映してください";
        }

        public static string Advice(SceneStep step)
        {
            var want = step.Wanted;
            if (want == SceneChannel.Sky) return "空が見える場所で、端末を上に向けてみてください。車の通る道は避けてください";
            if ((want & SceneChannel.Sky) != 0)
                return step.Match == SceneMatch.All
                    ? "空が見える場所で、少し先を映してみてください。車の通る道は避けてください"
                    : "足元に端末を向けるか、空の見える方を映してみてください";
            if ((want & (SceneChannel.Ground | SceneChannel.ArtificialGround)) != 0)
                return "足元に端末を向けてみてください。暗いときは明るい場所へ移ってください";
            return "足元に端末を向けるか、別の場所で試してみてください。危ない場所には入らないでください";
        }
    }
}
