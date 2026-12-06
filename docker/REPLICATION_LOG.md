---
venue: IROS
year: 2018
repo: Breakend__SocraticSwarm
url: https://github.com/Breakend/SocraticSwarm
commit: 0c4728c
paper: Cost Adaptation for Robust Decentralized Swarm Behaviour
languages: C#
ros: none
upstream_docker: none
replication_files: CLAUDE.md, Dockerfile, .dockerignore, docker/build.sh, docker/run_demo.sh, docker/unity_shim/UnityEngine.cs, docker/harness/Harness.cs
base_image: mono:6.12
gpu_required: "no"
data: synthetic
demo: Upstream Assets/Scripts compiled unchanged with Mono against a headless UnityEngine shim; harness rebuilds Main.unity scene and runs TrialRunner (10 UAV agents, decentralized DE receding-horizon control + auction tile search, ASA cost-weight adaptation) for 5 trials x 200 s
run_command: docker build --progress=plain -t osrr/breakend__socraticswarm:demo . && docker run --rm --name osrr_socswarm osrr/breakend__socraticswarm:demo
result: partial
result_detail: "5 trials, 10 agents: 384/384 tiles searched in 85.8-148.9 s sim (last trial 383/384 at 200 s timeout), 0-2 collisions, best eval 42.89, ASA weight logs written; RESULT: PASS (90 s wall, CPU) (reviewer: partial because Unity was replaced by a custom UnityEngine stand-in with flat terrain and a 5 m proximity collision rule, so the paper's numbers are not comparable)"
fixes: Unity Editor replaced by a minimal UnityEngine shim (math, no-op rendering, flat-terrain raycast, Start/Update/Destroy loop); harness recreates Main.unity scene objects and a proximity/ground collision model; GUI/editor/network scripts and unused rigid-body flight controller excluded from compilation
image_size: 788 MB
build_minutes: 1
work_minutes: 30
date: "2026-12-05"
---

## Summary
The repository is a Unity3D project. The Unity Editor cannot be used, but the simulation core turned out to use UnityEngine only for math types (Vector3, Quaternion, Mathf), Time.deltaTime, Debug.Log, a terrain raycast for the altimeter, tile visuals and MonoBehaviour scheduling. The flight model actually used (`NewFlightController`) is kinematic, so no Unity physics is needed. I wrote a small headless `UnityEngine` stand-in plus a scene harness and compiled all 136 relevant upstream `.cs` files unchanged with Mono `mcs`. The paper's full trial loop (decentralized receding-horizon control with SwarmOps DE, auction-based tile assignment over broadcast messages, and ASA cost-weight adaptation in `TrialRunner`) runs headless in Docker and completes the 400 x 600 m search task (384 tiles) with 10 agents.

## Repository
- Unity project: `Assets/Scripts` (Agent, Knowledge, Decision/Costs, World, Learning/TrialRunner, SwarmOps, RandomOps, NumUtils), scenes `Assets/Scenes/Main.unity`, prefabs, VS/MonoDevelop solution files (`SimulationCore.sln` -> `Assembly-CSharp.csproj`, which needs Unity's DLLs).
- README: "download Unity3D, import the project and press play". No tests, no Docker.
- Every gameplay script has `using UnityEngine`, but the use is shallow (checked `Agent.cs`, `KnowledgeBase.cs`, `CostManager.cs`, costs, `WorldStateManager.cs`, `TrialRunner.cs`, `NewFlightController.cs`, `Tile.cs`).

## Steps
1. Inspected the scripts and the Unity API they use (grep of Unity identifiers): Vector3/Vector2/Quaternion/Mathf/Random.Range/Time/Debug, GameObject/Transform/MonoBehaviour/Instantiate/Destroy, `Physics.Raycast` (altimeter, tile heights), Texture2D/Renderer/Mesh (tile colours), `Rigidbody.rotation` (RotationSensor). GUI/editor/network: CameraController, HUDFPS, DetectLeaksWindow, ServerListener, NetworkManager. The rigid-body quadrotor (`AttitudeControl`, `Engine`, `FlightControlScript`, `SimFlightController`) is not referenced by `Agent.cs`.
2. Read the scene file for the parameters set in the Inspector: BaseStation at (3343, 118, 3606) carrying WorldStateManager (agentPrefab = AgentPrefab) and TrialRunner (worldStateManager = that object). The grid (400 x 600 m, 25 m tiles) and the cost list come from `TrialRunner.cs`.
3. Wrote `docker/unity_shim/UnityEngine.cs`: Unity-semantics math types; no-op rendering; `Physics.Raycast` against a flat terrain plane at y=100 (the terrain asset is not used); `Object.Instantiate` cloning the components of a prefab GameObject; and `SceneRunner`, a minimal loop with deferred Start (also for objects created during Start), Update, and deferred Destroy/OnDestroy.
4. Wrote `docker/harness/Harness.cs`. It builds the scene objects, sets `maxTrials`, `MAX_TRIAL_RUN_TIME` and `AgentsToGenerate` through reflection/statics, steps frames at dt=0.02 s, and calls `Agent.OnCollisionEnter` when agents come within 5 m of each other or touch the ground. It prints per-trial results read from TrialRunner's lists and a PASS/FAIL line.
5. First compile with `mcs` in `mono:6.12` succeeded (7 harmless warnings). A 1-trial x 20 s test ran in 3 s (42 tiles searched). A 3-trial x 200 s run took 55 s: all 384 tiles searched in every trial.
6. Packaged it as a root `Dockerfile` (copies only `Assets/Scripts` and `docker/`) plus `.dockerignore`. The image builds in about 1 s after the base pull; the default run takes 90 s.

## Result
```
[demo] SocraticSwarm headless: 5 trial(s) x 200 s sim, 10 agents, dt=0.02, seed=0
[demo] trial 0: tiles_searched=384/384 collisions=0 sim_time=85.8s eval=42.89 (wall 13s)
[demo] trial 1: tiles_searched=384/384 collisions=0 sim_time=98.7s eval=49.37 (wall 28s)
[demo] trial 2: tiles_searched=384/384 collisions=0 sim_time=95.3s eval=47.65 (wall 43s)
[demo] trial 3: tiles_searched=384/384 collisions=2 sim_time=148.9s eval=234.44 (wall 63s)
[unity] Best Weights with eval: 42.8888092041016
	AltAltitudeCost: w0 : 0.176022469997406
	AltNearnessCollisionCost: w0 : 0.352098226547241  w1 : 0.319006323814392
	CollisionCost: w0 : 0.01
	AltGoalCost: w0 : 0.376799464225769
[unity] Mean of Evaluations: 127.285122680664
[unity] Mean of Collisions: 0.8
[unity] Mean of TilesSearched: 383.8
[unity] Mean of Times: 125.737994384766
[demo] trial 4: tiles_searched=383/384 collisions=2 sim_time=200.0s eval=262.08 (wall 90s)
[demo] SUMMARY: trials=5 best_eval=42.89 max_tiles_searched=384 min_inter_agent_dist=4.7 m frames=31435 wall=90s
[demo] RESULT: PASS
```
The upstream TrialRunner log files (`log_*evals.dat`, `weights.dat`, `temperatures.dat`, `best_weights.txt`, ...) are written to `/tmp/swarm_logs` in the container.

## How to reproduce
```
git clone -b osrr-replication https://github.com/OpenSourceRoboticsRepos/Breakend__SocraticSwarm.git
cd Breakend__SocraticSwarm
docker build --progress=plain -t osrr/breakend__socraticswarm:demo .
docker run --rm --name osrr_socswarm osrr/breakend__socraticswarm:demo
# options: /opt/swarm/run_demo.sh --trials N --time SEC --agents N --seed S --dt DT --verbose
```
Build log: `/data/ecervera/replication_scratch/Breakend__SocraticSwarm/build.log`; demo log: `.../demo.log`.

## Limitations / notes

- **Reviewer note (result changed from success to partial):** the upstream C# compiled unchanged, but it ran on a headless UnityEngine stand-in written for this replication (docker/unity_shim), not on Unity: flat terrain, simplified physics and an approximate 5 m proximity collision rule. The search and cost-adaptation logic works, but collision counts and timings cannot be compared with the paper.
- This is not the Unity runtime. Terrain is a flat plane at y=100 instead of the Neverland terrain asset. Unity physics collisions (prefab box/sphere colliders) are replaced by a 5 m proximity / ground-contact rule, so collision counts are approximate and not comparable to the paper's figures. Rendering is skipped.
- The weight adaptation is stochastic. The 5-trial default only shows the ASA mechanics (proposal, accept/reject, temperature schedule). It does not show convergence: the paper's runs use 50 trials (`maxTrials=50`), which would take about 15-20 minutes with this harness (`--trials 51`).
- Network delay / packet-drop experiments are switched by upstream constants (`AVE_COMM_DELAY`, `RANDOM_DROPS`, `FILTER_RANGE_PACKETS`, perturbation flags). They are left at their committed values (no delay, no drops).
- `.dockerignore` was added (untracked) to keep the build context small (the Library/ and asset folders are large).
- CPU only; no GPU needed.
