using Moonwell;

namespace AnalyzerStops
{
    public sealed class AnalyzerStopsMap : Map
    {
    }

    public class Giant : Moonwell.Objects.Human.Units.Footman
    {
        public Giant()
        {
            Default.MaxLife = 600000;
        }
    }
}
