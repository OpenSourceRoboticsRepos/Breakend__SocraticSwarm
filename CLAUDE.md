# CLAUDE.md

## What this is
SocraticSwarm: Unity3D (C#) simulator and algorithms for the IROS 2018 paper
"Cost Adaptation for Robust Decentralized Swarm Behaviour" (Henderson, Vertescher, Meger, Coates).
A swarm of UAV agents searches a tiled area using decentralized receding-horizon control
(per-agent cost minimization with Differential Evolution from SwarmOps), mesh-style broadcast
messaging (updates, bids, claims, searched) and an auction for tile assignment. Across trials,
`TrialRunner` adapts the cost weights with a modified Adaptive Simulated Annealing (ASA) scheme
using a run evaluation (unsearched tiles, collisions, time).

## Build / run (upstream)
Open the project in the Unity Editor and press Play in `Assets/Scenes/Main.unity`. Parameters are
static fields in the scripts (e.g. `TrialRunner.maxTrials`, `MAX_TRIAL_RUN_TIME`, `costsToUse`,
`WorldStateManager.AgentsToGenerate`, `AVE_COMM_DELAY`).

## Architecture (Assets/Scripts)
- `World/WorldStateManager.cs` — scene state, tile grid (`GoalZone/RectZone`, `Tile`), packet
  delivery with configurable delay, trial start/end.
- `Learning/TrialRunner.cs` — trial loop, run evaluation, ASA weight adaptation, writes `log_*.dat/txt`.
- `Agent/Agent.cs` — per-agent update: sensors -> knowledge base -> decision -> flight controller.
- `Agent/Knowledge/` — `KnowledgeBase` (messages, neighbour predictions), `BidKnowledge` (auction).
- `Agent/Decision/` — `CostManager`, costs in `Costs/` (AltAltitude, AltNearnessCollision,
  Collision (constraint), AltGoal, ...), `SwarmOpsDecisionManager` + `SimpleDecisionProblem` (DE).
- `Agent/FlightController/NewFlightController.cs` — kinematic flight model actually used.
- `SwarmOps/`, `RandomOps/` — Hvass Labs optimization libraries; `NumUtils/` — Nelder-Mead.

## Docker (OSRR replication, no Unity)
- `Dockerfile` (mono:6.12) compiles the upstream scripts unchanged with `mcs` against
  `docker/unity_shim/UnityEngine.cs` (math types, no-op rendering, flat terrain at y=100 for
  raycasts, minimal Start/Update/Destroy scene loop) and `docker/harness/Harness.cs`, which rebuilds
  the Main.unity scene (BaseStation at (3343,118,3606), WorldStateManager + TrialRunner, AgentPrefab
  with Agent.cs) and adds a collision model (agents closer than 5 m, or touching ground).
- `docker/build.sh` lists the compiled files (GUI/editor/network/camera scripts and the unused
  rigid-body quadrotor controller are excluded).
- `docker/run_demo.sh` runs 5 trials x 200 s and prints `[demo] RESULT: PASS|FAIL`.

```
docker build --progress=plain -t osrr/breakend__socraticswarm:demo .
docker run --rm --name osrr_socswarm osrr/breakend__socraticswarm:demo
docker run --rm --name osrr_socswarm osrr/breakend__socraticswarm:demo /opt/swarm/run_demo.sh --trials 10 --agents 10 --seed 1 --verbose
```
