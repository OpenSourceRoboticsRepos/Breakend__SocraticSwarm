# SocraticSwarm (IROS 2018, "Cost Adaptation for Robust Decentralized Swarm Behaviour")
# headless replication without the Unity Editor.
#
# The upstream C# simulation scripts in Assets/Scripts are compiled UNCHANGED with Mono
# against a small UnityEngine stand-in (docker/unity_shim/UnityEngine.cs: Vector3/Quaternion/
# Mathf math, no-op rendering, flat-terrain raycast, minimal Start/Update/Destroy loop) plus
# a harness (docker/harness/Harness.cs) that rebuilds the Main.unity scene: BaseStation with
# WorldStateManager + TrialRunner, 10 agents from an AgentPrefab carrying Agent.cs.
#
# Build:  docker build --progress=plain -t osrr/breakend__socraticswarm:demo .
# Run:    docker run --rm --name osrr_socswarm osrr/breakend__socraticswarm:demo
#         (5 trials x 200 s simulated, ~2 min; prints "[demo] RESULT: PASS|FAIL")
# Options: docker run --rm --name osrr_socswarm osrr/breakend__socraticswarm:demo \
#            /opt/swarm/run_demo.sh --trials 10 --time 200 --agents 10 --seed 1 --verbose
FROM mono:6.12
WORKDIR /opt/swarm/src
COPY Assets/Scripts ./Assets/Scripts
COPY docker ./docker
RUN bash docker/build.sh /opt/swarm/src /opt/swarm/SocraticSwarmHeadless.exe \
 && cp docker/run_demo.sh /opt/swarm/run_demo.sh
CMD ["/opt/swarm/run_demo.sh"]
