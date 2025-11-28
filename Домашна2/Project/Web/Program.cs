using System.Diagnostics;

public class PythonRunner
{
    public static async Task RunPythonScript()
    {
        var psi = new ProcessStartInfo
        {
            FileName = "python",
            Arguments = "orchestrator.py",
            WorkingDirectory = @"C:\Users\Martin\RiderProjects\dasproekt\Домашна1\src",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            UseShellExecute = false
        };

        var process = new Process { StartInfo = psi };

        process.OutputDataReceived += (sender, e) => 
        {
            if (e.Data != null)
                Console.WriteLine("[PYTHON] " + e.Data);
        };

        process.ErrorDataReceived += (sender, e) => 
        {
            if (e.Data != null)
                Console.WriteLine("[PYTHON-ERR] " + e.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync();
    }
}

