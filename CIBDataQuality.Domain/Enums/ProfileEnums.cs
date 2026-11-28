using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Domain.Enums
{
    public enum RunStatus
    {
        Queued = 0,
        Running = 1,
        Completed = 2,
        CompletedWithErrors = 3,
        Failed = 4,
        Cancelled = 5
    }

    public enum ColumnStatus
    {
        Pending = 0,
        Running = 1,
        Completed = 2,
        Failed = 3,
        Cancelled = 4
    }

    public enum TriggerType
    {
        Manual = 0,
        Scheduled = 1
    }

    public enum ScheduleFrequency
    {
        Daily = 0,
        Weekly = 1,
        Monthly = 2
    }

    /// <summary>What a schedule runs. Rules will be added in phase 2.</summary>
    public enum JobType
    {
        Profile = 0
    }
}
