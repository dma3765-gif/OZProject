using System.Text;

public static class StackTraceExtension
{
    private const string StackTraceFormat = "{0}::{1}{2}";

    public static string GetStackTraceInfo(this System.Diagnostics.StackTrace trace, int depth = 1)
    {
        StringBuilder sb = new StringBuilder();
        var frame = trace.GetFrame(depth);
        string currentMethod = string.Empty;

        if (depth > 0)
        {
            var parentFrame = trace.GetFrame(depth - 1);
            currentMethod = $"::{parentFrame.GetMethod().Name}";
        }

        string className = frame.GetMethod().DeclaringType.FullName;
        string methodName = frame.GetMethod().Name;
        sb.AppendLine(string.Format(StackTraceFormat, className, methodName, currentMethod));

        return sb.ToString();
    }
}

