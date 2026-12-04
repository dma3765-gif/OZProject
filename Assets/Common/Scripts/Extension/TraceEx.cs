using System.Text;

public static class TraceEx
{
    public static void LogParent(string message)
    {
        Log(message, 1);
    }

    public static void LogCurrent(string message)
    {
        Log(message, 0);
    }

    public static void Log(string message, int depth = 0)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(message);
        sb.AppendLine(new System.Diagnostics.StackTrace().GetStackTraceInfo(depth));
        UnityEngine.Debug.Log(sb.ToString());
    }
}

