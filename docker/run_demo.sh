#!/bin/bash
# Headless SocraticSwarm demo: runs the paper's trial loop (decentralized receding-horizon
# swarm search + simulated-annealing cost/weight adaptation) for N trials.
# Extra args are passed to the harness: --trials N --time SEC --agents N --seed S --dt DT --verbose
set -uo pipefail
mkdir -p /tmp/swarm_logs && cd /tmp/swarm_logs
mono /opt/swarm/SocraticSwarmHeadless.exe --trials 5 --time 200 "$@"
rc=$?
echo "[demo] TrialRunner log files (upstream format):"; ls /tmp/swarm_logs | sed 's/^/[demo]   /'
exit $rc
