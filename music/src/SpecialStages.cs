namespace Visualizer
{
    // One opt-in stage per active lineup size. These IDs and the order of
    // the corresponding preference bits are part of the progress file.
    internal static class SpecialStages
    {
        public const int Studio = 14, Jazz = 15, Islands = 16, Terrace = 17, Orbit = 18;

        public static int Members(int stage)
        {
            return stage < Studio || stage > Orbit ? 0 : stage - Studio + 1;
        }

        public static string Size(int members)
        {
            return members == 1 ? "1 idol" : members + " idols";
        }

        public static bool HasAudience(int stage)
        {
            return stage != Studio;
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
                default: return "";
            }
        }
    }
}
