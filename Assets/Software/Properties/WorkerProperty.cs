using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class WorkerProperty : EntityProperty
{
    public readonly WorkerPrototype Prototype;

    public Job CurrentJob { get; protected set; }
    public List<Job> Jobs { get; protected set; } = new();
    public Dictionary<string, float> AttemptedJobs { get; protected set; } = new();

    public bool PauseWork { get; set; }
    public readonly float AttemptedJobTimeSec;

    readonly List<string> DisplayNames = new()
    {
        "Smith, John", "Johnson, Emily", "Williams, Michael", "Brown, Sarah", "Jones, David",
        "Garcia, Laura", "Miller, James", "Davis, Anna", "Rodriguez, Robert", "Martinez, Jessica",
        "Hernandez, Daniel", "Lopez, Megan", "Gonzalez, Brian", "Wilson, Amanda", "Anderson, Kevin",
        "Thomas, Rachel", "Taylor, Steven", "Moore, Jennifer", "Jackson, Eric", "Martin, Michelle",
        "Lee, Ryan", "Perez, Kimberly", "Thompson, Joshua", "White, Ashley", "Harris, Andrew"
    };

    public WorkerProperty(Entity entity, WorkerPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        Entity.DisplayName = ListUtils.GetRandomItem(DisplayNames);
    }

    public override void Update()
    {
        if (CurrentJob == null) 
        { 
            StartNextJob();
            return;
        }

        CurrentJob.Update();

        if (CurrentJob.State == JobState.REQUEUE)
        {
            AttemptedJobs.Add(CurrentJob.JobID, Time.time);
            UnassignedJobQueue.RequeueJob(CurrentJob);
            Universe.Callbacks.OnJobFinished?.Invoke(CurrentJob);
            CurrentJob = null;

            UpdateJobDescription();
        }
        else if (CurrentJob.State == JobState.CANCELLED)
        {
            AttemptedJobs.Clear();
            CurrentJob.OnCancel();
            Universe.Callbacks.OnJobFinished?.Invoke(CurrentJob);
            CurrentJob = null;

            UpdateJobDescription();
        }
        else if (CurrentJob.State == JobState.COMPLETED)
        {
            AttemptedJobs.Clear();
            CurrentJob.OnComplete();
            Universe.Callbacks.OnJobFinished?.Invoke(CurrentJob);
            CurrentJob = null;

            UpdateJobDescription();
        }
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void UpdateJobDescription()
    {
        if (CurrentJob == null)
        {
            Entity.Description.Remove("Job");
        }
        else
        {
            Entity.Description.Update("Job", CurrentJob.Name);
        }
    }

    public bool AddNewJob(Job job, bool bCanRequeue = true)
    {
        job.CanRequeue = bCanRequeue;
        Jobs.Add(job);

        job.OnAssigned();

        return true;
    }

    public bool CancelJob(string sJobID)
    {
        if (CurrentJob?.JobID == sJobID)
        {
            if (!CurrentJob.CancelJob())
            {
                return false;
            }

            AttemptedJobs.Add(CurrentJob.JobID, Time.time);
            Callbacks.OnJobFinished?.Invoke(CurrentJob);
            CurrentJob = null;

            UpdateJobDescription();

            return true;
        }

        foreach (Job job in Jobs)
        {
            if (job.JobID == sJobID)
            {
                if (!job.CancelJob())
                {
                    return false;
                }

                Jobs.Remove(job);
                Callbacks.OnJobFinished?.Invoke(job);

                return true;
            }
        }

        return false;
    }

    public bool JobExists(string sJobID)
    {
        if (CurrentJob?.JobID == sJobID)
        {
            return true;
        }

        foreach (Job job in Jobs)
        {
            if (job.JobID == sJobID)
            {
                return true;
            }
        }

        return false;
    }

    public bool CanPerformJob(Job job)
    {
        if (AttemptedJobs.TryGetValue(job.JobID, out float fStartTime))
        {
            if (Time.time - fStartTime < AttemptedJobTimeSec)
            {
                return false;
            }

            AttemptedJobs.Remove(job.JobID);
        }

        if (job.CanPerformJob(Entity))
        {
            return true;
        }

        AttemptedJobs.Add(job.JobID, Time.time);

        return false;
    }

    public bool StartNextJob()
    {
        if (CurrentJob != null) { return false; }

        if (Jobs.Count == 0) { return false; }

        CurrentJob = Jobs[^1];
        CurrentJob.Worker = Entity;
        CurrentJob.State = JobState.IN_PROGRESS;
        
        UpdateJobDescription();

        CurrentJob.Start(Entity);

        Jobs.RemoveAt(Jobs.Count - 1);

        return true;
    }

    public void RequeueJobs()
    {
        if (CurrentJob != null)
        {
            Jobs.Add(CurrentJob);
            CurrentJob = null;

            UpdateJobDescription();
        }

        foreach (Job job in Jobs)
        {
            if (job.CanRequeue)
            {
                job.State = JobState.REQUEUE;
                UnassignedJobQueue.RequeueJob(job);
            }
            else
            {
                job.OnCancel();
                Callbacks.OnJobFinished?.Invoke(job);
            }
        }

        Jobs.Clear();
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\
}

public class WorkerPrototype : PropertyPrototype
{
    
}