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


// using Microsoft.AspNetCore.Builder;
//
// var builder = WebApplication.CreateBuilder(args);
//
// // --- 1. Configure Services (Dependency Injection Container) ---
//
// // Add services for Controllers (APIs). This is essential if you plan to use API controllers.
// builder.Services.AddControllers();
//
// // Add Swagger/OpenAPI support (optional, but highly recommended for API development)
// builder.Services.AddEndpointsApiExplorer();
// builder.Services.AddSwaggerGen();
//
// // You would also add services for your Domain, Repository, and Service projects here,
// // e.g., builder.Services.AddScoped<IMyRepository, MyRepository>();
//
//
// // --- 2. Configure the HTTP Request Pipeline ---
//
// var app = builder.Build();
//
// // Configure the HTTP request pipeline.
// if (app.Environment.IsDevelopment())
// {
//     // Enable Swagger UI only in development for easy API testing
//     app.UseSwagger();
//     app.UseSwaggerUI();
// }
//
// // Redirects HTTP requests to HTTPS (Good practice)
// app.UseHttpsRedirection();
//
// // Enables authorization checks (if you have them)
// app.UseAuthorization();
//
// // 💡 Essential for API routes: Maps controller actions to endpoints
// app.MapControllers();
//
// // 💡 Essential for AngularJS: Enables serving static files from wwwroot
// // This line should typically come BEFORE fallback routing (like MapRazorPages or MapDefaultControllerRoute)
// app.UseStaticFiles(); 
//
// // Optional: Fallback routing for SPAs. If a URL doesn't match an API or a static file, 
// // it routes to index.html, letting AngularJS handle the routing (requires more config).
// // app.MapFallbackToFile("index.html"); 
//
// app.Run();