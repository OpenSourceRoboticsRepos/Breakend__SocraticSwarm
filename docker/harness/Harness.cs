// Headless driver for SocraticSwarm (IROS 2018) written for the OSRR replication.
// Recreates the Main.unity scene logic without Unity: a BaseStation object with
// WorldStateManager + TrialRunner (the cost-adaptation / ASA loop), agents
// instantiated from an "AgentPrefab" carrying the original Agent script.
// The upstream scripts in Assets/Scripts are compiled unchanged against
// docker/unity_shim/UnityEngine.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

public static class Harness
{
    const BindingFlags SF = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags IF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static T Get<T>(object o, string f) { return (T)o.GetType().GetField(f, IF).GetValue(o); }

    public static int Main(string[] args)
    {
        int trials = 3, agents = 10, seed = 0; float trialTime = 60f, dt = 0.02f, collR = 5f, wall = 3000f;
        bool verbose = false;
        for (int i = 0; i < args.Length; i++) {
            string a = args[i];
            Func<string> nxt = () => args[++i];
            if (a == "--trials") trials = int.Parse(nxt());
            else if (a == "--agents") agents = int.Parse(nxt());
            else if (a == "--time") trialTime = float.Parse(nxt(), CultureInfo.InvariantCulture);
            else if (a == "--dt") dt = float.Parse(nxt(), CultureInfo.InvariantCulture);
            else if (a == "--seed") seed = int.Parse(nxt());
            else if (a == "--collision-radius") collR = float.Parse(nxt(), CultureInfo.InvariantCulture);
            else if (a == "--wall-limit") wall = float.Parse(nxt(), CultureInfo.InvariantCulture);
            else if (a == "--verbose") verbose = true;
            else { Console.WriteLine("unknown arg " + a); return 2; }
        }
        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
            "[demo] SocraticSwarm headless: {0} trial(s) x {1} s sim, {2} agents, dt={3}, seed={4}", trials, trialTime, agents, dt, seed));

        UnityEngine.Random.rng = new System.Random(seed);
        Time.deltaTime = dt;
        UnityEngine.Debug.Verbose = verbose;
        UnityEngine.Debug.Filter = s => s.StartsWith("Trial Evaluation") || s.StartsWith("Best Weights") ||
                                        s.StartsWith("Mean of") || s.StartsWith("Finished running") || s.StartsWith("Running trial") ||
                                        s.StartsWith("Number of weights") || s.Contains("main weight(s)");

        // Paper-scene parameters (Assets/Scenes/Main.unity, TrialRunner.cs)
        TrialRunner.MAX_TRIAL_RUN_TIME = trialTime;
        typeof(WorldStateManager).GetField("AgentsToGenerate", SF).SetValue(null, agents);

        GameObject prefab = new GameObject("AgentPrefab"); prefab.isPrefab = true;
        prefab.AddComponent<Agent>();

        GameObject baseStation = new GameObject("BaseStation");
        baseStation.transform.position = new Vector3(3343, 118, 3606);
        WorldStateManager wsm = baseStation.AddComponent<WorldStateManager>();
        TrialRunner tr = baseStation.AddComponent<TrialRunner>();
        wsm.agentPrefab = prefab;
        tr.worldStateManager = wsm;
        // TrialRunner.LaunchNextTrial runs trials 0..maxTrials, i.e. maxTrials+1 trials
        typeof(TrialRunner).GetField("maxTrials", IF).SetValue(tr, trials - 1);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        bool wasOngoing = false; long frames = 0; int trialIdx = 0;
        int minSep = int.MaxValue; float minDist = float.MaxValue;
        var perTrial = new List<string>();
        while (true) {
            SceneRunner.Frame();
            frames++;
            // Collision model: agent-agent proximity and ground contact trigger Agent.OnCollisionEnter
            var ags = new List<Agent>();
            foreach (Agent ag in WorldStateManager.currentAgents) ags.Add(ag);
            var hit = new HashSet<Agent>();
            for (int i = 0; i < ags.Count; i++) {
                Vector3 pi = ags[i].transform.position;
                if (pi.y <= Physics.TerrainHeight + 0.5f) hit.Add(ags[i]);
                for (int j = i + 1; j < ags.Count; j++) {
                    float d = Vector3.Distance(pi, ags[j].transform.position);
                    if (d < minDist) minDist = d;
                    if (d < collR) { hit.Add(ags[i]); hit.Add(ags[j]); }
                }
            }
            foreach (Agent ag in hit) SceneRunner.Call(ag, "OnCollisionEnter");

            bool ongoing = WorldStateManager.trialOngoing;
            if (frames % (long)(10f / dt) == 0 && ongoing && verbose)
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "[demo]   t={0:F0}s tiles={1}/{2} collisions={3}",
                    WorldStateManager.timeElapsed, WorldStateManager.numberOfTilesSearched, WorldStateManager.GetNumberOfTiles(), WorldStateManager.numberOfCollisions));

            ArrayList evals = Get<ArrayList>(tr, "allEvals");
            if (evals.Count > trialIdx) {
                ArrayList tiles = Get<ArrayList>(tr, "allTilesSearched"), cols = Get<ArrayList>(tr, "allCollisions"), times = Get<ArrayList>(tr, "allTimes");
                string line = string.Format(CultureInfo.InvariantCulture,
                    "[demo] trial {0}: tiles_searched={1}/{2} collisions={3} sim_time={4:F1}s eval={5:F2} (wall {6:F0}s)",
                    trialIdx, tiles[trialIdx], 384 /* 400x600 m grid, 25 m tiles (TrialRunner.LaunchNextTrial) */, cols[trialIdx], (double)times[trialIdx], (double)evals[trialIdx], sw.Elapsed.TotalSeconds);
                Console.WriteLine(line); perTrial.Add(line);
                trialIdx++;
            }
            SceneRunner.EndOfFrame();
            wasOngoing = ongoing;
            if (trialIdx >= trials && !WorldStateManager.trialOngoing) break;
            if (sw.Elapsed.TotalSeconds > wall) { Console.WriteLine("[demo] wall-clock limit reached"); break; }
        }

        ArrayList allEvals = Get<ArrayList>(tr, "allEvals");
        ArrayList allTiles = Get<ArrayList>(tr, "allTilesSearched");
        double best = Get<double>(tr, "global_minimum");
        int maxTiles = 0; bool finite = true;
        foreach (int t in allTiles) maxTiles = Math.Max(maxTiles, t);
        foreach (double e in allEvals) if (double.IsNaN(e) || double.IsInfinity(e)) finite = false;
        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
            "[demo] SUMMARY: trials={0} best_eval={1:F2} max_tiles_searched={2} min_inter_agent_dist={3:F1} m frames={4} wall={5:F0}s",
            allEvals.Count, best, maxTiles, minDist, frames, sw.Elapsed.TotalSeconds));
        bool pass = allEvals.Count == trials && maxTiles > 0 && finite;
        Console.WriteLine("[demo] RESULT: " + (pass ? "PASS" : "FAIL"));
        return pass ? 0 : 1;
    }
}
