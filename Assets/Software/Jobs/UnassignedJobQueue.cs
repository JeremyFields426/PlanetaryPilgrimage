using System;
using System.Collections.Generic;
using System.Linq;

public class UnassignedJobQueue
{
    readonly Universe Universe;

    public Dictionary<string, Job> UnassignedQueue { get; protected set; } = new();

    public UnassignedJobQueue(Universe universe)
    {
        Universe = universe;
    }

    public void Update()
    {
        AssignJobs();
    }

    public void AssignJobs()
    {
        foreach (WorkerProperty worker in Universe.EntityManager.GetEntitiesByProperty<WorkerProperty>())
        {
            if (worker.PauseWork) { continue; }

            if (worker.Jobs.Count > 0 || worker.CurrentJob != null) { continue; }

            List<Job> aOptions = UnassignedQueue.Values.ToList();

            aOptions.RemoveAll((job) => job.FactionPerformingJob != worker.Entity.Faction);
            aOptions.Sort((a, b) => a.GetJobCost(worker.Entity).CompareTo(b.GetJobCost(worker.Entity)));

            foreach (Job job in aOptions)
            { 
                if (!worker.CanPerformJob(job))
                {
                    continue;
                }

                worker.AddNewJob(job);
                UnassignedQueue.Remove(job.JobID);
                break;
            }
        }
    }

    public bool AddNewJob(Job job)
    {
        job.State = JobState.QUEUED;
        job.Worker = null;

        UnassignedQueue.Add(job.JobID, job);

        return true;
    }

    public bool RequeueJob(Job job)
    {
        if (!job.RequeueJob())
        {
            return false;
        }

        UnassignedQueue.Add(job.JobID, job);

        return true;
    }

    public bool CancelJob(string sJobID)
    {
        if (UnassignedQueue.TryGetValue(sJobID, out Job job))
        {
            if (!job.CancelJob())
            {
                return false;
            }
            
            UnassignedQueue.Remove(sJobID);
            Universe.Callbacks.OnJobFinished?.Invoke(job);
            return true;
        }

        foreach (WorkerProperty worker in Universe.EntityManager.GetEntitiesByProperty<WorkerProperty>())
        {
            if (worker.CancelJob(sJobID))
            {
                return true;
            }
        }

        return false;
    }

    public bool JobExists(string sJobID)
    {
        if (UnassignedQueue.ContainsKey(sJobID))
        {
            return true;
        }

        foreach (WorkerProperty worker in Universe.EntityManager.GetEntitiesByProperty<WorkerProperty>())
        {
            if (worker.JobExists(sJobID))
            {
                return true;
            }
        }

        return false;
    }

    public Dictionary<string, T> GetQueuedJobs<T>(string sFactionName)
    {
        Dictionary<string, T> aQueuedJobs = new();

        foreach (var (sJobID, j) in UnassignedQueue)
        {
            if (j.FactionPerformingJob == sFactionName && j.TryCast(out T job))
            {
                aQueuedJobs.Add(sJobID, job);
            }
        }

        return aQueuedJobs;
    }

    public Dictionary<string, T> GetJobs<T>(string sFactionName)
    {
        Dictionary<string, T> aAllJobs = GetQueuedJobs<T>(sFactionName);

        foreach (WorkerProperty worker in Universe.EntityManager.GetEntitiesByProperty<WorkerProperty>())
        {
            if (worker.Entity.Faction != sFactionName) { continue; }

            if (worker.CurrentJob != null && worker.CurrentJob.TryCast(out T job))
            {
                aAllJobs.Add(worker.CurrentJob.JobID, job);
            }

            foreach (Job j in worker.Jobs)
            {
                if (j.TryCast(out job))
                {
                    aAllJobs.Add(j.JobID, job);
                }
            }
        }

        return aAllJobs;
    }

    public Dictionary<string, Job> GetJobs(string sFactionName)
    {
        return GetJobs<Job>(sFactionName);
    }
}
