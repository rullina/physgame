# Physgame field trials

These experiments are optional. Normal Meadow and Winter startup stays independent of the trial deck.

Build a desktop trial player with Unity 6000.7.0f1 at the project root.

~~~text
unity build . --target StandaloneWindows64 --execute-method TrialBuild.Studio --output Experiments/Players/Physgame/Physgame.exe
unity build . --target StandaloneWindows64 --execute-method TrialBuild.Check --output Experiments/Players/Proof/Proof.exe
~~~

Use the first player to play. Arrows select a tile, Enter starts, Tab switches pages and F1 returns to the menu. Start with Double Yolk or pass -trial landing. Hold G briefly and release to bounce through two nests. Repeat with B to compare softer rubber.

Try -trial delivery to stop the snowman by the flags. E drives, K launches and Space brakes. In -trial post aim with J and K before kicking with G. In -trial rescue hold E and O to catch, tap U to clip a rescue strap, tow left with A and release inside the ring. Press P for a helper. The rescue suit has reduced friction while towing. Only the rescue trial transfers the grip to a torso tether.

Use the trials page to isolate individual mechanics. Compare At the apex with Apex Camera in the browser. No design choices are final.

The default build omits optional packages. Enable only installed modules by passing Unity -trialPlugins FIK,PM,RA,OBI,NWH,FEEL,ALINE with the applicable subset. The NWH adapter expects the PhysNwh presets under Resources. Snow tracks use native mesh ribbons and can run without any plugins. Supply optional captures under Assets/StreamingAssets/Deck/<id>.jpg. Keep vendor files and generated players local.

For two explorers start Network co-op on both PCs. Enter the host PC's private IPv4 address on both, then Host and Join. Loopback defaults to 127.0.0.1. TCP 42561, one guest, no relay, authentication or encryption. Use only a trusted network. WASD moves, Space jumps, Q flops, both hold E for grip. The host simulates contacts and handles R. F1 disconnects.

From the Experiments directory in PowerShell run ./QA/DuoTest.ps1 to launch a host and guest on the same computer. Both must report grip, release and remote movement. Run ./RunChecks.ps1 -Run Smoke to exercise the deck or add -Perf for scripted offscreen rendering. Check every mode and the error count in QA/Smoke.log. Local loopback cannot establish LAN latency or internet reliability.

Run python QA/PackExam.py to bundle the numbered desktop labs. Coop.html is a separate two-person timer. The FIPI IDs identify the adapted problems. The source supplied no official answer key.
