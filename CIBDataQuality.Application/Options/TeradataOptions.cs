using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Options
{
    public class TeradataOptions
    {
        public const string SectionName = "Teradata";

        /// <summary>Connection name -> Teradata connection string (read-only service account).</summary>
        public Dictionary<string, string> Connections { get; set; } = new();

        /// <summary>Timeout of each profiling query.</summary>
        public int CommandTimeoutSeconds { get; set; } = 1800;

        /// <summary>App name sent in the session QUERY_BAND so DBAs can identify the profiler.</summary>
        public string QueryBandApp { get; set; } = "CdeProfiler";
    }
}
