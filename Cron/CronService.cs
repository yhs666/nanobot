using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NCrontab;

namespace NanoBot.Cron
{
    public interface ICronService
    {
        Task AddJobAsync(string name, string message, string cronExpression);
        Task AddJobAsync(string name, string message, TimeSpan interval);
        Task RemoveJobAsync(string jobId);
        IEnumerable<CronJob> ListJobs();
    }

    public class CronJob
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Message { get; set; }
        public string CronExpression { get; set; }
        public TimeSpan? Interval { get; set; }
        public DateTime NextRun { get; set; }
        public bool IsRunning { get; set; }
        public CrontabSchedule? Schedule { get; set; }
    }

    public class CronService : ICronService, IDisposable
    {
        private readonly Dictionary<string, CronJob> _jobs;
        private readonly Timer _timer;
        private readonly Action<string> _onJobExecute;
        private readonly object _lock = new object();

        public CronService(Action<string> onJobExecute)
        {
            _jobs = new Dictionary<string, CronJob>();
            _onJobExecute = onJobExecute;
            // Check every minute for jobs to execute
            _timer = new Timer(OnTimerTick, null, TimeSpan.Zero, TimeSpan.FromMinutes(1));
        }

        public async Task AddJobAsync(string name, string message, string cronExpression)
        {
            try
            {
                var schedule = CrontabSchedule.Parse(cronExpression);
                var nextRun = schedule.GetNextOccurrence(DateTime.Now);
                
                var jobId = Guid.NewGuid().ToString();
                var job = new CronJob
                {
                    Id = jobId,
                    Name = name,
                    Message = message,
                    CronExpression = cronExpression,
                    Schedule = schedule,
                    NextRun = nextRun
                };
                
                lock (_lock)
                {
                    _jobs[jobId] = job;
                }
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Invalid cron expression: {ex.Message}", nameof(cronExpression));
            }
            
            await Task.CompletedTask;
        }

        public async Task AddJobAsync(string name, string message, TimeSpan interval)
        {
            var jobId = Guid.NewGuid().ToString();
            var job = new CronJob
            {
                Id = jobId,
                Name = name,
                Message = message,
                Interval = interval,
                NextRun = DateTime.Now.Add(interval)
            };
            
            lock (_lock)
            {
                _jobs[jobId] = job;
            }
            
            await Task.CompletedTask;
        }

        public async Task RemoveJobAsync(string jobId)
        {
            lock (_lock)
            {
                if (_jobs.ContainsKey(jobId))
                {
                    _jobs.Remove(jobId);
                }
            }
            await Task.CompletedTask;
        }

        public IEnumerable<CronJob> ListJobs()
        {
            lock (_lock)
            {
                return new List<CronJob>(_jobs.Values);
            }
        }

        private void OnTimerTick(object state)
        {
            var now = DateTime.Now;
            var jobsToExecute = new List<CronJob>();

            lock (_lock)
            {
                foreach (var job in _jobs.Values)
                {
                    if (!job.IsRunning && now >= job.NextRun)
                    {
                        jobsToExecute.Add(job);
                        job.IsRunning = true;
                    }
                }
            }

            foreach (var job in jobsToExecute)
            {
                // Execute job in background
                _ = Task.Run(() =>
                {
                    try
                    {
                        _onJobExecute?.Invoke(job.Message);
                        
                        // Schedule next run
                        if (job.Interval.HasValue)
                        {
                            job.NextRun = DateTime.Now.Add(job.Interval.Value);
                        }
                        else if (job.Schedule != null)
                        {
                            job.NextRun = job.Schedule.GetNextOccurrence(DateTime.Now);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log error but don't crash the service
                        Console.WriteLine($"Error executing cron job {job.Name}: {ex.Message}");
                    }
                    finally
                    {
                        job.IsRunning = false;
                    }
                });
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}