using System;
using System.Threading.Tasks;
using NanoBot.Cron;

namespace NanoBot.Tests;

public class CronTest
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Testing Cron Service...");
        
        var cronService = new CronService(OnCronJobExecute);
        
        // Add a cron job
        await cronService.AddJobAsync("test-cron", "Test cron job execution", "0 9 * * *");
        Console.WriteLine("Added cron job");
        
        // Add an interval job
        await cronService.AddJobAsync("test-interval", "Test interval job execution", TimeSpan.FromSeconds(30));
        Console.WriteLine("Added interval job");
        
        // List jobs
        var jobs = cronService.ListJobs();
        Console.WriteLine($"Found {jobs.Count()} jobs");
        foreach (var job in jobs)
        {
            Console.WriteLine($"Job: {job.Name}, NextRun: {job.NextRun}");
        }
        
        Console.WriteLine("Press Enter to exit...");
        Console.ReadLine();
        
        cronService.Dispose();
    }
    
    private static void OnCronJobExecute(string message)
    {
        Console.WriteLine($"Cron job executed: {message}");
    }
}