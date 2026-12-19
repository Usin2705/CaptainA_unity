using System;

namespace SaySuomi.Networking
{
    /// <summary>A scored recording from the ASA server. Field names match its JSON.</summary>
    [Serializable]
    public class AssessmentResult
    {
        public string transcript;
        public AssessmentScores scores;
        public int assessment_id;

        // The task the server scored, which must match the task that was sent.
        public int task_id;

        // The overall level: A1, A2, A2+ or B1. Show this instead of working it out from the score.
        public string cefr_label;
        public string cefr_label_fine;

        // Missing on older servers.
        public DimensionLabels dimension_labels;

        // True when the score is at the limit of what the model can give.
        public bool clipped;

        // Missing when the server did not check relevance, which does not mean off topic.
        public ContentCheck content;

        /// <summary>The recording did not answer the task.</summary>
        public bool IsOffTopic => content != null && content.relevance == "off_topic";

        /// <summary>The recording answered part of the task. The scores are still valid.</summary>
        public bool IsPartial => content != null && content.relevance == "partial";
    }

    /// <summary>Scores on the 0-6 CEFR scale. See Const.CEFR_*.</summary>
    [Serializable]
    public class AssessmentScores
    {
        public float accuracy;
        public float fluency;
        public float proficiency;
        public float pronunciation;
        public float range;
    }

    /// <summary>
    /// The level for each dimension. Proficiency uses
    /// <see cref="AssessmentResult.cefr_label_fine"/> instead.
    /// </summary>
    [Serializable]
    public class DimensionLabels
    {
        public DimensionLabel accuracy;
        public DimensionLabel fluency;
        public DimensionLabel pronunciation;
        public DimensionLabel range;
    }

    [Serializable]
    public class DimensionLabel
    {
        public string label;
        public string label_fine;
    }

    /// <summary>Whether the recording answered the task.</summary>
    [Serializable]
    public class ContentCheck
    {
        // on_topic, partial or off_topic. The server has already taken confidence into account.
        public string relevance;
        public float confidence;

        // English text for logs only.
        public string reason;
        public string judge;
    }
}
