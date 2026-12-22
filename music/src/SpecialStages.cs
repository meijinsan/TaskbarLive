namespace Visualizer
{
    // The first five stages correspond to the original per-size save bits.
    internal static class SpecialStages
    {
        public const int Studio = 14, Jazz = 15, Islands = 16, Terrace = 17, Orbit = 18, Podcast = 19;

        // Minimum lineup size, also used for locked previews.
        public static int Members(int stage)
        {
            if (stage == Podcast) return 1;
            return stage < Studio || stage > Orbit ? 0 : stage - Studio + 1;
        }

        public static bool Fits(int stage, int count)
        {
            return stage == Podcast ? count == 1 || count == 2 : Members(stage) == count;
        }

        public static string LineupSize(int stage)
        {
            return stage == Podcast ? "1–2 idols" : Size(Members(stage));
        }

        public static string Size(int members)
        {
            return members == 1 ? "1 idol" : members + " idols";
        }

        public static bool UsesMixer(int stage)
        {
            return stage == Studio || stage == Podcast;
        }

        public static bool FixedCast(int stage)
        {
            return UsesMixer(stage) || stage == Jazz;
        }

        public static bool HasAudience(int stage)
        {
            return !UsesMixer(stage);
        }

        // Only physical seats change. Fan credit still uses the actual lineup.
        public static int Attendance(int stage, int fans)
        {
            return stage == Jazz ? 3 : HasAudience(stage) ? fans : 0;
        }

        public static string Description(int stage)
        {
            switch (stage)
            {
                case Studio: return "Simulated live chat follows the music. Use the soundboard to control playback.";
                case Jazz: return "Slot 1 sings on the grand piano. Slot 2 plays it. Swap them in Lineup.";
                case Islands: return "The trio waves to the crowd while switching islands every 32 beats.";
                case Terrace: return "Two dancers on each side join the quartet. Each new show brings a fresh cast.";
                case Orbit: return "The ring turns with the beat. All five come forward for the final bow.";
                case Podcast: return "Solo guests join pixel Joe Rogan. In a duo, slot 1 hosts and slot 2 answers.";
                default: return "";
            }
        }
    }
}
