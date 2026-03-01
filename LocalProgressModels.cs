using System;
using System.Collections.Generic;

[Serializable]
public class LocalProgressFile
{
    public int schema_version = 1;
    public string guest_id = "";
    public List<RunResultDto> runs = new List<RunResultDto>(128);
}

[Serializable]
public struct LocalDashboardStats
{
    public float overall_accuracy_avg;
    public float overall_first_try_avg;
    public float best_accuracy;
    public int total_runs;
    public float trend_last_7;
}
