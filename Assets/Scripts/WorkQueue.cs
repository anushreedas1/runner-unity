using System;
using System.Collections.Generic;
using UnityEngine;

// Runs jobs a little at a time, so building scenery never causes a hitch.
public class WorkQueue : MonoBehaviour
{
    private static WorkQueue instance;
    private static readonly Queue<Action> jobs = new Queue<Action>();

    // About this long per frame is spent on scenery
    private const double BudgetMilliseconds = 2.5;

    public static void Add(Action job)
    {
        jobs.Enqueue(job);

        if (instance != null) return;

        GameObject host = new GameObject("WorkQueue");
        instance = host.AddComponent<WorkQueue>();
        DontDestroyOnLoad(host);
    }

    void Update()
    {
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();

        // Always do at least one job, then keep going while there is time left in this frame
        while (jobs.Count > 0)
        {
            Action job = jobs.Dequeue();

            try
            {
                job();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
            }

            if (watch.Elapsed.TotalMilliseconds > BudgetMilliseconds) break;
        }
    }
}